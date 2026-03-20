# 联合重工 AT 立场反射盾参考分析

## 1. 参考对象

- 参考模组：`参考文档/联合重工-UF Heavy Industries`
- 关键 Def：`参考文档/联合重工-UF Heavy Industries/1.6/Defs/ThingDefs_Buildings/KT_ATFieldGenerator.xml`
- 关键特效：`参考文档/联合重工-UF Heavy Industries/1.6/Defs/Effects/Effects_ATField.xml`
- 关键程序集：`参考文档/联合重工-UF Heavy Industries/1.6/Assemblies/AbsoluteTerrorField.dll`

这套实现不是“角色护盾腰带”式的原版护盾，而是一个范围型建筑护盾，但它的“反射远程攻击”实现思路很值得参考，尤其适合拿来拆出我们自己的角色版反射盾逻辑。

## 2. 这个反射盾到底是什么结构

联合重工的反射盾主体是建筑 `KT_ATFieldGenerator`。

- ThingClass：`ATFieldGenerator.Building_ATFieldGenerator`
- 核心 Comp：`ATFieldGenerator.Comp_AbsoluteTerrorField`
- 属性 Comp：`ATFieldGenerator.CompProperties_AbsoluteTerrorField`

也就是说，它本质上是：

```text
ThingDef(Building)
  -> ThingComp(Comp_AbsoluteTerrorField)
      -> Harmony Patch 拦截多类攻击入口
      -> MapComponent 管理全图活跃护盾
      -> 自绘护盾圆盘 + 命中特效
```

不是把“反射”塞进某个 ProjectileDef，也不是单纯靠 XML 完成，而是标准的：`XML 配参数 + C# 处理拦截`。

## 3. Def 层提供了哪些可调参数

`KT_ATFieldGenerator.xml` 里最关键的是这段：

- 冷却与重启：`cooldownTicks`、`restartEnergyPct`
- 命中特效缩放：`damageScaleMax`、`damageScaleBase`、`damageScaleFactor`
- 反射参数：
  - `reflectMissRadius`
  - `reflectScatterFactor`
  - `reflectEnergyCostFactor`
  - `shieldColorReflect`
- 基础护盾参数：
  - `radiusMin`
  - `radiusMax`
  - `radiusDefault`
  - `maxDamagePerHit`
  - `energyMax`
  - `energyGainPerTick`
  - `energyLossPerDamage`
  - `shieldColor`
  - `shieldTexturePath`

这说明它的设计思路非常清楚：

- XML 只负责“数值和资源配置”
- C# 负责“到底拦什么、怎么反射、怎么扣能量、怎么出特效”

这个模式非常适合我们自己的社长反射盾。

## 4. 它是怎么管理护盾的

程序集里有一个 `ATFieldGenerator.ATFieldManager : MapComponent`。

它做的事很直接：

- 地图维度维护一个 `activeFields` 列表
- `Comp_AbsoluteTerrorField.PostSpawnSetup()` 注册进列表
- `PostDeSpawn()` 时注销
- `Map.MapUpdate` 的 Harmony Patch 里统一调用 `DrawAllFields()` 绘制护盾

这个结构的意义是：

- 不靠每个护盾自己全图扫描
- 各类 Patch 都可以快速拿到“当前地图所有活跃护盾”
- 多个护盾并存时也能统一遍历判断

## 5. 它是怎么判断“拦截成功”的

核心判断基本都收口在 `Comp_AbsoluteTerrorField` 里。

### 5.1 对投射物

关键入口：

- `Patch_Projectile_CheckForFreeInterceptBetween`
- `Comp_AbsoluteTerrorField.CheckIntercept(...)`

逻辑大意：

1. 先看投射物飞行线段是否与护盾圆周相交。
2. 排除无效情况：
   - 护盾未激活
   - 投射物已在护盾内侧
   - `alwaysFreeIntercept`
3. 计算本次命中的伤害成本。
4. 扣除护盾能量。
5. 生成命中特效。
6. 如果是反射模式，则重新生成一个同 Def 的新投射物发射回去；否则直接销毁原弹。

这一点很关键：

```text
联合重工的“反射”不是修改原子弹道，
而是：拦下原弹 -> 原弹销毁 -> 生成一枚新弹反打
```

这比“强行改原 projectile 的方向”稳很多，也更适合 RimWorld 现有 Projectile 体系。

### 5.2 它是怎么“反打”的

`Patch_Projectile_CheckForFreeInterceptBetween` 里能看到：

- 如果原发射者还在同一地图且位置有效，就以原发射者位置附近作为回射目标。
- 使用 `reflectMissRadius` 给一个误差半径。
- 如果拿不到原发射者，就按原飞行反方向加随机散射重新找目标点。
- 之后 `GenSpawn.Spawn` 出同 Def 投射物，再 `Launch(...)`。

这意味着它不是“100% 精确打回枪口”，而是：

- 优先回射到原发射源附近
- 次优为沿反方向散射回去

这个方案对我们很有参考价值，因为它比“严格回原点”更稳定，也更像游戏性设计而不是数学模拟。

## 6. 它对射线/光束是怎么处理的

这里非常值得注意：联合重工对“射线类”并不是统一做反射。

它区分了几类入口：

- `Patch_Beam_Launch`
- `Patch_Verb_ShootBeam_HitCell`
- `Comp_AbsoluteTerrorField.CheckBeamIntercept(...)`
- `Comp_AbsoluteTerrorField.CheckVerbShootBeamIntercept(...)`

从代码看，处理结果更接近：

- 识别射线路径是否与护盾相交
- 扣能量
- 在交点生成拦截特效
- 直接阻断 beam 后续结算

也就是说：

```text
投射物：可反射
Beam / Verb_ShootBeam：主要是拦截阻断，不是真的反射回去
```

这和我们当前策划里“射线类如果无法反射就直接免疫”是高度一致的。

换句话说，联合重工这套代码恰好验证了一个现实可行路线：

- 子弹/火箭/常规射弹 -> 反射
- 光束/射线 -> 免疫或阻断

## 7. 它还顺手拦了哪些东西

这个护盾不只是挡子弹，它还做了额外系统级拦截：

- 爆炸：`Patch_GenExplosion_DoExplosion`
- 爆炸影响格：`Patch_Explosion_AffectCell`
- 轨道轰炸/轰击
- Skyfaller 空投偏移
- 传送/Skip/绑架类位移：`Patch_CompAbilityEffect_Teleport_Apply`
- 心灵仪式类跳跃绑架
- 虫群/坑道兽生成
- 太阳耀斑屏蔽

这些属于 AT 立场建筑的“领域护盾”扩展能力，和我们社长的个人反射盾不是同一需求层级。

所以参考时要分清：

- 可以学它的“拦截框架”
- 但不能把它的“全领域系统护盾”整套搬过来

## 8. 视觉表现怎么做的

### 护盾本体

- `Comp_AbsoluteTerrorField.DrawShield()` 直接在地图上画一个圆形平面网格。
- 普通模式与反射模式分别用不同颜色：
  - 普通：`shieldColor`
  - 反射：`shieldColorReflect`

### 命中特效

- 命中特效 ThingDef：`Mote_ATFieldOctagon`
- thingClass：`ATFieldGenerator.Mote_ATFieldOctagon`
- 每次拦截时根据命中位置和来袭方向设置旋转
- 根据伤害大小缩放特效尺寸

这个点对我们很有启发：

- 不一定非要整球形实时网格动画
- 可以用“常驻护盾 + 命中瞬时盾牌/八边形闪烁”来强化反馈

这和你策划里“护盾受击三帧 + 射入方向盾牌特效”是很接近的。

## 9. 对社长反射盾最有价值的可复用思路

如果把联合重工这套 AT 立场抽象成我们自己的角色反射盾，最值得借的是下面这几个点。

### 9.1 反射实现方式

优先采用：

- 原弹命中判定成功
- 销毁原弹
- 生成同种新弹
- 以护盾拥有者作为发射源
- 朝原发射者附近回射

而不是：

- 试图直接修改飞行中的原 Projectile 方向

前者更稳定，也更符合 RimWorld 现有体系。

### 9.2 射线类处理方式

建议直接借它的判定思路：

- 常规投射物可反射
- Beam / 激光 / Verb_ShootBeam 这类直接阻断或免疫

这和社长策划完全一致，而且比“所有远程都强行反弹”现实得多。

### 9.3 伤害成本不要等于 1:1 免伤

联合重工的设计不是“挡一次不付代价”，而是：

- 按伤害扣能量
- 反射模式额外乘 `reflectEnergyCostFactor`

如果我们后面想给社长反射盾做平衡，也可以沿用这个思路：

- 普通免疫成本较低
- 反射成本更高

即使社长版本最终不做能量条，也可以在 9 秒持续期间用“每次命中消耗护盾耐久/层数”表达同类机制。

### 9.4 命中表现按入射方向生成

联合重工会根据来袭方向计算命中特效角度。

这正好对应你要的：

- 不同角度射入，显示朝向该方向的盾牌类特效

所以“方向感”不是额外幻想功能，是已有成功案例验证过的做法。

## 10. 不适合直接照搬的部分

### 建筑范围护盾 -> 角色个人护盾

联合重工是：

- 以建筑为中心
- 半径圆域拦截
- 护盾边界交线判断

而社长反射盾是：

- 以 Pawn 为中心
- 持续 9 秒
- 只保护自己

所以不能直接把“地图圆域护盾”原样照抄成角色技能。

### 领域型系统拦截

像这些内容不建议第一版带上：

- 爆炸禁用
- 空投偏移
- 传送阻断
- 虫群生成拦截
- 太阳耀斑对抗

这些是联合重工 AT 立场的体系能力，不是社长个人反射盾的必要范围。

### MapComponent 级全图管理

如果我们最终只有“一个角色、一个 9 秒护盾 Buff”，未必需要上地图级管理器。

更轻的路线可能是：

- 给社长挂一个临时 Hediff/Comp
- 只在技能持续期间参与拦截判断

不过如果未来还要加更多个人护盾角色，再考虑抽象成地图级统一管理也不迟。

## 11. 对社长反射盾的建议落地路线

基于联合重工 AT 立场这套实现，社长的反射盾建议这样拆。

### 第一层：先做可靠版

- 持续 9 秒
- 自身周围显示常驻护盾
- 常规投射物命中时：拦截 + 销毁 + 护盾闪烁
- Beam / 射线类：直接阻断或免疫
- 先不做真正回弹

这一步的目标是先把“护盾能挡远程，射线无效”跑稳。

### 第二层：再做反射版

- 对可反射投射物，生成同种新投射物反打
- 回射目标优先原发射者附近
- 加一个误差半径，避免过于机械
- 命中特效按入射方向旋转

这一层基本就是联合重工的投射物反射思路缩成个人版。

### 第三层：最后补表现

- 球形护盾常驻材质
- 护盾受击三帧
- 方向性盾牌闪光
- 护盾开启/结束的淡入淡出

## 12. 最终结论

联合重工这套“反射盾”最有价值的地方，不是它的建筑外观，而是它验证了三个关键结论：

- 远程反射在 RimWorld 里最稳的实现，不是改原弹道，而是“销毁原弹 + 生成新弹反打”。
- 射线类攻击完全可以单独走“阻断/免疫”分支，不必强行反射。
- 视觉反馈最好分成“常驻护盾本体”和“按入射方向生成的命中瞬时特效”两层。

对社长项目来说，这意味着：

- 联合重工的代码路线是可参考的。
- 但应该只借它的“拦截与反射方法”，不要把它的“建筑领域护盾系统”整套搬进角色技能。
- 如果后面要实现社长反射盾，最稳的技术方向已经比较明确：
  - `Projectile` 走反射重发
  - `Beam` 走阻断免疫
  - 表现上走“球形护盾 + 方向性受击特效”
