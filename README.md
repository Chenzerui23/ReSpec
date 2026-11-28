# ReSpec · 骑马与砍杀2 洗点 MOD

> 在**角色加点界面**里把加错的**属性点**、**专精点**退回来重加，或者把选错的**技能专长（Perk）**清掉重选。

- 游戏版本：Mount & Blade II: Bannerlord **v1.5.7**（客户端 .NET 6 运行时）
- 依赖：**无**。不使用 Harmony，不需要任何前置模块
- 平台：单人战役
- 许可证：MIT
- **Steam 创意工坊**：[ReSpec - Character Respec](https://steamcommunity.com/sharedfiles/filedetails/?id=3846812053)（订阅即安装）

![ReSpec 封面](module/preview.png)

---

## 1. 功能

| 功能 | 说明 |
| --- | --- |
| 只洗属性点 | 退回已投入的属性点，保留基础属性和专长赠点 |
| 只洗专精点 | 退回已投入的专精点，保留专长赠点 |
| 属性点 + 专精点 | 上面两项一起做 |
| 改名 | 在角色界面把当前角色的名字改掉（不受「家族成员」限制） |
| 修复异常数值 | 旧存档属性低于 1 或专精为负数时，菜单显示修复选项 |
| 重选全部技能专长 | 清掉已选专长（Perk），回界面重新挑。**只清技能等级够、能重新点回来的**；等级不够的会保留，避免永久丢专长 |

**不会改变**：技能等级、技能经验、特质、装备、角色等级。

## 2. 安装

### 方式 A：Steam 创意工坊（推荐）

1. 打开 [创意工坊页面](https://steamcommunity.com/sharedfiles/filedetails/?id=3846812053)，点 **订阅**。
2. 启动游戏，在启动器 **Mods** 里勾选 `ReSpec - Character Respec`。
3. 进游戏，在角色加点界面使用（见第 3 节）。

订阅后 Steam 会把模块下载到
`...\steamapps\workshop\content\261550\3846812053`，启动器会自动识别；没出现就重启
Steam 和启动器。

> 工坊版和手动安装版**二选一**。如果 `Modules\ReSpec` 里还放着手动版，启动器会优先加载
> 本地这份，可能和工坊版版本不一致。

### 方式 B：手动安装

1. 把 `ReSpec` 文件夹整个放到：
   `...\Mount & Blade II Bannerlord\Modules\ReSpec\`
   目录里应当能直接看到 `SubModule.xml`。
2. 启动器 → **Mods** → 勾选 `ReSpec - Character Respec` → 开始游戏。

`ReSpec` 文件夹内容：

```
ReSpec/
├─ SubModule.xml
├─ LICENSE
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

![按钮位置示意](docs/screenshot.svg)

> 右上角上方是「洗点 ReSpec」，下方是「改名 Rename」；按 `F8` 也能打开洗点菜单。

### 常见问题

| 现象 | 处理 |
| --- | --- |
| 右上角没有「洗点 ReSpec」按钮 | 按 `F8`；确认启动器已勾选模块；重开角色界面 |
| 启动器 Mods 列表里没有 ReSpec（工坊版） | 重启 Steam 和启动器；确认已订阅，且 `workshop\content\261550\3846812053` 存在 |
| 洗点后数值没变 / 界面没刷新 | 关掉角色界面再打开；仍不行请看 `文档\Mount and Blade II Bannerlord\Logs\ReSpec.log` |
| 启动器/MOD 提示“应用程序控制策略已阻止此文件”(0x800711C7) | 这是 Windows 智能应用控制（SAC）拦截未签名 DLL：Windows 安全中心 → 应用和浏览器控制 → 智能应用控制 → 关闭，重启电脑（关闭后需重置系统才能再开） |
| 和别的 MOD 冲突吗 | 不使用 Harmony，只挂一个独立按钮图层；理论上不冲突。真遇到崩溃，先只留 ReSpec 复现 |
| 多人游戏能用吗 | 不支持，模块标记为 `Singleplayer` |
| 会丢技能等级 / 装备吗 | 不会。只退属性点、专精点，清可重选的专长；技能等级、经验、特质、装备、角色等级不变 |
| 怎么更新 | 工坊版由 Steam 自动更新；手动版替换 `Modules\ReSpec` 后重启启动器 |
| 怎么卸载 | 取消订阅；启动器取消勾选；如果装过手动版，删除 `Modules\ReSpec` |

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

已发布：<https://steamcommunity.com/sharedfiles/filedetails/?id=3846812053>
（Item ID `3846812053`，Public，内容 1,005,872 字节）

### 首次发布

1. 确认游戏目录下有 `bin\Win64_Shipping_Client\TaleWorlds.MountAndBlade.SteamWorkshop.exe`，
   并且 Steam 客户端已登录。
2. 把 `dist\ReSpec` 复制到 `...\Mount & Blade II Bannerlord\Modules\ReSpec`
   （**不要**同时留在创意工坊目录里，否则游戏会优先加载本地 Modules 版本）。
3. 编辑 `workshop\ReSpec.Create.xml`，把 `ModuleFolder`、`Image` 改成绝对路径。
   **路径里的 `&` 必须写成 `&amp;`**（例如 `Mount &amp; Blade II Bannerlord`）。
   **XML 第一行必须是 `<Tasks>`，不要写 `<?xml version="1.0" ...?>` 声明**：
   实测带声明时上传器会打印 `Starting...` / `Finished...` 后**静默退出**，既不报错也不上传。
   首次 Create 可以先用短简介，创建成功后再用 `tools\WorkshopItemUpdater` 写完整简介。
4. 从游戏 `bin\Win64_Shipping_Client` 目录运行：

   ```cmd
   TaleWorlds.MountAndBlade.SteamWorkshop.exe "D:\path\to\ReSpec.Create.xml"
   ```

5. 看到 `Item created. Item ID is ...` 和 `Uploading done!` 即成功；
   `Status: k_EItemUpdateStatusInvalid 0/0` 一般代表已经传完。
6. 首次上传后到创意工坊页面确认《创意工坊法律协议》、简介、标签和封面。

### 更新

直接改 `workshop\ReSpec.Update.xml`（已填 ItemId `3846812053`），同样从
`bin\Win64_Shipping_Client` 运行；**同样不要写 XML 声明**：

```cmd
TaleWorlds.MountAndBlade.SteamWorkshop.exe "D:\path\to\ReSpec.Update.xml"
```

如果只想改简介/标签/可见性、不想重新上传内容，可以用
`tools\WorkshopItemUpdater`（Steamworks.NET）：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\WorkshopItemUpdater\build.ps1

Push-Location "...\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client"
& "<仓库目录>\tools\WorkshopItemUpdater\bin\UpdateItem.exe" `
  3846812053 `
  - `
  - `
  "<仓库目录>\docs\workshop-description.bbcode.txt" Public "v1.4.5"
Pop-Location
```

工具会写 `Utility`、`UI`、`Singleplayer`、`v1.5.7` 四个标签（Steam Web API 只回读标签数量，
不返回名字，属正常现象）。详细的 XML 说明见 [workshop/README.md](workshop/README.md)。

## 9. 目录结构

```
.
├─ build.ps1                 # 一键编译 + 组装 dist\ReSpec
├─ module/                   # 模块骨架（SubModule.xml、LICENSE、prefab、封面图、配置）
│  ├─ SubModule.xml
│  ├─ LICENSE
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
├─ tools/WorkshopItemUpdater/ # 更新创意工坊简介/标签/内容（Steamworks.NET）
└─ docs/                     # 说明图、创意工坊简介（.bbcode.txt）、日志留档
```

## 10. English

**ReSpec** adds a *ReSpec* button to the top-right corner of the Bannerlord character development
screen (press **F8** if the button is not visible). It can refund invested attribute or focus
points while keeping perk bonuses, clear perks you can re-pick at your current skill level, or
rename the current character. Skill levels, skill XP, traits and character level are left
untouched. If an older save has an attribute below 1 or negative focus, a repair option appears.

Requires Mount & Blade II: Bannerlord **v1.5.7**. No Harmony, no other dependency.
Build with `.\build.ps1` or `dotnet build src\ReSpec\ReSpec.csproj`.

**Steam Workshop:** <https://steamcommunity.com/sharedfiles/filedetails/?id=3846812053>
— subscribe to install.

## 11. 许可

MIT，见 [LICENSE](LICENSE)。

## 仓库

- GitHub（主）：https://github.com/Chenzerui23/ReSpec
- Steam 创意工坊：https://steamcommunity.com/sharedfiles/filedetails/?id=3846812053

## 12. 更新日志


### v1.4.5
- 模块名改为纯英文，避免启动器显示乱码。
- 创意工坊封面和简介更新：标出「洗点 ReSpec」「改名 Rename」按钮与 F8 快捷键。
- 发布到 Steam 创意工坊（Item ID `3846812053`）。

### v1.4.4
- 新增「改名 Rename」按钮：在角色界面直接重命名当前角色（走 Hero.SetName），不受原版「家族成员才能改名」的限制。

### v1.4.3
- 新增「修复异常数值」：校准被旧版洗点 bug 扣坏的属性/专精；补充测试用例。

### v1.4.2
- 修复：洗点后再重选专长，会把专长赠送的属性/专精点**重复扣除**（VigorousSmith、StrongSmith、EnduringSmith、WeaponMasterSmith、Durable、Steady、Strong 这批赠点专长），严重时属性会被扣到 0、专精变负数。
- 修复：洗点误用整个角色面板的 ExecuteReset()，会撤销同一界面里**其他角色**尚未确认的加点；现在只丢弃当前角色的暂存改动。
- 新增 tools/ReSpecHarness 测试工程（见第 13 节）。

### v1.4.1
- 重选专长只清除「技能等级足够、能重新点回来」的专长；等级不够的保留，避免永久丢失。

### v1.4.0
- 精简为四个选项，移除「重置技能等级」，避免技能归零后专长无法重选。

## 13. 测试

tools/ReSpecHarness 会加载本机 v1.5.7 的游戏程序集与正式构建的 ReSpec.dll，在内存里构造角色并跑真实代码路径：

```powershell
# 1. 构建模块
.\build.ps1

# 2. 构建测试工程（csc 直接编译，不需要 NuGet）
#    见 tools/ReSpecHarness/README.md 里的完整命令

# 3. 运行
dotnet tools\ReSpecHarness\bin\ReSpecHarness.dll "<游戏目录>" "dist\ReSpec\bin\Win64_Shipping_Client\ReSpec.dll"
```

当前用例：退款数学、专长可重选判定、基础洗点、重复洗点幂等、**赠点专长不被二次扣除**。