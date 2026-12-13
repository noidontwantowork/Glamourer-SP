# Glamourer SP 1.7.1.6 变更说明

本版本基于 **Glamourer CN 1.7.1.6**（上游 `MeowZWR/Glamourer-CN`，标签 `1.7.1.6-cn`，commit `62cb79c5bede6106ccfda3b63cc675d2ff4bcc80`）重新移植 SP 的全部增强，在 1.7.1.6 新增的「坐骑替换」模块之上保持 SP 对坐骑/宠物/召唤物/配饰的「应用到目标」与「自动执行集」支持。

---

## 1. 版本与元数据

| 项目 | 值 |
| --- | --- |
| 主窗口标题 | `Glamourer SP v1.7.1.6` |
| 插件名称 `Name` | `Glamourer SP` |
| 简短描述 `Punchline` | 改变和保存玩家外观。 |
| 完整描述 `Description` | 为玩家提供更改保存自定义外貌和装备外观的功能。／将预览选项添加到了Penumbra的“模组-更改项目”选项卡中。／SP版本增加了对坐骑/宠物/召唤物的应用设计和自动执行支持。／需要安装并启用Penumbra才能工作。 |
| `AssemblyVersion` / `FileVersion` | `1.7.1.6` |
| `Product` | `Glamourer SP` |
| `InternalName` / `AssemblyName` / `RootNamespace` | 保持 `Glamourer`（见 §6） |

注意：上游 1.7.1.6 自己的 `AssemblyVersion` 是 `9.0.0.1`（上游跳号），SP 版统一采用 `1.7.1.6`。

---

## 2. 上游 1.7.1.6 带来的变化（必须先理解）

1.7.1.6 相对 1.7.1.5 只改了 10 个文件（`git diff 1.7.1.5-cn 1.7.1.6-cn -- Glamourer/`：`+1397 / -3`），其中 6 个是全新的「坐骑替换」模块：

| 文件 | 行数 | 作用 |
| --- | --- | --- |
| `MountReplacement\MountReplacementApplier.cs` | 584 | 规则应用器：生成 Penumbra 临时 mod 替换坐骑模型/PAP/音效/缩放 |
| `MountReplacement\MountReplacementManager.cs` | 335 | 规则表与存档（`MountReplacementRule { Source, Target, Enabled }`） |
| `MountReplacement\PapLoadTable.cs` | 196 | PAP 动画表加载 |
| `MountReplacement\Gui\MountReplacementTab.cs` | 125 | 「坐骑替换」标签页 |
| `MountReplacement\Gui\MountCombo.cs` | 112 | 坐骑下拉框 |
| `MountReplacement\Gui\MountActorDrawer.cs` | 31 | 角色页里的坐骑替换抽屉 |

其余 4 个改动点：

| 文件 | 改动 |
| --- | --- |
| `Config\Configuration.cs` | 新增 `public bool ShowMountReplacementPanel { get; set; } = false;` |
| `Gui\MainTabBar.cs` | 注册 `MountReplacementTab` |
| `Gui\Tabs\ActorTab\ActorPanel.cs` | 注入 `MountActorDrawer _mountDrawer`，并在 `:322` 调 `_mountDrawer.Draw(_selection.Identifier);` |
| `Gui\Tabs\SettingsTab\SettingsTab.cs` | 加「显示坐骑替换面板」复选框 |

**关键判断**：`HumanModelPolicy.cs` 在 1.7.1.6 中**没有任何改动**，原文仍是

```csharp
public static bool AllowsHumanModelOverride(in ActorIdentifier identifier)
    => identifier.Kind is ObjectKind.Companion
     || identifier is { Type: IdentifierType.Owned, Kind: ObjectKind.BattleNpc };
```

只放行 **宠物（`Companion`）** 与 **当前世界玩家拥有的战斗 NPC（`Owned BattleNpc`，即陆行鸟伙伴、召唤兽）**；`Mount` 与 `Ornament` 仍被拒。这个策略在 1.7.1.6 被 5 处代码引用：

| 调用点 | 作用 |
| --- | --- |
| `Services\DesignApplier.cs:51` | `CanApplyTo` 判定，非人形且不在策略内返回 `TargetNonHuman` |
| `State\InternalStateEditor.cs:36` | `ChangeModelId` 判定，非人形且不在策略内直接 `return false` |
| `Gui\Tabs\ActorTab\ActorPanel.cs:313` | 决定是否绘制「变为人类」按钮（button 在 `:315`，`_stateManager.TurnHuman` 在 `:318`） |
| `Automation\CompanionAutoManager.cs:77` | `IsLocalPlayerCompanion` 判定 |
| `Automation\AutoDesignApplier.cs:361` | 自动执行集应用前的非人形拦截（SP 新增） |

---

## 3. 上游「坐骑替换」与 SP「坐骑变人形」的区别

两者互不替代，可同时启用：

| 维度 | 上游 `MountReplacement`（1.7.1.6 新增） | SP 的 `HumanModelPolicy` 扩展 |
| --- | --- | --- |
| 效果 | 把坐骑 A 的模型换成坐骑 B | 把坐骑/宠物/召唤物/配饰的 actor 变成人形角色，套用任意人形设计 |
| 数据形态 | `MountReplacementRule { Source, Target }`，整型坐骑 id | `ActorState` 的 `ModelId = 0` + `Customize` + `Equipment` |
| 实现层 | Penumbra 临时 mod 做模型/PAP/音效/缩放文件替换（`TemporaryModTag = "GlamourerMountReplacement"`） | Glamourer 的 state 系统 + Penumbra 资源重定向 |
| 作用范围 | 只对自己骑的坐骑（`IsLocalPlayerMount`） | 任意可定位的 actor（自己/他人/GPose 对象） |
| 能否变成玩家外观 | 不能 | 能 |

因为 SP 生效后 actor 已经是 human character（`ModelCharaId` 不再是坐骑 id），上游对坐骑模型路径的文件替换不会再被读取，所以两者同时开启时以 SP 的人形外观为准，不会打架。

---

## 4. SP 的改动方式

### 4.1 只扩展策略单点，不替换各处判定

```csharp
/// <summary> Mounts, companions and ornaments can be turned into humans as well in the SP version. </summary>
public static bool AllowsHumanModelOverride(in ActorIdentifier identifier)
    => identifier.Kind is ObjectKind.Companion or ObjectKind.Mount or ObjectKind.Ornament
     || identifier is { Type: IdentifierType.Owned, Kind: ObjectKind.BattleNpc };
```

一处改动同时放开 §2 表中除 `AutoDesignApplier` 外的 4 个调用点。

### 4.2 「添加到自动执行集」接受非人形目标

`Gui\Tabs\AutomationTab\SetPanel.cs` 的目标有效性判定（约 `:562`）：

```csharp
var targetValid = data.Valid
  && (data.Objects[0].IsHuman(humans) || HumanModelPolicy.AllowsHumanModelOverride(target));
```

这样把坐骑/宠物/配饰设成「当前目标」时，`添加当前目标` 与 `分配给当前目标` 两个按钮都会亮起。同时新增 `using Glamourer.State;`。

### 4.3 非人形对象在自动执行集里能被解析成「永久标识」

`Automation\AutoDesignManager.cs` 的 `CreateNpcs` 原本只用 `manager.Data.ToName(kind, dataId)` 配 `BNpcs`/`ENpcs` 名称词典反查，坐骑/宠物/配饰会得到空数组，导致 `IdentifierValid` 失败、无法加入执行集。SP 在方法开头加了一条提前返回：

```csharp
if (identifier.Kind is ObjectKind.Mount or ObjectKind.Companion or ObjectKind.Ornament)
    return [identifier.CreatePermanent()];
```

### 4.4 自动执行应用链路放行非人形对象

`Automation\AutoDesignApplier.cs` 有四处调整：

| 位置 | 调整 |
| --- | --- |
| `Reduce` | `var actorIsHuman = actor.IsCharacter && _humans.IsHuman((uint)actor.AsCharacter->ModelContainer.ModelCharaId);`，再 `if (!actorIsHuman && !_companions.Contains(set) && !HumanModelPolicy.AllowsHumanModelOverride(state.Identifier)) return;` |
| `ApplyNew` | `else if (_objects.TryGetValueAllWorld(id, out data) \|\| TryGetNonOwnedObject(id, out data))` |
| 新增 `TryGetNonOwnedObject` | 坐骑/宠物/配饰只作为「拥有对象」存在，不回退到非拥有 NPC 查找（避免影响同名的其他玩家的对象） |
| `GetPlayerSet` | `case IdentifierType.Owned:` 在回退 `CreateNpc` 前插入 `if (identifier.Kind is not (ObjectKind.BattleNpc or ObjectKind.EventNpc)) { set = null; return false; }` |

这一条是「只对选定玩家的那一个坐骑/宠物生效」的关键：名字词典回退会命中所有同名对象，提前返回则只会匹配到拥有者本人那一只。

### 4.5 主窗口标题

`Gui\MainWindow.cs` 的 `GetLabel()` 四个分支去掉上游的 `-cn` 后缀，改为 `Glamourer SP` / `Glamourer SP v{Version}`（含匿名模式两个分支），窗口标识仍保留 `###GlamourerMainWindow`。

---

## 5. LightlessSync 的现状

这一版**没有**为 LightlessSync 添加任何额外通道或载荷，也没改 Penumbra。原因与现状如下：

1. LightlessSync 3.3.3.0 的 `PlayerData\Pairs\PairTrackedObjectKinds.cs` 已经把 `MinionOrMount`、`Pet`、`Companion`、`FashionAccessory` 都列进了 `All`，`PlayerData\Handlers\PairHandler.cs` 会为每个 owned kind 建一个 `PairOwnedObjectHandler`。
2. LightlessSync 的 Glamourer 字段用的是 `ObjectStringCharacterFieldDefinition`，`IsPlayerOnly => false`，`ImportFull/ExportFull` 遍历 `GlamourerData` 这个 `Dictionary<ObjectKind,string>`，所以 owned object 的 state 本身能被携带。
3. 因此 LightlessSync 侧不需要任何修改，SP 只要保证：
   - 采集时 `GetStateBase64(objectIndex)` 能拿到 state（`Api\ApiHelpers.cs` 的 `FindState` 用 `stateManager.GetOrCreate`，按需建 state、不限 Kind）；
   - 应用时 `ApplyAllByObjectIndex` → `StateApi.ApplyState` → `StateEditor.ApplyDesign` → `InternalStateEditor.ChangeModelId` 能通过。

第 3 条第二点是 SP 扩展 `HumanModelPolicy` 的作用点：`ChangeModelId` 对非人形对象只在策略放行时才继续。**接收端同样需要 SP 版 Glamourer**，因为原版策略只认 `Companion` 与 `Owned BattleNpc`，会把坐骑的 state 丢弃。

> 说明：曾尝试过一条「不依赖接收端插件版本」的路线——让 SP 把坐骑外观编码进 Penumbra 的 mod 资源路径（`GetCollectionForObject` + `AddTemporaryMod` + `SpAppearance` 自定义文件），借 LightlessSync 的 `FileReplacements` 字段同步到接收端。该方案依赖对 Penumbra 打补丁、且需要 `LightlessSync` 侧对文件替换按对象分组做特殊处理，实现风险与维护成本都很高，已整套回滚，最终采用现在的「扩展 `HumanModelPolicy`」路线。

---

## 6. 为什么 `InternalName` 仍然是 `Glamourer`

LightlessSync 用 `Interop\Ipc\IpcCallerGlamourer.cs` 里的

```csharp
new IpcServiceDescriptor("Glamourer", "Glamourer", new Version(1, 3, 0, 10))
```

来发现插件，参数是「内部名 / 显示名 / 最低版本」。把 `InternalName` 或 `AssemblyName` 改成别的名字会让 LightlessSync 直接找不到 Glamourer，整条同步链路失效。

代价是 SP 版与原版 Glamourer **不能同时启用**（Dalamud 以 `InternalName` 作为插件唯一键），装载 SP 前需要先停用原版。

---

## 7. 构建

### 7.1 子模块固定表

`Glamourer 1.7.1.6 源代码` 的子模块必须按 tag `1.7.1.6-cn`（commit `62cb79c5bede6106ccfda3b63cc675d2ff4bcc80`）里的 gitlink 逐个固定，**不能拉分支最新**：

| 子模块 | 仓库 | commit |
| --- | --- | --- |
| `Penumbra.String` | `MeowZWR/Penumbra.String`（`cn`） | `0047603fc16585dd20402059e90604576e67cd3f` |
| `Penumbra.Api` | `MeowZWR/Penumbra.Api`（`.gitmodules` 写 `cn-temp`，实际锁定 `cn` 上的 commit） | `56578a3c303d0a0948e341a93d7c158b943d8985` |
| `Penumbra.GameData` | `MeowZWR/Penumbra.GameData`（`cn`） | `df89c7a5a3b0f3475f78abcf478d490474d1db04` |
| `Glamourer.Api` | `MeowZWR/Glamourer.Api`（`cn`） | `3b6c75dd0ea40b27bd27767fa03fff125c2cfd59`（1.7.1.6 唯一变动，1.7.1.5 是 `c20cd411…`） |
| `Luna` | `MeowZWR/Luna`（`main`） | `98ca28ce823b687a1797ba702e3ad2935fe72453` |
| `Luna/ImSharp` | `MeowZWR/ImSharp`（`gc1.88`） | `4be7fbdd69404f80131cd31ce6296bd7f4ea57a8` |

`Luna.Targa` 目录为空但不需要：`Luna\Luna\Luna.csproj` 只引用 `Luna.Generators`。

踩坑记录：

- `Penumbra.Api` 用 `cn-temp` 分支最新会让 `Penumbra.GameData\Gui\PresetExtensions.cs` 报 `SettingPreset` / `ModState` / `OptionState` / `Penumbra.Api.Preset` 找不到。
- `Luna\ImSharp` 为空会让 `Luna\Luna\Widgets\*.cs` 大量报 `Utf8LabelHandler` / `ImEx` / `StringU8` / `ColorParameter` 找不到。
- 子模块 clone 需要把代理写进 `GIT_CONFIG_*` 环境变量（`GIT_CONFIG_COUNT=1` / `GIT_CONFIG_KEY_0=http.proxy` / `GIT_CONFIG_VALUE_0=http://127.0.0.1:10853`），否则 `git submodule update` 的子进程不走代理。

### 7.2 构建命令

```powershell
$env:DALAMUD_HOME = "$env:APPDATA\XIVLauncherCN\addon\Hooks\dev"
dotnet build "Source\Glamourer\Glamourer.csproj" -c Release
```

需要 .NET 10 SDK（本项目用 `tools\dotnet10`，SDK 10.0.403）。当前构建结果：**0 错误 / 13 警告**（全部为上游原有：MSB3277 版本统一、`git rev-parse` 返回 128、两处 `Luna01` UTF16 字面量提示）。

### 7.3 产物

`Source\Glamourer\bin\Release` 共 26 个非 pdb 文件，`Glamourer.dll` 2,010,112 字节，`FileVersion 1.7.1.6` / `ProductName Glamourer SP`。产物已同步到 `D:\Softwares\Games\FFXIV\Dalamud Plugins\Glamourer\Dev\`，可直接由卫月加载。

---

## 8. 使用说明

### 8.1 手动应用

1. 选中目标（队友、NPC、宠物、陆行鸟伙伴、召唤兽）。
2. 在「设计」页选好设计，按「应用到目标」。
3. 如果目标是宠物/陆行鸟/召唤兽/坐骑/配饰，先按角色页里的「变为人类」把它变成人形——SP 的策略扩展让这个按钮对坐骑与配饰也会出现。

坐骑在游戏里无法被 `/target` 选中，只能在 GPose 里作为目标，或改用自动执行集。

### 8.2 自动执行

1. 在「自动执行」页新建一个执行集，添加设计。
2. 选中目标后按「添加当前目标」（Ctrl：加入次级标识）或「分配给当前目标」（Ctrl：叠加到现有标识）。
3. 对宠物/陆行鸟/召唤兽/坐骑/配饰，这两个按钮现在都可点。

匹配语义：`Owned` 类型的标识会带上 `HomeWorld`、`PlayerName`、`DataId`，因此只会命中「那个玩家的那一只」，不会影响其他玩家的同名坐骑/宠物。

### 8.3 与坐骑替换面板一起用

上游 1.7.1.6 的「坐骑替换」默认隐藏，需要在 `设置` 页勾选「显示坐骑替换面板」。它把坐骑 A 换成坐骑 B，与 SP 的「变成人形」互不替代；同一只坐骑两种都开时，显示的是 SP 的人形外观。

### 8.4 与 LightlessSync 一起用

- LightlessSync 保持原版，不需要任何修改。
- 接收端要能看到坐骑/宠物/配饰的外观，需要同样装 SP 版 Glamourer（原因见 §5 第 3 条）。

---

## 9. 已知限制

1. **设计本身必须是人形**。Glamourer 的设计数据结构里 `ModelId != 0` 就是非人形设计，SP 沿用上游语义：SP 的作用是「把坐骑/宠物/配饰变成人形并套用人形设计」，不提供「把坐骑变成另一只坐骑」——后者请用上游的「坐骑替换」面板。
2. **时尚配饰（Ornament）可以「变为人类」，但不能被 `/target` 选中**，自动执行集里只能用 GPose 选目标。
3. **坐骑不能作为游戏目标**（`TargetSystem->Target`），「分配给当前目标」对坐骑只在 GPose 下可用。
4. **`InternalName` 与原版相同**，不能与原版 Glamourer 同时启用。
5. **上游的「宠物自动执行集」（`CompanionSetPanel`，独立存档 `companion_automation.json`）仍只覆盖陆行鸟/召唤兽与宠物**，SP 没有把它扩展到坐骑——坐骑请用主「自动执行集」（`AutoDesignSet`）。这是刻意为之：两套 UI 的匹配语义不同，混用会产生优先级歧义（`GetPlayerSet` 里 `_companions.TryGetEnabledSet` 优先）。
6. **`CompanionAutoManager.GetAvailableTargets()` 也只产出 `BattleNpc`（陆行鸟 NameId 780 + 召唤兽名单）与 `Companion`**，坐骑与配饰不在其中。

---

## 10. 改动文件清单

相对上游 1.7.1.6，SP 只改了以下 8 个文件（`git diff --no-index --stat` 验证：`8 files changed, 48 insertions(+), 22 deletions(-)`），其余完全一致：

| 文件 | 改动 |
| --- | --- |
| `Glamourer\State\HumanModelPolicy.cs` | 策略加 `Mount` / `Ornament` |
| `Glamourer\Gui\Tabs\AutomationTab\SetPanel.cs` | 加 `using Glamourer.State;`；目标有效性加策略放行 |
| `Glamourer\Automation\AutoDesignManager.cs` | `CreateNpcs` 对 Mount/Companion/Ornament 提前返回永久标识 |
| `Glamourer\Automation\AutoDesignApplier.cs` | 加 `using Dalamud.Game.ClientState.Objects.Enums;`；`Reduce` 放行、`ApplyNew` 用 `TryGetNonOwnedObject`、`GetPlayerSet` 提前返回 |
| `Glamourer\Gui\MainWindow.cs` | `GetLabel()` 去掉 `-cn`，改为 `Glamourer SP` |
| `Glamourer\Glamourer.cs` | `Name => "Glamourer SP"`；启动日志 |
| `Glamourer\Glamourer.json` | Name / Punchline / Description / AssemblyVersion |
| `Glamourer\Glamourer.csproj` | `FileVersion` / `AssemblyVersion` → `1.7.1.6`，`Product` → `Glamourer SP` |
