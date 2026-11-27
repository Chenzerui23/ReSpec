# ReSpec · 骑马与砍杀2 洗点 MOD

> 在**角色加点界面**里把加错的**属性点**、**专精点**退回来重加，或者把选错的**技能专长（Perk）**清掉重选。

- 游戏版本：Mount & Blade II: Bannerlord **v1.5.7**（客户端 .NET 6 运行时）
- 依赖：**无**。不使用 Harmony，不需要任何前置模块
- 平台：单人战役
- 许可证：MIT

![界面示意](docs/screenshot.svg)

---

## 1. 功能

| 功能 | 说明 |
| --- | --- |
| 只洗属性点 | 六项属性全部回到 **1**，多出来的点数退回「未分配属性点」 |
| 只洗专精点 | 所有技能的专精清零，点数退回「未分配专精点」 |
| 属性点 + 专精点 | 上面两项一起做 |
| 改名 | 在角色界面把当前角色的名字改掉（不受「家族成员」限制） |
| 重选全部技能专长 | 清掉已选专长（Perk），回界面重新挑。**只清技能等级够、能重新点回来的**；等级不够的会保留，避免永久丢专长 |

**不会改变**：技能等级、技能经验、特质、装备、角色等级。

## 2. 安装

1. 把 `ReSpec` 文件夹整个放到：
   `...\Mount & Blade II Bannerlord\Modules\ReSpec\`
   目录里应当能直接看到 `SubModule.xml`。
2. 启动器 → **Mods** → 勾选 `ReSpec - 角色洗点 / Character Respec` → 开始游戏。

`ReSpec` 文件夹内容：

```
ReSpec/
├─ SubModule.xml
├─ preview.png
├─ ModuleData/ReSpec/config.xml
├─ GUI/Prefabs/ReSpecPanel.xml
└─ bin/Win64_Shipping_Client/ReSpec.dll
```

## 3. 使用

1. 在战役地图上按 `C`（或点角色按钮）打开**角色加点界面**。
2. **右上角**会出现按钮：**洗点 ReSpec**（看不到就按 `F8`）。
3. 弹出选择框，选一项：
   - `只洗属性点 Attributes only`
   - `只洗专精点 Focus only`
   - `属性点 + 专精点 Attributes + focus`
   - `重选全部技能专长 Re-pick all perks`
4. 点 **确认 Confirm**：
   - 洗点类：属性/专精立刻重置，退回的点数在「未分配」里；
   - 专长类：专长清空，对应档位重新可选，挑完点「完成」生效。

> 只显示当前有内容可洗的选项：没加过属性点就不会出现「只洗属性点」。

## 4. 配置（可选）

`Modules\ReSpec\ModuleData\ReSpec\config.xml`，删掉即恢复默认：

```xml
<ReSpecConfig>
  <AllowCompanions>true</AllowCompanions>
</ReSpecConfig>
```

| 选项 | 默认 | 说明 |
| --- | --- | --- |
| `AllowCompanions` | `true` | `false` 时只允许给主角洗点，切到同伴会提示 |

## 5. 实现原理（给后续维护用）

v1.5.7 的角色界面是 `SandBox.GauntletUI.GauntletCharacterDeveloperScreen`（装了 War Sails 时实际是它的子类
`NavalDLC.GauntletUI.CharacterDeveloper.GauntletNavalCharacterDeveloperScreen`，共用同一个 prefab），
数据源是 `CharacterDeveloperVM`，角色数据在 `CharacterDeveloperHeroItemVM` 里。

原版界面是“事务式”的：加点只记在 ViewModel 里，点「完成」才通过 `HeroDeveloper.AddAttribute/AddFocus`
写进存档，而且**只能加不能减**。所以本 MOD 不去改原版的加点流程，而是：

1. **驱动**：不使用 Harmony。`MBSubModuleBase.OnApplicationTick` 每帧检查
   `ScreenManager.TopScreen` 是不是角色界面；是就挂载按钮图层，并监听 `F8`。
   这是官方扩展点，模块不加载任何第三方程序集（早期版本内置过 Harmony，会在 .NET 6 宿主上加载崩溃）。
2. **按钮**：向屏幕 `AddLayer` 一个独立的 `GauntletLayer`，加载本 MOD 的 prefab `ReSpecPanel`。
   独立图层不覆盖、不修改原版 prefab，游戏更新 prefab 不会连坐。
3. **退点**：`RespecEngine` 直接操作 `Hero`——
   属性：`HeroDeveloper.RemoveAttribute(attr, value - 1)`，再 `UnspentAttributePoints += 退掉的点数`；
   专精：`HeroDeveloper.RemoveFocus(skill, focus)`，再 `UnspentFocusPoints += 退掉的点数`。
4. **重选专长**：`Hero.ClearPerks()` 清空，档位由「技能等级 ≥ 专长需求等级」判定，所以立刻可选。
5. **刷新界面**：`CharacterDeveloperHeroItemVM` 构造时缓存了属性值和“原始未分配点数”，
   所以洗点后要同步 `<OrgUnspentAttributePoints>k__BackingField` / `<OrgUnspentFocusPoints>k__BackingField`，
   再调用私有的 `InitializeCharacter()` 重建属性/技能子 ViewModel，最后 `RefreshCharacterValues()`。
   反射目标改名时会记日志并提示“重新打开角色界面”，不会崩游戏。
6. **确认框**：用官方的 `MBInformationManager.ShowMultiSelectionInquiry`，不自己写弹窗。

所有步骤都包在 try/catch 里，失败只写日志（`文档\Mount and Blade II Bannerlord\Logs\ReSpec.log`），
不会把异常抛回游戏。

## 6. 构建

### 方式 A：一键脚本（推荐，不需要 NuGet）

```powershell
.\build.ps1 -BannerlordDir "D:\Steam\steamapps\common\Mount & Blade II Bannerlord"
```

产物在 `dist\ReSpec\`，直接丢进游戏的 `Modules` 即可。

脚本会自动找：
- 游戏目录（`-BannerlordDir` / `$env:BANNERLORD_DIR` / 常见 Steam 路径）
- .NET Framework 4.7.2 参考程序集（VS 的 targeting pack，或 NuGet 包 `microsoft.netframework.referenceassemblies.net472`）

### 方式 B：Visual Studio / `dotnet build`

```powershell
$env:BANNERLORD_DIR = "D:\Steam\steamapps\common\Mount & Blade II Bannerlord"
dotnet build .\src\ReSpec\ReSpec.csproj -c Release
```

## 7. 兼容性与已知限制

- 只针对 **v1.5.7** 验证/编译。1.5.x 其它小版本大概率可用，但 `InitializeCharacter` /
  `OrgUnspent*` 这类反射目标改名时会退化为“提示重新打开界面”。
- 重选专长是**全部重挑**：清掉后每个档位都要重新选一遍，原来选对的也会被清掉（技能等级不够重选的专长会自动保留）。
- 洗点免费且无冷却；多人游戏未支持（`ModuleCategory=Singleplayer`）。
- 按钮不显示时用 `F8`，功能等价。

## 8. 发布到 Steam 创意工坊

1. 确认游戏目录下有 `bin\Win64_Shipping_Client\TaleWorlds.MountAndBlade.SteamWorkshop.exe`。
2. 把 `dist\ReSpec` 复制到 `...\Mount & Blade II Bannerlord\Modules\ReSpec`
   （**不要**同时留在创意工坊目录里，否则游戏会优先加载本地 Modules 版本）。
3. 第一次发布：编辑 `workshop\ReSpec.Create.xml`，把 `ModuleFolder` 改成上面的绝对路径、`Image` 改成
   `preview.png` 的绝对路径，然后：

   ```cmd
   cd /d "...\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client"
   TaleWorlds.MountAndBlade.SteamWorkshop.exe "D:\path\to\WorkshopCreate.xml"
   ```

4. 以后更新：用 `workshop\ReSpec.Update.xml`（填 `ItemId` 和 `ChangeNotes`）重复上一步。
5. 上传需要 Steam 云开启；`Status: k_EItemUpdateStatusInvalid 0/0` 一般代表已经传完。

标签建议：`Utility`、`Singleplayer`、`v1.5.7`。

## 9. 目录结构

```
.
├─ build.ps1                 # 一键编译 + 组装 dist\ReSpec
├─ module/                   # 模块骨架（SubModule.xml、prefab、封面图、配置）
│  ├─ SubModule.xml
│  ├─ preview.png
│  ├─ ModuleData/ReSpec/config.xml
│  └─ GUI/Prefabs/ReSpecPanel.xml
├─ src/ReSpec/               # C# 源码
│  ├─ SubModule.cs           # 入口：OnSubModuleLoad / OnApplicationTick
│  ├─ ReSpecDriver.cs        # 每帧判断角色界面是否打开、处理 F8
│  ├─ RespecEngine.cs        # 纯逻辑：退属性点、退专精点、清专长
│  ├─ ReSpecConfig.cs        # 读取 config.xml
│  ├─ Localization.cs        # 中英双语文案
│  ├─ Log.cs                 # 文件日志
│  ├─ ReSpec.csproj
│  └─ UI/
│     ├─ ReSpecPanelVM.cs    # 悬浮按钮的数据源
│     └─ RespecPanel.cs      # 图层注入、确认框、界面刷新
├─ workshop/                 # 创意工坊上传模板
└─ docs/                     # 说明图与日志留档
```

## 10. English

**ReSpec** adds a *ReSpec* button to the top-right corner of the Bannerlord character development
screen (press **F8** if the button is not visible). It can refund every spent attribute point
(attributes go back to 1), every spent focus point (focus goes back to 0), or clear all chosen
perks so you can pick them again. Skill levels, skill XP, traits and character level are left
untouched.

Requires Mount & Blade II: Bannerlord **v1.5.7**. No Harmony, no other dependency.
Build with `.\build.ps1` or `dotnet build src\ReSpec\ReSpec.csproj`.

## 11. 许可

MIT，见 [LICENSE](LICENSE)。

## 仓库

- GitHub（主）：https://github.com/Chenzerui23/ReSpec

## 12. 更新日志


### v1.4.4
- 新增「改名 Rename」按钮：在角色界面直接重命名当前角色（走 Hero.SetName），不受原版「家族成员才能改名」的限制。

### v1.4.2
- 修复：洗点后再重选专长，会把专长赠送的属性/专精点**重复扣除**（VigorousSmith、StrongSmith、EnduringSmith、WeaponMasterSmith、Durable、Steady、Strong 这批赠点专长），严重时属性会被扣到 0、专精变负数。
- 修复：洗点误用整个角色面板的 ExecuteReset()，会撤销同一界面里**其他角色**尚未确认的加点；现在只丢弃当前角色的暂存改动。
- 新增 	ools/ReSpecHarness 测试工程（见第 13 节）。

### v1.4.1
- 重选专长只清除「技能等级足够、能重新点回来」的专长；等级不够的保留，避免永久丢失。

### v1.4.0
- 精简为四个选项，移除「重置技能等级」，避免技能归零后专长无法重选。

## 13. 测试

	ools/ReSpecHarness 会加载本机 v1.5.7 的游戏程序集与正式构建的 ReSpec.dll，在内存里构造角色并跑真实代码路径：

```powershell
# 1. 构建模块
.\build.ps1

# 2. 构建测试工程（csc 直接编译，不需要 NuGet）
#    见 tools/ReSpecHarness/README.md 里的完整命令

# 3. 运行
dotnet tools\ReSpecHarness\bin\ReSpecHarness.dll "<游戏目录>" "dist\ReSpec\bin\Win64_Shipping_Client\ReSpec.dll"
```

当前用例：退款数学、专长可重选判定、基础洗点、重复洗点幂等、**赠点专长不被二次扣除**。