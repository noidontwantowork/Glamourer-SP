# Glamourer SP 1.7.1.5 变更说明

本版本基于 **Glamourer CN 1.7.1.5**（上游 `MeowZWR/Glamourer-CN`，标签 `1.7.1.5-cn`）重新移植 SP 的全部增强，并把「应用到目标」「自动执行」两条链路在 1.7.1.5 的新架构上重新对齐。

---

## 1. 版本与元数据

| 项目 | 值 |
| --- | --- |
| 主窗口标题 | `Glamourer SP v1.7.1.5` |
| 插件名称 `Name` | `Glamourer SP` |
| 简短描述 `Punchline` | 改变和保存玩家外观。 |
| 完整描述 `Description` | 为玩家提供更改保存自定义外貌和装备外观的功能。／将预览选项添加到了Penumbra的“模组-更改项目”选项卡中。／SP版本增加了对坐骑/宠物/召唤物的应用设计和自动执行支持。／需要安装并启用Penumbra才能工作。 |
| `AssemblyVersion` / `FileVersion` | `1.7.1.5` |
| `Product` | `Glamourer SP` |
| `InternalName` / `AssemblyName` / `RootNamespace` | 保持 `Glamourer`（见 §5） |

---

## 2. 上游 1.7.1.5 带来的变化（必须先理解）

1.7.1.5 不是一次纯修补，它自己新增了一整套「宠物自动执行集」，并且第一次引入了「非人形对象可以变成人形」的概念。

新增文件：

| 文件 | 作用 |
| --- | --- |
| `State\HumanModelPolicy.cs` | 全局唯一的「哪些对象允许改成人类模型」策略 |
| `Automation\CompanionAutoManager.cs`（344 行） | 宠物自动执行集管理器，独立存档 `companion_automation.json` |
| `Automation\CompanionAutoSet.cs`（159 行） | 宠物执行集数据与匹配规则 |
| `Automation\CompanionAutoApplier.cs` | 宠物执行集应用器 |
| `Gui\Tabs\AutomationTab\CompanionSetPanel.cs` 等 4 个 | 宠物执行集界面 |

`HumanModelPolicy` 原文只有一条判定：

```csharp
public static bool AllowsHumanModelOverride(in ActorIdentifier identifier)
    => identifier.Kind is ObjectKind.Companion
     || identifier is { Type: IdentifierType.Owned, Kind: ObjectKind.BattleNpc };
```

也就是说上游只放行 **宠物（`Companion`）** 与 **当前世界玩家拥有的战斗 NPC（`Owned BattleNpc`，即陆行鸟伙伴、召唤兽）**；`Mount` 与 `Ornament` 仍被拒。这个策略被 4 处代码引用：

| 调用点 | 作用 |
| --- | --- |
| `Services\DesignApplier.cs:51` | `CanApplyTo` 判定，非人形且不在策略内返回 `TargetNonHuman` |
| `State\InternalStateEditor.cs:36` | `ChangeModelId` 判定，非人形且不在策略内直接 `return false` |
| `Gui\Tabs\ActorTab\ActorPanel.cs:309` | 决定是否绘制「变为人类」按钮 |
| `Automation\CompanionAutoManager.cs:77` | `IsLocalPlayerCompanion` 判定 |

其它相关变化：

- `DesignApplier` 主构造恢复 `HumanModelList humans` 参数（1.7.1.4 没有）。
- `AutoDesignManager.AddDesign` 增加可选参数 `ApplicationType type = ApplicationType.All`，`ToDesignObject` 由 `private` 改为 `internal`。
- `SetPanel` 的「添加当前目标 / 分配给当前目标」按钮改用 `data.Objects[0].IsHuman(humans)` 做有效性判定，比 1.7.1.4 更严格。

---

## 3. SP 的改动方式

### 3.1 只扩展策略单点，不再到处替换判定

1.7.1.4 时代的 SP 做法是把 `IsHuman(humans)` 判定整体替换成 `IsCharacter`，这在 1.7.1.5 会与上游新的 `CompanionAutoManager` / `CompanionAutoSet` 语义冲突。因此 1.7.1.5 的 SP 改为**只扩展 `HumanModelPolicy`**，一处改动同时放开上表 4 个调用点：

```csharp
/// <summary> Mounts, companions and ornaments can be turned into humans as well in the SP version. </summary>
public static bool AllowsHumanModelOverride(in ActorIdentifier identifier)
    => identifier.Kind is ObjectKind.Companion or ObjectKind.Mount or ObjectKind.Ornament
     || identifier is { Type: IdentifierType.Owned, Kind: ObjectKind.BattleNpc };
```

### 3.2 「添加到自动执行集」接受非人形目标

`Gui\Tabs\AutomationTab\SetPanel.cs` 的目标有效性判定改为：

```csharp
var targetValid = data.Valid
  && (data.Objects[0].IsHuman(humans) || HumanModelPolicy.AllowsHumanModelOverride(target));
```

这样把坐骑/宠物/配饰设成「当前目标」时，`添加当前目标` 与 `分配给当前目标` 两个按钮都会亮起。

### 3.3 非人形对象在自动执行集里能被解析成「永久标识」

`Automation\AutoDesignManager.cs` 的 `CreateNpcs` 原本只用 `manager.Data.ToName(kind, dataId)` 配 `BNpcs`/`ENpcs` 名称词典反查，坐骑/宠物/配饰会得到空数组，导致 `IdentifierValid` 失败、无法加入执行集。SP 在方法开头加了一条提前返回：

```csharp
if (identifier.Kind is ObjectKind.Mount or ObjectKind.Companion or ObjectKind.Ornament)
    return [identifier.CreatePermanent()];
```

### 3.4 自动执行应用链路放行非人形对象

`Automation\AutoDesignApplier.cs` 有四处调整：

| 位置 | 调整 |
| --- | --- |
| `Reduce` | `var actorIsHuman = actor.IsCharacter && _humans.IsHuman(...)`，再 `if (!actorIsHuman && !_companions.Contains(set) && !HumanModelPolicy.AllowsHumanModelOverride(state.Identifier)) return;` |
| `ApplyNew` | `else if (_objects.TryGetValueAllWorld(id, out data) \|\| TryGetNonOwnedObject(id, out data))` |
| 新增 `TryGetNonOwnedObject` | 坐骑/宠物/配饰只作为「拥有对象」存在，不回退到非拥有 NPC 查找（避免影响同名的其他玩家的对象） |
| `GetPlayerSet` | `case IdentifierType.Owned:` 在回退 `CreateNpc` 前插入 `if (identifier.Kind is not (ObjectKind.BattleNpc or ObjectKind.EventNpc)) { set = null; return false; }` |

这一条是「只对选定玩家的那一个坐骑/宠物生效」的关键：名字词典回退会命中所有同名对象，提前返回则只会匹配到拥有者本人那一只。

### 3.5 主窗口标题

`Gui\MainWindow.cs` 的 `GetLabel()` 四个分支去掉上游的 `-cn` 后缀，改为 `Glamourer SP` / `Glamourer SP v{Version}`（含匿名模式两个分支），窗口标识仍保留 `###GlamourerMainWindow`。

---

## 4. LightlessSync 的现状

这一版**没有**为 LightlessSync 添加任何额外通道或载荷。原因与现状如下：

1. LightlessSync 3.3.3.0 的 `PlayerData\Pairs\PairTrackedObjectKinds.cs` 已经把 `MinionOrMount`、`Pet`、`Companion`、`FashionAccessory` 都列进了 `All`，`PlayerData\Handlers\PairHandler.cs` 会为每个 owned kind 建一个 `PairOwnedObjectHandler`。
2. LightlessSync 的 Glamourer 字段用的是 `ObjectStringCharacterFieldDefinition`，`IsPlayerOnly => false`，`ImportFull/ExportFull` 遍历 `GlamourerData` 这个 `Dictionary<ObjectKind,string>`，所以 owned object 的 state 本身能被携带。
3. 因此 LightlessSync 侧不需要任何修改，SP 只要保证：
   - 采集时 `GetStateBase64(objectIndex)` 能拿到 state（`Api\ApiHelpers.cs` 的 `FindState` 用 `stateManager.GetOrCreate`，按需建 state、不限 Kind）；
   - 应用时 `ApplyAllByObjectIndex` → `StateApi.ApplyState` → `StateEditor.ApplyDesign` → `InternalStateEditor.ChangeModelId` 能通过。

第 2 条正是 SP 扩展 `HumanModelPolicy` 的作用点：`ChangeModelId` 对非人形对象只在策略放行时才继续，这也是「接收端也需要 SP 版 Glamourer」的原因——原版 Glamourer 的策略只认 `Companion` 与 `Owned BattleNpc`。

---

## 5. 为什么 `InternalName` 仍然是 `Glamourer`

LightlessSync 用 `Interop\Ipc\IpcCallerGlamourer.cs` 里的

```csharp
new IpcServiceDescriptor("Glamourer", "Glamourer", new Version(1, 3, 0, 10))
```

来发现插件，参数是「内部名 / 显示名 / 最低版本」。把 `InternalName` 或 `AssemblyName` 改成别的名字会让 LightlessSync 直接找不到 Glamourer，整条同步链路失效。

代价是 SP 版与原版 Glamourer **不能同时启用**（Dalamud 以 `InternalName` 作为插件唯一键），装载 SP 前需要先停用原版。

---

## 6. 构建

### 6.1 子模块固定表

`Glamourer 1.7.1.5 源代码` 的 5 个子模块目录是空的，必须按 tag `1.7.1.5-cn`（commit `d725a3fd64055d4c19faf50abc5b1829ab0a0066`）里的 gitlink 逐个固定，**不能拉分支最新**：

| 子模块 | 仓库 | commit |
| --- | --- | --- |
| `Penumbra.String` | `MeowZWR/Penumbra.String`（`cn`） | `0047603fc16585dd20402059e90604576e67cd3f` |
| `Penumbra.Api` | `MeowZWR/Penumbra.Api`（`.gitmodules` 写 `cn-temp`，实际锁定 `cn` 上的 commit） | `56578a3c303d0a0948e341a93d7c158b943d8985` |
| `Penumbra.GameData` | `MeowZWR/Penumbra.GameData`（`cn`） | `df89c7a5a3b0f3475f78abcf478d490474d1db04` |
| `Glamourer.Api` | `MeowZWR/Glamourer.Api`（`cn`） | `c20cd411f0a228cfbe0707d559fcfbaa6166f9b2` |
| `Luna` | `MeowZWR/Luna`（`main`） | `98ca28ce823b687a1797ba702e3ad2935fe72453` |
| `Luna/ImSharp` | `MeowZWR/ImSharp` | `4be7fbdd69404f80131cd31ce6296bd7f4ea57a8` |

`Luna.Targa` 目录为空但不需要：`Luna\Luna\Luna.csproj` 只引用 `Luna.Generators`。

踩坑记录：

- `Penumbra.Api` 用 `cn-temp` 分支最新会让 `Penumbra.GameData\Gui\PresetExtensions.cs` 报 `SettingPreset` / `ModState` / `OptionState` / `Penumbra.Api.Preset` 找不到。
- `Luna\ImSharp` 为空会让 `Luna\Luna\Widgets\*.cs` 大量报 `Utf8LabelHandler` / `ImEx` / `StringU8` / `ColorParameter` 找不到。

### 6.2 构建命令

```powershell
$env:DALAMUD_HOME = "$env:APPDATA\XIVLauncherCN\addon\Hooks\dev"
dotnet build "Source\Glamourer\Glamourer.csproj" -c Release
```

需要 .NET 10 SDK（本项目用 `tools\dotnet10`，SDK 10.0.402）。当前构建结果：**0 错误 / 13 警告**。

---

## 7. 使用说明

### 7.1 手动应用

1. 选中目标（队友、NPC、宠物、陆行鸟伙伴、召唤兽）。
2. 在「设计」页选好设计，按「应用到目标」。
3. 如果目标是宠物/陆行鸟/召唤兽/坐骑/配饰，先按角色页里的「变为人类」把它变成人形——SP 的策略扩展让这个按钮对坐骑与配饰也会出现。

坐骑在游戏里无法被 `/target` 选中，只能在 GPose 里作为目标，或改用自动执行集。

### 7.2 自动执行

1. 在「自动执行」页新建一个执行集，添加设计。
2. 选中目标后按「添加当前目标」（Ctrl：加入次级标识）或「分配给当前目标」（Ctrl：叠加到现有标识）。
3. 对宠物/陆行鸟/召唤兽/坐骑/配饰，这两个按钮现在都可点。

匹配语义：`Owned` 类型的标识会带上 `HomeWorld`、`PlayerName`、`DataId`，因此只会命中「那个玩家的那一只」，不会影响其他玩家的同名坐骑/宠物。

### 7.3 与 LightlessSync 一起用

- LightlessSync 保持原版，不需要任何修改。
- 接收端要能看到坐骑/宠物/配饰的外观，需要同样装 SP 版 Glamourer（原因见 §4 第 3 条）。

---

## 8. 已知限制

1. **设计本身必须是人形**。Glamourer 的设计数据结构里 `ModelId != 0` 就是非人形设计，SP 沿用上游语义：SP 的作用是「把坐骑/宠物/配饰变成人形并套用人形设计」，不提供「把坐骑变成另一只坐骑」。
2. **时尚配饰（Ornament）可以「变为人类」，但不能被 `/target` 选中**，自动执行集里只能用 GPose 选目标。
3. **坐骑不能作为游戏目标**（`TargetSystem->Target`），「分配给当前目标」对坐骑只在 GPose 下可用。
4. **`InternalName` 与原版相同**，不能与原版 Glamourer 同时启用。
5. **上游新增的「宠物自动执行集」（`CompanionSetPanel`，独立存档 `companion_automation.json`）仍只覆盖陆行鸟/召唤兽与宠物**，SP 没有把它扩展到坐骑——坐骑请用主「自动执行集」（`AutoDesignSet`）。这是刻意为之：两套 UI 的匹配语义不同，混用会产生优先级歧义（`GetPlayerSet` 里 `_companions.TryGetEnabledSet` 优先）。
6. **`CompanionAutoManager.GetAvailableTargets()` 也只产出 `BattleNpc`（陆行鸟 NameId 780 + 召唤兽名单）与 `Companion`**，坐骑与配饰不在其中。

---

## 9. 改动文件清单

相对上游 1.7.1.5，SP 只改了以下 8 个文件，其余完全一致：

| 文件 | 改动 |
| --- | --- |
| `Glamourer\State\HumanModelPolicy.cs` | 策略加 `Mount` / `Ornament` |
| `Glamourer\Gui\Tabs\AutomationTab\SetPanel.cs` | 加 `using Glamourer.State;`；目标有效性加策略放行 |
| `Glamourer\Automation\AutoDesignManager.cs` | `CreateNpcs` 对 Mount/Companion/Ornament 提前返回永久标识 |
| `Glamourer\Automation\AutoDesignApplier.cs` | 加 `using Dalamud.Game.ClientState.Objects.Enums;`；`Reduce` 放行、`ApplyNew` 用 `TryGetNonOwnedObject`、`GetPlayerSet` 提前返回 |
| `Glamourer\Gui\MainWindow.cs` | `GetLabel()` 去掉 `-cn`，改为 `Glamourer SP` |
| `Glamourer\Glamourer.cs` | `Name => "Glamourer SP"`；启动日志 |
| `Glamourer\Glamourer.json` | Name / Punchline / Description / AssemblyVersion |
| `Glamourer\Glamourer.csproj` | `FileVersion` / `AssemblyVersion` → `1.7.1.5`，`Product` → `Glamourer SP` |
