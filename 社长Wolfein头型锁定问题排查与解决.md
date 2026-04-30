# 社长 Wolfein 头型锁定问题排查与解决

## 问题现象

项目里已经做了两件事：

- 给社长设置 `forcedHeadTypeDef=WolfeinHead11`
- 准备了对应贴图 `Wolfein/Heads/WolfeinHead11`

但游戏内实际显示时，社长的头仍然会表现成 Wolfein 的随机头，而不是 `WolfeinHead11`。

同时，耳朵和头发这类社长专属附加层已经能正常显示，说明问题不在附件层，而在“头主图”本身。

## 容易出现的误判

第一反应很容易是：

- `forcedHeadTypeDef` 没生效
- `HeadTypeDef` 贴图路径没配对
- 有额外的隐藏头节点覆盖了原头

实际排查后，这几个判断都不准确。

## 正确结论

`Wolfein` 的最终可见头主图不是由普通 `HeadTypeDef` 直接决定，而是由 `Humanoid Alien Races` 的 alien 头部显示逻辑决定。

也就是说：

- `forcedHeadTypeDef` 仍然会写进 `pawn.story.headType`
- 但社长真正显示出来的头主图，最终由 HAR 的 `headVariant` 和 `graphicPaths.head` 选图结果决定

因此只改 `forcedHeadTypeDef` 不够。

## 排查思路

这次问题是按下面这个顺序确认下来的。

### 1. 先确认社长头贴图资源和 XML 都是通的

已经确认：

- `1.6/Defs/HeadTypeDefs/HeadTypeDefs_President.xml` 中定义了 `WolfeinHead11`
- `1.6/Defs/PawnKindDef/PawnKinds_President.xml` 中设置了 `forcedHeadTypeDef`

这说明“普通头型链路”本身没有断。

### 2. 再确认 Wolfein 并不是额外新增了一个独立头节点

最终通过渲染树枚举确认：

- 最终实际显示头的是标准 `PawnRenderNode_Head`
- 不是另起一个独立的自定义头主节点

也就是说，真正发生的不是“新增一个头节点覆盖原头”，而是：

- HAR 接管了标准头节点的出图内容

### 3. 关键现象

调试时看到过这种状态：

- `headTypePath=Wolfein/Heads/WolfeinHead11`
- `rendererHeadGraphic=Wolfein/Heads/WolfeinHead9`

这说明：

- 普通 `HeadTypeDef` 已经被设置成 `WolfeinHead11`
- 但最终可见头仍然是 HAR 当前选中的随机头变体

### 4. 真正控制头主图的变量

继续追 HAR 后确认：

- `AlienComp.headVariant`
- `AlienComp.headMaskVariant`

这两个值会影响 alien 头主图最终取到哪一张头。

因此要真正锁定社长头型，必须让 HAR 的头变体也同步到 `WolfeinHead11` 对应的那一项。

## 最终解决方案

最终采用的是“最小有效修复”：

1. 在 `PawnRenderer.RenderPawnAt` 前缀里拦截社长 Pawn
2. 如果是社长，则读取 HAR 的可用头变体
3. 找到实际对应 `Wolfein/Heads/WolfeinHead11` 的变体索引
4. 将 `AlienComp.headVariant` 和 `AlienComp.headMaskVariant` 都写成这个索引
5. 调 `SetAllGraphicsDirty()` 让头图刷新

这样就能保证：

- 社长逻辑上仍然保留 `forcedHeadTypeDef=WolfeinHead11`
- 社长最终可见头主图也被 HAR 强制锁到 `WolfeinHead11`

## 为什么选这个实现

当前项目没有直接引用 HAR 的 DLL 类型，所以这段实现使用了反射。

优点：

- 不需要修改现有 XML 结构
- 不需要引入新的 XML 条件分支
- 只影响社长，不影响整个 Wolfein 种族
- 改动范围小，容易验证

代价：

- 依赖 HAR 内部类型和字段名
- 如果目标 HAR 版本内部实现改名，运行时可能失效

如果未来允许在项目里直接引用 HAR DLL，可以再把这段反射逻辑改成强类型实现。

## 关键代码

### 1. 在渲染前触发社长头型锁定

文件：`source/CEOOCPlan/HarmonyInit.cs`

```csharp
private static readonly FieldInfo PawnRendererPawnField = AccessTools.Field(typeof(PawnRenderer), "pawn");

public static void PawnRendererRenderPawnAtPrefix(PawnRenderer __instance, Vector3 drawLoc)
{
    Pawn pawn = (Pawn)PawnRendererPawnField.GetValue(__instance);
    LeapBoostEffectUtility.DrawUnderPawn(pawn, drawLoc);
    HarHeadOverrideUtility.TryLockPresidentHead(pawn);
}
```

这里的意义很直接：

- 只要社长开始进入实际渲染
- 就确保 HAR 的头变体也被同步成目标头型

### 2. 识别社长 Pawn

文件：`source/CEOOCPlan/HarHeadOverrideUtility.cs`

```csharp
public static bool IsPresidentPawn(Pawn pawn)
{
    if (pawn == null)
    {
        return false;
    }

    if (pawn.story?.Adulthood?.defName == "CEO_BackstoryAdult_President")
    {
        return true;
    }

    return pawn.kindDef?.defName == "CEO_President" || pawn.kindDef?.defName == "CEOOCPlan_President";
}
```

这里同时兼容了：

- 成人背景识别
- PawnKind 识别

### 3. 锁定 HAR 头变体到 `WolfeinHead11`

文件：`source/CEOOCPlan/HarHeadOverrideUtility.cs`

```csharp
public static void TryLockPresidentHead(Pawn pawn)
{
    if (!IsPresidentPawn(pawn))
    {
        return;
    }

    object alienComp = GetAlienComp(pawn);
    if (alienComp == null)
    {
        return;
    }

    List<HeadVariantCandidate> candidates = CollectHeadCandidates(pawn);
    if (candidates.Count == 0)
    {
        return;
    }

    HeadVariantCandidate? target = null;
    for (int i = 0; i < candidates.Count; i++)
    {
        if (string.Equals(candidates[i].Path, PresidentHeadPath, StringComparison.OrdinalIgnoreCase))
        {
            target = candidates[i];
            break;
        }
    }

    if (!target.HasValue)
    {
        return;
    }

    int currentVariant = (int)(AlienCompHeadVariantField?.GetValue(alienComp) ?? -1);
    string currentRendererPath = pawn.Drawer?.renderer?.HeadGraphic?.path ?? "null";
    if (currentVariant == target.Value.SavedIndex && string.Equals(currentRendererPath, PresidentHeadPath, StringComparison.OrdinalIgnoreCase))
    {
        return;
    }

    ApplyHeadVariant(alienComp, pawn, target.Value.SavedIndex);
}
```

这段代码做的事情是：

- 枚举 HAR 当前可用的头变体
- 找到路径等于 `Wolfein/Heads/WolfeinHead11` 的那一项
- 把这个变体重新写回 HAR 的 `AlienComp`

### 4. 实际写回 HAR 的头部变体

文件：`source/CEOOCPlan/HarHeadOverrideUtility.cs`

```csharp
private static void ApplyHeadVariant(object alienComp, Pawn pawn, int savedIndex)
{
    AlienCompHeadVariantField?.SetValue(alienComp, savedIndex);
    AlienCompHeadMaskVariantField?.SetValue(alienComp, savedIndex);
    AlienCompRegenerateAddonsForcedMethod?.Invoke(null, new object[] { pawn });
    pawn.Drawer?.renderer?.SetAllGraphicsDirty();
}
```

这里是最终让头显示真正变化的关键。

## 复现与验证建议

如果未来又遇到类似“外星种族固定角色头型不生效”的问题，可以按这个顺序检查：

1. 先确认 `forcedHeadTypeDef` 是否正确写入 Pawn
2. 再确认最终可见头是不是标准 `PawnRenderNode_Head`
3. 再判断该种族是否由 HAR 或其它前置接管了头图选择
4. 如果接管了，就去找实际控制头主图的变体字段或条件分支

重点不要只围着 `HeadTypeDef` 打转。

对于 HAR 种族，真正的关键通常是：

- `graphicPaths.head`
- `headVariant`
- `headMaskVariant`

而不只是 `pawn.story.headType`。

## 当前文件位置

和本问题直接相关的当前实现文件：

- `source/CEOOCPlan/HarmonyInit.cs`
- `source/CEOOCPlan/HarHeadOverrideUtility.cs`
- `1.6/Defs/HeadTypeDefs/HeadTypeDefs_President.xml`
- `1.6/Defs/PawnKindDef/PawnKinds_President.xml`
- `1.6/Patches/Patch_PresidentAppearance.xml`

## 一句话总结

这次问题的根因不是 `forcedHeadTypeDef` 失效，而是 `Wolfein` 的最终可见头主图由 HAR 头变体控制；最终解决办法是把社长的 HAR `headVariant` 也锁定到 `WolfeinHead11`。
