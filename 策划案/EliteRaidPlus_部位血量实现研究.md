# Elite Raid Plus 部位血量实现研究

## 目标

研究 `trigger.eliteraidplus` 如何实现：

- 修改部位血量
- 做到较低开销
- 避免被 RimWorld 原版的 `LethalDamageThreshold` 机制直接暴毙
- 作为专门的 `Stat` 显示到角色 `InfoCard`
- 在 `Hediff` 侧展示或承载这套数据
- 让其他模组也能实现同类修改并兼容该模组

本文档同时附带关键实现源码，便于工程复现。

## 结论先行

- 这个模组真正修改部位最大血量的入口，不是在伤害阶段硬拦截，而是直接 Harmony Patch `BodyPartDef.GetMaxHealth(Pawn)`。
- 它不把倍率每次都从 Hediff 即时遍历计算，而是先缓存到 `BodyPartHealthFactorCache`，之后 `GetMaxHealth` 只做一次字典读取。
- 为了防止“部位更硬了，但原版总伤害阈值没变，仍然会被大伤害直接判死”，它额外 Patch 了 `Pawn_HealthTracker.LethalDamageThreshold`，按同倍率同步放大。
- 它定义了一个自定义 `StatDef`：`EliteRaidPlus_BodyPartMaxHealthFactor`，并通过 `Thing.SpecialDisplayStats` 后处理，把这个条目插入到 Pawn 的 `InfoCard`。
- 它本身并没有把“部位血量倍率”直接写进 Hediff 标签正文里，而是让 Hediff 成为这套数据的宿主：倍率来自 Hediff 的 `statFactors` 或 `DefModExtension`，并通过 `TipStringExtra` 展示等级和增强信息。
- 如果其他模组要兼容这套机制，最稳妥的方式不是重复 Patch `GetMaxHealth`，而是复用同一个 `StatDef + cache + 聚合器` 思路；若要直接兼容这个 mod 的现有实现，则需要主动调用它的 `BodyPartHealthFactorCache.SetFactor/RefreshFromPawn`，或者做一个自己的聚合兼容层。

## 一、部位血量是怎么改的

### 1. 核心补丁

文件：`参考文档/Elite_Raid_Plus/Source/EliteRaidPlus/EliteRaidPlus.Core.Patches/BodyPartMaxHealthPatch.cs`

它 Patch 的是：

- `BodyPartDef.GetMaxHealth(Pawn)`

关键代码：

```csharp
[HarmonyPatch(typeof(BodyPartDef), "GetMaxHealth")]
public static class BodyPartMaxHealthPatch
{
    public static void Postfix(Pawn pawn, ref float __result)
    {
        if (!(__result <= 0f) && BodyPartHealthFactorCache.TryGetFactor(pawn, out var factor) && factor != 1f)
        {
            __result *= factor;
            __result = (float)Math.Floor(__result);
            if (__result < 1f)
            {
                __result = 1f;
            }
        }
    }
}
```

### 2. 设计含义

- 这意味着它改的是“部位最大生命值定义结果”，不是临时减伤。
- 原版所有后续依赖部位最大 HP 的逻辑，都会自然拿到放大后的值。
- 例如伤口上限、部位剩余健康显示、相关 HealthTab 逻辑，都会一起吃到修改结果。

### 3. 为什么这样做比“硬减伤”更自然

该模组自己的 `StatDef` 注释已经明确表达了设计意图：

文件：`参考文档/Elite_Raid_Plus/1.6/Defs/Stats/EliteRaidPlus_Stats.xml`

```xml
<StatDef>
  <defName>EliteRaidPlus_BodyPartMaxHealthFactor</defName>
  <label>body part max health multiplier</label>
  <description>
    A multiplier on the maximum hit points of each body part. Used by Elite Raid Plus 
    to make elites tougher without shrinking incoming damage (so wounds, bleeding, and pain remain more natural).
  </description>
</StatDef>
```

它希望保留：

- 受伤数字看起来仍然正常
- 流血、疼痛、创伤表现仍然自然
- 不靠极端 `IncomingDamageFactor` 让敌人“打不动但也不出伤”

## 二、倍率数据从哪里来

### 1. Hediff 是宿主

文件：`参考文档/Elite_Raid_Plus/Source/EliteRaidPlus/EliteRaidPlus/Hediff_ElitePowerup.cs`

`Hediff_ElitePowerup` 在 `PostMake()` 时解析倍率并写入缓存：

```csharp
cachedBodyPartMaxHealthFactor = ResolveBodyPartMaxHealthFactor(modExtension);
BodyPartHealthFactorCache.SetFactor(((Hediff)this).pawn, cachedBodyPartMaxHealthFactor);
```

### 2. 倍率优先来自 Hediff stage 的 statFactors

```csharp
private float ResolveBodyPartMaxHealthFactor(ElitePowerupExtension ext)
{
    float num = TryGetBodyPartMaxHealthFactorFromStage();
    if (num > 1f)
    {
        return num;
    }
    return BodyPartHealthFactorCache.ClampFactor(ext?.bodyPartMaxHealthFactor ?? 1f);
}
```

也就是说优先级是：

1. Hediff 当前阶段里的 `statFactors[EliteRaidPlus_BodyPartMaxHealthFactor]`
2. `DefModExtension` 里的 `bodyPartMaxHealthFactor`

### 3. XML 写法

文件：`参考文档/Elite_Raid_Plus/1.6/Defs/ElitePowerups/Level_10_PowerUp.xml`

```xml
<statFactors>
  <EliteRaidPlus_BodyPartMaxHealthFactor>18.00</EliteRaidPlus_BodyPartMaxHealthFactor>
  <MoveSpeed>1.3</MoveSpeed>
  <RangedCooldownFactor>0.25</RangedCooldownFactor>
  <MeleeCooldownFactor>0.455</MeleeCooldownFactor>
  <StaggerDurationFactor>0.01</StaggerDurationFactor>
</statFactors>
```

对应扩展定义：

文件：`参考文档/Elite_Raid_Plus/Source/EliteRaidPlus/EliteRaidPlus/ElitePowerupExtension.cs`

```csharp
public class ElitePowerupExtension : DefModExtension
{
    public string eliteLevelDef;
    public List<string> enabledEnhancements = new List<string>();
    public float scaleFactor = 1f;
    public float bodyPartMaxHealthFactor = 1f;
    ...
}
```

## 三、性能是怎么优化的

### 1. 关键思路：不要在 `GetMaxHealth` 里遍历 Hediff

如果每次 `BodyPartDef.GetMaxHealth(pawn)` 都：

- 遍历 `pawn.health.hediffSet.hediffs`
- 查找某个 Hediff
- 再读其 stage / statFactors

那在 HealthTab、伤害、容量计算、UI 刷新场景里会非常频繁，开销会放大。

这个模组的做法是先把结果缓存成：

- `Dictionary<Pawn, float> cachedFactors`

文件：`参考文档/Elite_Raid_Plus/Source/EliteRaidPlus/EliteRaidPlus/BodyPartHealthFactorCache.cs`

```csharp
private static readonly Dictionary<Pawn, float> cachedFactors = new Dictionary<Pawn, float>();
```

读取时只做：

```csharp
public static bool TryGetFactor(Pawn pawn, out float factor)
{
    factor = 1f;
    if (pawn == null || ((Thing)pawn).Destroyed)
    {
        return false;
    }
    if (!cachedFactors.TryGetValue(pawn, out factor))
    {
        return false;
    }
    factor = ClampFactor(factor);
    return true;
}
```

### 2. 什么时候刷新缓存

缓存不是每帧算，而是在几个关键时点刷新：

- `Hediff_ElitePowerup.PostMake()`：新增 Hediff 时写入
- `Hediff_ElitePowerup.ExposeData()`：读档后重建
- `Hediff_ElitePowerup.PostRemoved()`：移除 Hediff 后重算
- 每隔较长时间 `CleanupInvalidPawns()`：清理无效 Pawn

### 3. 多个同类 Hediff 时的聚合方式

`RefreshFromPawn()` 的实现：

```csharp
float num = 1f;
List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
for (int i = 0; i < hediffs.Count; i++)
{
    if (hediffs[i] is Hediff_ElitePowerup hediff_ElitePowerup)
    {
        num = Mathf.Max(num, hediff_ElitePowerup.BodyPartMaxHealthFactor);
    }
}
SetFactor(pawn, num);
```

它取的是最大值，不叠乘，不相加。

### 4. 这套性能优化的核心结论

建议复现时也保持：

- 高频查询路径只读缓存
- 低频事件路径负责重算缓存
- 不在 `GetMaxHealth` / `PreApplyDamage` / `HealthCard` 渲染里做 Hediff 全表扫描

## 四、如何防止被泰南的伤害上限机制直接暴毙

### 1. 问题本质

原版 RimWorld 除了部位是否被打爆，还有一个总伤害致死判定：

- `Pawn_HealthTracker.LethalDamageThreshold`

如果你只把部位 HP 放大，而不改这个阈值，那么 Pawn 可能出现：

- 各部位看起来还没坏
- 但总 InjurySeverity 已经超过原版阈值
- 于是仍然瞬间死亡

### 2. 该模组的解法

文件：`参考文档/Elite_Raid_Plus/Source/EliteRaidPlus/EliteRaidPlus.Core.Patches/LethalDamageThresholdScalePatch.cs`

```csharp
[HarmonyPatch(typeof(Pawn_HealthTracker), "get_LethalDamageThreshold")]
public static class LethalDamageThresholdScalePatch
{
    [HarmonyPostfix]
    public static void Postfix(Pawn_HealthTracker __instance, ref float __result)
    {
        if (!(__result <= 0f))
        {
            Pawn val = TryGetPawn(__instance);
            if (val != null && BodyPartHealthFactorCache.TryGetFactor(val, out var factor) && factor != 1f)
            {
                __result *= factor;
            }
        }
    }
}
```

### 3. 为什么这一步必须做

这是这套功能能“看起来真的生效”的关键补丁之一。

如果只做部位 HP 放大而不做阈值同步：

- 高倍率精英会因为原版总伤害阈值提前死亡
- 玩家会误以为部位血量补丁失效
- 伤害、HealthTab、实际生存时间会明显不一致

### 4. 文档化建议

以后工程复现时，必须把这两个补丁视为一组：

1. `BodyPartDef.GetMaxHealth(Pawn)`
2. `Pawn_HealthTracker.LethalDamageThreshold`

少任何一个，效果都不完整。

## 五、如何显示为专门的 Stat 到角色 InfoCard

### 1. 自定义 StatDef

文件：`参考文档/Elite_Raid_Plus/1.6/Defs/Stats/EliteRaidPlus_Stats.xml`

```xml
<StatDef>
  <defName>EliteRaidPlus_BodyPartMaxHealthFactor</defName>
  <category>PawnHealth</category>
  <defaultBaseValue>1</defaultBaseValue>
  <hideAtValue>1</hideAtValue>
  <toStringStyle>PercentZero</toStringStyle>
</StatDef>
```

注意：

- 这个 `StatDef` 本身没有配专门的 `StatWorker`
- 它主要作为“可被 Hediff stage.statFactors 引用的 stat 名字”与“UI 展示入口”存在

### 2. 插入 InfoCard 的方式

文件：`参考文档/Elite_Raid_Plus/Source/EliteRaidPlus/EliteRaidPlus.Core.Patches/InfoCardBodyPartMaxHealthFactorEntryPatch.cs`

它 Patch 的是：

- `Thing.SpecialDisplayStats`

逻辑是：

1. 如果对象是 Pawn
2. 读取 `EliteRaidPlus_BodyPartMaxHealthFactor`
3. 如果值大于 0
4. 把一个新的 `StatDrawEntry` 追加到结果里

关键代码：

```csharp
[HarmonyPatch(typeof(Thing), "SpecialDisplayStats")]
public static class InfoCardBodyPartMaxHealthFactorEntryPatch
{
    public static void Postfix(Thing __instance, ref IEnumerable<StatDrawEntry> __result)
    {
        Pawn val = __instance as Pawn;
        ...
        float statValue = val.GetStatValue(cachedStat, true);
        if (!(statValue <= 0f))
        {
            __result = WithBodyPartMaxHealthFactorEntry(__result, val, cachedStat, statValue);
        }
    }
}
```

### 3. 它为什么还手动拼了报告文本

`BuildReportText()` 不只是显示倍率本身，还会额外列出每个未缺失部位的：

- 当前 HP
- 最大 HP

也就是：

```csharp
float partHealth = val.GetPartHealth(val2);
float max = val2.def.GetMaxHealth(pawn);
stringBuilder.Append(val2.LabelCap).Append(": ").Append(partHealth).Append(" / ").Append(max)
```

这点很实用，后续工程复现建议保留。

## 六、Hediff 里是怎么显示的

### 1. 现状结论

这个 mod 并没有把“部位血量倍率”单独一行明确展示在 `Hediff_ElitePowerup.TipStringExtra` 里。

它当前在 Hediff 里主要展示的是：

- 精英等级
- 强度倍率
- 当前启用的增强标签

文件：`参考文档/Elite_Raid_Plus/Source/EliteRaidPlus/EliteRaidPlus/Hediff_ElitePowerup.cs`

```csharp
public override string TipStringExtra
{
    get
    {
        string text = string.Format(
            "{0}: {1} | {2}: {3}x",
            Translator.Translate("EliteRaid_Enhancement_EliteLevel"),
            LevelDef.label,
            Translator.Translate("EliteRaid_Enhancement_StrengthMultiplier"),
            LevelDef.strengthValue);
        ...
    }
}
```

### 2. 这说明什么

- Hediff 是这套倍率数据的宿主，但不是完整显示载体。
- 真正的“部位血量倍率可视化”主要放在 `InfoCard` 的 `StatDrawEntry` 里。
- Hediff 当前只负责表达“这是个什么精英状态”和“它附带了哪些增强”。

### 3. 如果要在 Hediff 里真正显示部位血量倍率

建议直接在 `TipStringExtra` 里追加：

```csharp
string bodyPartHpLine = $"Body part max health: x{BodyPartMaxHealthFactor:0.##}";
```

如果想更完整，还可以追加：

- 核心部位当前/最大 HP
- 总部位倍率来源（来自 stage 还是 extension）
- 当前是否同步放大 `LethalDamageThreshold`

也就是说，`Elite Raid Plus` 当前给了一个很好的展示入口，但没有把这部分做完。

## 七、关键复现步骤

如果你要在自己的模组里做同类功能，最小实现建议如下。

### 方案 A：复刻 Elite Raid Plus 的成熟做法

1. 定义一个自定义 `StatDef`
2. 用 Hediff 的 `statFactors` 给这个 stat 赋值
3. 在 Hediff `PostMake/ExposeData/PostRemoved` 时维护 Pawn -> factor 缓存
4. Patch `BodyPartDef.GetMaxHealth(Pawn)`，按缓存倍率放大
5. Patch `Pawn_HealthTracker.LethalDamageThreshold`，同步放大
6. Patch `Thing.SpecialDisplayStats`，插入自定义 Stat 条目
7. 在 Hediff `TipStringExtra` 里补充倍率说明

### 方案 B：更通用的工程化版本

如果从零做，我更建议把 `BodyPartHealthFactorCache` 升级成“聚合器”：

- 不只识别 `Hediff_ElitePowerup`
- 允许多个来源一起贡献倍率
- 明确聚合规则：`Max` / `Multiply` / `Additive`

例如：

```csharp
public interface IBodyPartHealthFactorProvider
{
    bool AppliesTo(Pawn pawn);
    float GetFactor(Pawn pawn);
}
```

然后：

- Hediff 提供倍率
- 基因提供倍率
- 特殊装备提供倍率
- 其他模组扩展提供倍率

最后统一聚合一次写入缓存。

## 八、如何让其他模组实现此修改并兼容这个 mod

这里要分两种情况。

### 情况 1：你的模组只是想做“同类功能”，不要求直接共用它的数据结构

建议：

- 不要再自己二次 Patch `BodyPartDef.GetMaxHealth` 去乘另一个倍率
- 而是改成统一写入同一套聚合缓存，然后由唯一补丁生效

否则很容易出现：

- A 模组乘一次
- B 模组再乘一次
- 次序不同结果不同
- UI 与真实伤害不一致

### 情况 2：你的模组要直接兼容 `Elite Raid Plus`

这个 mod 的现有实现有一个限制：

- `BodyPartHealthFactorCache.RefreshFromPawn()` 只识别 `Hediff_ElitePowerup`

源码：

```csharp
if (hediffs[i] is Hediff_ElitePowerup hediff_ElitePowerup)
{
    num = Mathf.Max(num, hediff_ElitePowerup.BodyPartMaxHealthFactor);
}
```

这意味着外部模组不能只靠“加一个自己的 Hediff”就自动并入它的缓存刷新逻辑。

### 可行兼容方案

#### 方案 2A：直接调用它的缓存 API

如果运行时能引用它的程序集，可以：

- 在你自己的状态生效时调用 `BodyPartHealthFactorCache.SetFactor(pawn, factor)`
- 在状态移除时调用 `BodyPartHealthFactorCache.RefreshFromPawn(pawn)` 或 `Clear(pawn)`

优点：

- 改动最小

缺点：

- 如果 `EliteRaidPlus` 自己随后触发 `RefreshFromPawn()`，你的值可能被覆盖

#### 方案 2B：你的 Hediff 继承它的 `Hediff_ElitePowerup`

如果你的模组允许以它为强依赖，可以：

- 自己定义 Hediff 继承 `EliteRaidPlus.Hediff_ElitePowerup`
- 在 XML 里继续使用 `EliteRaidPlus_BodyPartMaxHealthFactor`

这样它的 `RefreshFromPawn()` 就能识别你这个 Hediff。

优点：

- 与现有刷新逻辑天然兼容

缺点：

- 强依赖更深
- 会把你的逻辑绑定到它的实现细节上

#### 方案 2C：做一个兼容补丁，扩展它的聚合来源

更稳妥的方式是：

- 再 Patch `BodyPartHealthFactorCache.RefreshFromPawn()`
- 或自己写一个新的聚合层，在 `SetFactor` 前把你的来源和它的来源统一合并

推荐规则：

- 若 ERP 已存在，取 `max(erpFactor, yourFactor)`
- 不建议直接叠乘，除非你明确想让倍率爆炸式增长

## 九、关键源码摘录

### 1. 改部位最大血量

```csharp
[HarmonyPatch(typeof(BodyPartDef), "GetMaxHealth")]
public static class BodyPartMaxHealthPatch
{
    public static void Postfix(Pawn pawn, ref float __result)
    {
        if (!(__result <= 0f) && BodyPartHealthFactorCache.TryGetFactor(pawn, out var factor) && factor != 1f)
        {
            __result *= factor;
            __result = (float)Math.Floor(__result);
            if (__result < 1f)
            {
                __result = 1f;
            }
        }
    }
}
```

### 2. 放大致死阈值，避免原版暴毙

```csharp
[HarmonyPatch(typeof(Pawn_HealthTracker), "get_LethalDamageThreshold")]
public static class LethalDamageThresholdScalePatch
{
    [HarmonyPostfix]
    public static void Postfix(Pawn_HealthTracker __instance, ref float __result)
    {
        if (!(__result <= 0f))
        {
            Pawn val = TryGetPawn(__instance);
            if (val != null && BodyPartHealthFactorCache.TryGetFactor(val, out var factor) && factor != 1f)
            {
                __result *= factor;
            }
        }
    }
}
```

### 3. 缓存层

```csharp
public static class BodyPartHealthFactorCache
{
    private static readonly Dictionary<Pawn, float> cachedFactors = new Dictionary<Pawn, float>();

    public static bool TryGetFactor(Pawn pawn, out float factor)
    {
        factor = 1f;
        if (pawn == null || pawn.Destroyed) return false;
        if (!cachedFactors.TryGetValue(pawn, out factor)) return false;
        factor = ClampFactor(factor);
        return true;
    }

    public static void RefreshFromPawn(Pawn pawn)
    {
        if (pawn?.health?.hediffSet?.hediffs == null || pawn.Destroyed)
        {
            Clear(pawn);
            return;
        }

        float num = 1f;
        List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffs[i] is Hediff_ElitePowerup elite)
            {
                num = Mathf.Max(num, elite.BodyPartMaxHealthFactor);
            }
        }
        SetFactor(pawn, num);
    }
}
```

### 4. 插入 InfoCard 条目

```csharp
[HarmonyPatch(typeof(Thing), "SpecialDisplayStats")]
public static class InfoCardBodyPartMaxHealthFactorEntryPatch
{
    public static void Postfix(Thing __instance, ref IEnumerable<StatDrawEntry> __result)
    {
        Pawn pawn = __instance as Pawn;
        if (pawn == null) return;

        float statValue = pawn.GetStatValue(cachedStat, true);
        if (!(statValue <= 0f))
        {
            __result = WithBodyPartMaxHealthFactorEntry(__result, pawn, cachedStat, statValue);
        }
    }
}
```

### 5. Hediff 初始化时写入缓存

```csharp
public override void PostMake()
{
    base.PostMake();
    ElitePowerupExtension modExtension = def.GetModExtension<ElitePowerupExtension>();
    cachedBodyPartMaxHealthFactor = ResolveBodyPartMaxHealthFactor(modExtension);
    BodyPartHealthFactorCache.SetFactor(pawn, cachedBodyPartMaxHealthFactor);
}
```

## 十、工程复现建议

如果后续我们要在自己的项目里复现，我建议直接做成以下结构：

1. `StatDef`：`YourMod_BodyPartMaxHealthFactor`
2. `BodyPartHealthFactorService`：统一聚合所有来源
3. Harmony Patch：
   - `BodyPartDef.GetMaxHealth(Pawn)`
   - `Pawn_HealthTracker.LethalDamageThreshold`
   - `Thing.SpecialDisplayStats`
4. 状态来源：
   - Hediff
   - 基因
   - 装备
   - 特殊职业/形态
5. UI：
   - `InfoCard` 加倍率条目
   - `Hediff.TipStringExtra` 加明文倍率
   - 如果需要，再补 HealthTab 明细

## 十一、对 Elite Raid Plus 的评价

这套实现最值得借鉴的点有四个：

- 把“耐打”设计成部位最大血量倍率，而不是纯减伤
- 用缓存降低 `GetMaxHealth` 高频调用成本
- 用 `LethalDamageThreshold` 同步放大解决原版暴毙问题
- 用自定义 `Stat + SpecialDisplayStats` 把机制做成玩家可见信息

它目前的短板主要有两个：

- `Hediff` 提示里没有把部位血量倍率直接写出来
- 缓存刷新只识别 `Hediff_ElitePowerup`，对第三方兼容不够开放

如果我们自己实现，建议把这两点一起补掉。
