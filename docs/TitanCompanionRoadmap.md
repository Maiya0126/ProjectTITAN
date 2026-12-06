# Titan伙伴殖民者化路线图

> 本文档记录 Project T.I.T.A.N.未来把特殊编号敲击兽做成「可指挥伙伴」的设计意图与实现路径。
> 当前版本不包含任何殖民者化代码，仅作预留规划。实际开发前请先读第9节风险清单。

## 1. 背景与目标

Project T.I.T.A.N. 现有设计里，0号原型体（`TITAN_ThrumboPrototype`）在王者血脉觉醒后会永久转化为人形「零」（`TITAN_ZeroRace`）。这是目前唯一完成人形化的单位。

后续规划两条线：

1. 8个特殊编号实验体，全部做成可指挥伙伴，但功能定位各不相同。
2. 三神兽（战争之痕、虚空行者、繁盛之母）维持现状，长期养在殖民地之外；未来在特定剧情阶段后，允许幻化人形。

目标不是把动物改造成全能殖民者，而是让玩家能像指挥殖民者一样指挥这些特殊单位：找得到、选得中、能征召、能站定、能按指令攻击和使用技能。

## 2. 设计原则

- 不硬改全局 `Pawn.IsColonist`。只对白名单里的race或kind返回 true，避免影响普通动物、商队动物、袭击动物。
- 只开必要子系统。指挥伙伴不等于全能殖民者，工作、社交、心情、意识形态按单位定位逐项开放。
- 纯战斗单位不开放医疗、研究、制作、建造。它们的价值在战斗和现有被动产出。
- 保留动物本体机制。饥饿、训练、畜栏、繁殖、动物行为树能保留的就保留，减少状态搬运。
- 注册表驱动。新增单位只加数据行，不改核心逻辑，方便后续扩展。
- 双版本共享。1.6与1.7共用`Common`下的XML与Source，各自独立DLL，API差异单独核对。
- 与九莲的差异：九莲是整套动物殖民者框架，我们只借接入方式，不追求全能性。

## 3. 九莲参考结论

参考模组：Kyulen - NinetailFox，路径 `D:\Games\steamapps\workshop\content\294100\1612312286`，同时支持1.6与1.7。

规模事实：

- `IncidentWorker_Ninetail.dll`约391KB，504个类型、1566个方法。
- `HardworkingNinetail.dll`约51KB，44个类型、156个方法。
- 合计548个类型、1722个方法。

这不是「加一个殖民者栏条目」的轻量方案，而是完整的动物殖民者框架。它分四层：

### 3.1 身份层

- `Pawn.IsColonist` 的 Postfix：玩家阵营且 `NinetailColonistCache.SpecialDefs.Contains(def)` 时返回 true。
- `SpecialDefs` 在静态构造时扫描全部ThingDef，收集 `thingClass` 是 `AMP_SpecialBody` 子类的项。
- `Pawn.IsColonistPlayerControlled` 的 Postfix：在身份成立的基础上额外要求 `!Dead` 且 `MentalStateDef == null`。

### 3.2 子系统层

`Ninetail_2.InitPawn_Setup`一次性初始化约30个子系统，包括tracker、食物限制、服装、物品栏、装备、意识形态、访客、罪恶、爵位、关系、搬运、阅读、风格、动词、社交关系、环境、征召控制器、药物、健康、灵能、能力、技能、故事、特性、背景、工作设置、基因、异种。

初始化顺序有依赖：技能 → 故事 → 工作设置 → 基因。

### 3.3 行为层

自定义thinkTree `Ninetail`，包含：

- `JobGiver_Orders`：执行玩家下达的征召指令。
- `ThinkNode_ConditionalColonist`：只有被认定为殖民者时才走这套分支。
- `JobGiver_MoveToStandable`、`ThinkNode_QueuedJob`：站定和排队指令。
- Downed、BurningResponse、MentalState子树：倒地、着火、精神崩溃。
- `Animal_PreMain` 插入钩子：保留动物原有行为。
- `JobGiver_GetFood`、`GetRest`、`Meditate`：进食、休息、冥想。
- Follow master：跟随主人。

### 3.4 副作用补丁层

九莲对原版以下位置做了排除或调整，避免动物被算进人类统计：

- `ColonistCount`：殖民者数量统计排除这些动物。
- `DraftColonists`：征召列表排除动物。
- `NeedingColonists`、`StarvingColonists`：食物与饥饿警报。
- `AvailableColonistBeds`：床位统计。
- `Alert_ColonistNeedsRescuing_NeedsRescue`：殖民者待救援警报。
- `RitualRoleColonist_AppliesToPawn`：仪式角色判定。

### 3.5 结论

九莲可以抄的地方是接入方式：白名单身份、征召控制器初始化、自定义thinkTree、副作用补丁。不能照抄的是它的全能性：30个子系统和完整工作系统对TITAN来说太重，也没必要。

## 4. 注册表字段

建议在 `Common` 下新增一个 `TitanCompanionDef`（或在现有 `ThingDef` 上扩展字段），每个单位一行数据。字段如下：

| 字段 | 类型 | 默认 | 说明 |
|---|---|---|---|
| `pawnKind` | string | 无 | 对应的PawnKindDef defName |
| `mode` | 枚举 | `Companion` | `Companion` 进殖民地体系，`StoryOnly` 只走剧情 |
| `colonistBar` | bool | false | 是否显示在顶部殖民者栏 |
| `draftable` | bool | false | 是否可征召 |
| `countsAsColonist` | bool | false | 是否计入殖民者数量、床位、警报 |
| `allowedWorkTypes` | 字符串列表 | 空 | 开放的工作类型，空表示完全不工作 |
| `allowSocial` | bool | false | 是否参与社交与关系 |
| `thinkTree` | string | 无 | 自定义行为树defName |
| `combatRole` | string | 无 | 战斗定位，用于UI提示与AI权重 |
| `storyFormDef` | string | 空 | 未来剧情幻化形态，当前留空 |

设计意图：把「身份」「行为」「工作」「社交」拆成独立开关。同一个框架里，0号可以全开，纯战斗实验体只开身份和征召，三神兽全关。

## 5. 8实验体配置建议

8个编号实验体全部 `trainability Advanced`、`lifeExpectancy 200`、带 `CompProperties_SelfTameOnThreshold`。建议配置：

| 编号 | defName | 战斗力 | 现有功能 | 允许工作 | 允许社交 | 备注 |
|---|---|---|---|---|---|---|
| 7号腐蚀 | `TITAN_No7_AcidThrumbo` | 650 | 毒咬ToxicBite | 无 | 否 | 纯战斗 |
| 13号深渊 | `TITAN_No13_SwampThrumbo` | 600 | 无 | 无 | 否 | 纯战斗 |
| 26号亲卫 | `TITAN_No26_ToyThrumbo` | 290 | 绑定0号，`TITAN_Bond_No26_Guardian`，范围50 | 搬运、驯兽 | 是 | 唯一开放工作的实验体，定位护卫与助手 |
| 42号星辉 | `TITAN_No42_AuroraThrumbo` | 550 | `TitanMultiBond`，可跨种繁殖 | 无 | 否 | 繁殖走动物生物机制，不依赖社交 |
| 45号熔炉 | `TITAN_No45_FireThrumbo` | 600 | 产Chemfuel（3天18），范围10供暖 | 无 | 否 | 被动产出与征召共存 |
| 50号荒魂 | `TITAN_No50_DesertThrumbo` | 290 | 无 | 无 | 否 | 纯战斗 |
| 64号铁壁 | `TITAN_No64_PrairieThrumbo` | 290 | `TitanMultiBond` | 无 | 否 | 纯战斗 |
| 88号繁花 | `TITAN_No88_JungleThrumbo` | 290 | 产MedicineHerbal（4天4），怕火 | 无 | 否 | 被动产出与征召共存 |

统一规则：

- 不开放医疗、研究、制作、建造。
- 26号是唯一例外，开放搬运与驯兽，因为它本来就是0号的亲卫。
- 42号 `allowSocial=false`，跨种繁殖仍由动物繁殖机制处理，不受社交开关影响。
- 所有实验体保留动物饥饿、训练、畜栏逻辑，不接管需求系统。

## 6. 三神兽

三神兽是 `TITAN_Warlord`（战争之痕）、`TITAN_VoidWalker`（虚空行者）、`TITAN_Matriarch`（繁盛之母）。当前设计是不死之身加光环，维持现状。

配置建议：

- `mode = StoryOnly`
- `colonistBar = false`
- `draftable = false`
- `countsAsColonist = false`

它们不进殖民地栏、不可征召、不计殖民者数量，也不参与工作、社交、心情。

未来剧情幻化人形：

- 独立机制，不走殖民者化框架。
- 只替换外观与移动方式，不启用工作、社交、心情。
- 触发条件由剧情设计决定，可能是特定事件、特定道具或特定阶段。
- `storyFormDef` 字段预留，当前留空。

这样三神兽保持「传说中的存在」定位，不会变成长期养在殖民地的宠物。

## 7. 落地顺序

分三批，每批独立可验证：

### 批1：0号与注册表骨架

- 新增 `TitanCompanionDef` 注册表与读取逻辑。
- 0号配置为 `Companion`，全开身份、殖民者栏、征召、工作、社交。
- 实现白名单身份补丁、征召控制器初始化、自定义thinkTree。
- 实现副作用补丁：殖民者数量、征召列表、食物警报、床位、待救援警报、仪式角色。
- 验证点：0号出现在殖民者栏，能征召，能站定，能按指令攻击，能使用兽形技能，觉醒后不重复进栏。

### 批2：8实验体数据行

- 只加数据行，不改核心逻辑。
- 重点验证45号与88号的被动产出在征召状态下仍然工作。
- 重点验证26号的绑定与搬运、驯兽不冲突。
- 重点验证42号跨种繁殖不受 `allowSocial=false` 影响。

### 批3：三神兽幻化

- 等剧情设计确定后再做。
- 只做外观与移动替换，不接殖民者系统。

## 8. 触发条件

满足以下任一条件再启动批1：

- 当前修复版本已上传创意工坊并稳定运行一段时间。
- 玩家反馈明确希望0号前期就能指挥。
- 后续内容设计需要0号参与战斗指挥。

不建议现在做，原因：

- 注册表字段目前是推测，真实需求会修正设计。
- 殖民者化涉及大量原版补丁点，需要专门的测试周期。
- 当前版本还有未上传的修复，先把发布范围保持干净。

## 9. 风险清单

### 9.1 殖民者数量与袭击点数

动物被算进殖民者数量会抬高叙述者财富与袭击点数，也会影响床位、食物统计。必须在 `ColonistCount` 一类统计里排除，或让 `countsAsColonist` 明确控制。

### 9.2 死亡与救援警报

`Alert_ColonistNeedsRescuing`、`NeedsRescue` 会把动物当成需要救援的殖民者。必须按白名单排除，否则会刷出无法处理的警报。

### 9.3 仪式角色

`RitualRoleColonist.AppliesToPawn` 会把动物算成仪式参与者。必须排除，避免仪式界面出现动物或仪式失败。

### 9.4 征召与工作列表

`DraftColonists` 与工作分配界面要按 `allowedWorkTypes` 过滤。纯战斗单位不能出现在工作标签里，否则会尝试分配它做不了的工作。

### 9.5 需求与心情

如果单位没有 `needs.mood`，任何访问心情的 UI 或 AI 都会空引用。指挥伙伴要么不接心情系统，要么初始化完整需求。建议不接。

### 9.6 社交与关系

`allowSocial=false` 的单位不能进社交界面，也不能被求婚、建立关系。42号的跨种繁殖走动物机制，不受影响。

### 9.7 1.6与1.7 API差异

以下位置必须两版分别核对签名与行为：

- `Pawn.IsColonist`、`Pawn.IsColonistPlayerControlled`
- `Pawn.GetGizmos`
- `Pawn_DraftController`
- `ColonistBar.CheckRecacheEntries`
- `Alert_ColonistNeedsRescuing`
- `RitualRoleColonist.AppliesToPawn`

两个DLL独立构建，任何一处只在1.7验证过都可能在1.6红字。

### 9.8 与动物类模组冲突

ADogSaidAnimalProsthetics2一类模组会改动物行为与身体。九莲在 `About.xml` 里专门 `loadBefore` 了它。TITAN接入时也要考虑加载顺序与补丁兼容。

### 9.9 存档兼容

如果新增Pawn子类或注册表字段，必须实现 `ExposeData`。旧存档加载时缺少字段要有默认值，不能直接空引用。

### 9.10 性能

白名单判断会在 `Pawn.IsColonist` 这类高频属性里执行。用静态 `HashSet<string>` 缓存defName，避免每次遍历 DefDatabase。

## 10. 待确认事项

- 26号是否真的开放搬运与驯兽，还是只做纯护卫。
- 42号关闭社交后，玩家是否能接受它不参与殖民地社交。
- 三神兽幻化的剧情触发点与形态定义。
- 0号指挥模式是复用现有 `TITAN_ThrumboPrototype`，还是新增独立PawnKind。
- 8实验体是否全部需要殖民者栏，还是只给其中几个。

## 11. 与九莲的差异对照

| 项目 | 九莲 | TITAN计划 |
|---|---|---|
| 定位 | 全能动物殖民者 | 可指挥伙伴，按单位定位裁剪 |
| 子系统 | 约30个全部初始化 | 只初始化身份、征召、能力、必要需求 |
| 工作系统 | 完整工作类型与优先级面板 | 默认关闭，个别单位开放少量工作 |
| 社交 | 完整社交与关系 | 默认关闭，按单位开放 |
| 行为树 | 完整自定义thinkTree | 复用动物树加征召指令分支 |
| 副作用补丁 | 7处以上 | 按实际接入点逐个核对 |
| 三神兽 | 无对应设计 | StoryOnly，未来独立幻化 |

## 12. 相关文件

- `ProjectTITAN/Common/Defs/ThingDefs_Races/Races_Animal_ThrumboPrototype.xml`：0号种族定义。
- `ProjectTITAN/Common/Defs/ThingDefs_Races/Races_Human_Zero.xml`：零种族与渲染。
- `ProjectTITAN/Source/TITAN_ZeroAscension.cs`：0号觉醒流程。
- `ProjectTITAN/Source/TitanPawnGuard.cs`：生成守卫与0号不育。
- `ProjectTITAN/LoadFolders.xml`：1.6与1.7加载分流。
