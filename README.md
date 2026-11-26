# ReSpec · 骑马与砍杀2 洗点 MOD

> 在**角色加点界面**里把已经加出去的**属性点**和**专精点**全部退回来，重新分配。
> 技能等级、专精效果（Perk）和特质**不受影响**。

- 游戏版本：Mount & Blade II: Bannerlord **v1.5.7**（客户端 .NET 6 运行时）
- 依赖：**无**。不使用 Harmony，不需要任何前置模块
- 平台：单人战役
- 许可证：MIT

![界面示意](docs/screenshot.svg)

---

## 1. 功能

| 功能 | 说明 |
| --- | --- |
| 洗属性点 | 六项属性全部回到 **1**，把多出来的点数退回到「未分配属性点」 |
| 洗专精点 | 所有技能的专精清零，点数退回到「未分配专精点」 |
| 全部洗点 | 上面两项一起做 |
| 重置技能等级 | 所有技能归零、已选专精清除，**等级与经验保留**（可配置为回到 1 级）。技能是练出来的，没有点数可退 |
| 同伴洗点 | 角色界面左上角下拉切换同伴后，同样可以洗点 |
| 免费 | 不花钱、不消耗物品 |

**不会改变**：技能等级、技能经验、已选专精、特质、等级、装备。
**会改变**：属性值（回到 1）、技能专精（回到 0）、未分配点数。

> 因为属性会被压回 1，依赖属性的部分数值（例如技能学习上限）会随之下降；这是“洗点”的预期结果。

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
├─ GUI/Prefabs/ReSpecPanel.xml
└─ bin/Win64_Shipping_Client/ReSpec.dll
```

## 3. 使用

1. 在战役地图上按 `C`（或点角色按钮）打开**角色加点界面**。
2. 右下角会出现一个按钮：**洗点 ReSpec**（如果没看到，直接按 `F8`）。
3. 弹出选择框，选一项：
   - `只洗属性点 Attributes only`
   - `只洗专精点 Focus only`
   - `属性点 + 专精点 Everything`
   - `重置技能等级 Skill levels reset`（技能归零、专精清除，等级保留，**不可撤销**）
4. 点 **确认 Confirm**，属性/专精立刻重置，退回的点数显示在「未分配」里。

如果当前角色没有可退的点数，会提示「当前角色没有可返还的点数」。

## 4. 配置（可选）

`Modules\ReSpec\ModuleData\ReSpec\config.xml`，删掉即恢复默认：

```xml
<ReSpecConfig>
  <AllowCompanions>true</AllowCompanions>
  <SkillResetClearsUnspentPoints>false</SkillResetClearsUnspentPoints>
</ReSpecConfig>
```

| 选项 | 默认 | 说明 |
| --- | --- | --- |
| `AllowCompanions` | `true` | `false` 时只允许给主角洗点 |
| `SkillResetKeepsLevel` | `true` | 重置技能后保留原等级/经验（掉级很亏）；设 `false` 则连等级一起回到 1 级 |
| `SkillResetClearsUnspentPoints` | `false` | 重置技能等级时是否连「未分配属性点/专精点」一起清零。配合 `SkillResetKeepsLevel=false` 可避免重复领取升级奖励 |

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
4. **刷新界面**：`CharacterDeveloperHeroItemVM` 构造时缓存了属性值和“原始未分配点数”，
   所以洗点后要同步 `<OrgUnspentAttributePoints>k__BackingField` / `<OrgUnspentFocusPoints>k__BackingField`，
   再调用私有的 `InitializeCharacter()` 重建属性/技能子 ViewModel，最后 `RefreshCharacterValues()`。
   反射目标改名时会记日志并提示“重新打开角色界面”，不会崩游戏。
5. **确认框**：用官方的 `MBInformationManager.ShowMultiSelectionInquiry`，不自己写弹窗。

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
- 洗点后**不会**撤销已经点出的专精（Perk）。
- 洗点目前免费且无冷却；多人游戏未支持（`ModuleCategory=Singleplayer`）。
- 按钮不显示时用 `F8`，功能等价。

## 8. 发布到 Steam 创意工坊

1. 确认游戏目录下有 `bin\Win64_Shipping_Client\TaleWorlds.MountAndBlade.SteamWorkshop.exe`。
2. 把 `dist\ReSpec` 复制到 `...\Mount & Blade II Bannerlord\Modules\ReSpec`
   （**不要**同时留在创意工坊目录里，否则游戏会优先加载本地 Modules 版本）。
3. 第一次发布：编辑 `workshop\WorkshopCreate.xml`，把 `ModuleFolder` 改成上面的绝对路径、`Image` 改成
   `preview.png` 的绝对路径，然后：

   ```cmd
   cd /d "...\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client"
   TaleWorlds.MountAndBlade.SteamWorkshop.exe "D:\path\to\WorkshopCreate.xml"
   ```

4. 以后更新：用 `workshop\WorkshopUpdate.xml`（填 `ItemId` 和 `ChangeNotes`）重复上一步。
5. 上传需要 Steam 云开启；`Status: k_EItemUpdateStatusInvalid 0/0` 一般代表已经传完。

标签建议：`Utility`、`Singleplayer`、`v1.5.7`。

## 9. 目录结构

```
.
├─ build.ps1                 # 一键编译 + 组装 dist\ReSpec
├─ module/                   # 模块骨架（SubModule.xml、prefab、封面图）
│  ├─ SubModule.xml
│  ├─ preview.png
│  └─ ModuleData/ReSpec/config.xml
│  └─ GUI/Prefabs/ReSpecPanel.xml
├─ src/ReSpec/               # C# 源码
│  ├─ SubModule.cs           # 入口：OnSubModuleLoad / OnApplicationTick
│  ├─ ReSpecDriver.cs        # 每帧判断角色界面是否打开、处理 F8
│  ├─ RespecEngine.cs        # 纯逻辑：退属性点、退专精点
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

**ReSpec** adds a *ReSpec* button to the bottom-right corner of the Bannerlord character
development screen (press **F8** if the button is not visible). It refunds every spent attribute
point (attributes go back to 1) and/or every spent focus point (focus goes back to 0) into the
unspent pools. Skill levels, perks and traits are left untouched. Works for the main hero and for
companions (pick one in the character dropdown first).

Requires Mount & Blade II: Bannerlord **v1.5.7**. No Harmony, no other dependency.
Build with `.\build.ps1` or `dotnet build src\ReSpec\ReSpec.csproj`.

## 11. 许可

MIT，见 [LICENSE](LICENSE)。


