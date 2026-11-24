# ReSpec · 骑马与砍杀2 洗点 MOD

> 在**角色加点界面**里一键把已经加出去的**属性点**和**专精点**全部退回来，重新分配。
> 技能等级、专精效果（Perk）和特质**不受影响**。

- 游戏版本：Mount & Blade II: Bannerlord **v1.5.7**（客户端 .NET 6 运行时）
- 依赖：**无**。MOD 自带 `0Harmony.dll`（Harmony 2.4.2），不需要另外安装 Bannerlord.Harmony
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
| 同伴洗点 | 角色界面左上角下拉切换同伴后，同样可以洗点 |
| 免费 | 不花钱、不消耗物品（可在后续版本加收费/冷却开关） |

**不会改变**：技能等级、技能经验、已选专精、特质、等级、装备。
**会改变**：属性值（回到 1）、技能专精（回到 0）、未分配点数。

> 因为属性会被压回 1，依赖属性的部分数值（例如技能学习上限）会随之下降；这是“洗点”的预期结果。

## 2. 安装

1. 把 `ReSpec` 文件夹整个放到：
   `...\Mount & Blade II Bannerlord\Modules\ReSpec\`
   目录里应当能直接看到 `SubModule.xml`。
2. 启动器 → **Mods** → 勾选 `ReSpec - 角色洗点 / Character Respec` → 开始游戏。

> 本 MOD 自带 Harmony，**不需要**安装 Bannerlord.Harmony。如果你同时启用了创意工坊里的
> Harmony 模块，游戏会加载两份 Harmony —— 一般仍能运行，但建议二选一，避免与其它 Harmony
> 类 MOD 互相干扰。

`ReSpec` 文件夹内容：

```
ReSpec/
├─ SubModule.xml
├─ preview.png
├─ GUI/Prefabs/ReSpecPanel.xml
└─ bin/Win64_Shipping_Client/
   ├─ ReSpec.dll
   └─ 0Harmony.dll
```

## 3. 使用

1. 在战役地图上按 `C`（或点角色按钮）打开**角色加点界面**。
2. 界面**右下角**会出现一个按钮：**洗点 ReSpec**。
3. 点击后弹出选择框：
   - `只洗属性点 Attributes only`
   - `只洗专精点 Focus only`
   - `属性点 + 专精点 Everything`
4. 选一项 → **确认 Confirm**。
5. 属性/专精立刻重置，退回的点数显示在界面的「未分配」里，可以直接重新加点。

如果当前角色没有可退的点数，会提示「当前角色没有可返还的点数」。

## 4. 实现原理（给后续维护用）

这个版本的游戏（v1.5.7）里，角色界面是 `SandBox.GauntletUI.GauntletCharacterDeveloperScreen`，
数据源是 `CharacterDeveloperVM`，角色数据在 `CharacterDeveloperHeroItemVM` 里。原版界面是“事务式”的：
加点只记在 ViewModel 里，点「完成」才通过 `HeroDeveloper.AddAttribute/AddFocus` 写进存档，而且 **只能加不能减**。
所以本 MOD 不去改原版界面，而是：

1. **注入按钮**：Harmony 补丁挂在屏幕的 `IGameStateListener.OnActivate`（显式接口实现，方法名是
   `...IGameStateListener.OnActivate`）和 `OnFrameTick` 上，屏幕一激活就 `AddLayer` 一个独立的
   `GauntletLayer`，加载本 MOD 自己的 prefab `ReSpecPanel`（一个绑定到 `ReSpecPanelVM` 的悬浮按钮）。
   独立图层的好处：不覆盖/不修改原版 prefab，游戏更新 prefab 时不会连坐。
2. **退点**：`RespecEngine` 直接对 `Hero` 操作——
   属性：`HeroDeveloper.RemoveAttribute(attr, value - 1)`，再 `UnspentAttributePoints += 退掉的点数`；
   专精：`HeroDeveloper.RemoveFocus(skill, focus)`，再 `UnspentFocusPoints += 退掉的点数`。
3. **刷新界面**：原版 `CharacterDeveloperHeroItemVM` 在构造时缓存了属性值和“原始未分配点数”，
   所以洗点后要把 `<OrgUnspentAttributePoints>k__BackingField` / `<OrgUnspentFocusPoints>k__BackingField`
   同步成新值，再调用私有的 `InitializeCharacter()` 重建属性/技能子 ViewModel，最后 `RefreshCharacterValues()`。
   如果这些反射目标在未来的版本里改名，会记日志并提示“重新打开角色界面”，不会崩游戏。
4. **确认框**：用官方的 `MBInformationManager.ShowMultiSelectionInquiry`，不自己写弹窗。

日志：`文档\Mount and Blade II Bannerlord\Logs\ReSpec.log`（同时输出到游戏 rgl 日志）。

## 5. 构建

### 方式 A：一键脚本（推荐，不需要 NuGet）

```powershell
# 需要 .NET SDK（只要里面的 Roslyn 编译器）和 .NET Framework 4.7.2 参考程序集
.\build.ps1 -BannerlordDir "D:\Steam\steamapps\common\Mount & Blade II Bannerlord"
```

产物在 `dist\ReSpec\`，直接丢进游戏的 `Modules` 即可。

脚本会自动找：
- 游戏目录（`-BannerlordDir` / `$env:BANNERLORD_DIR` / 常见 Steam 路径）
- .NET Framework 4.7.2 参考程序集（VS 的 targeting pack，或 NuGet 包 `microsoft.netframework.referenceassemblies.net472`）
- `0Harmony.dll`（`Bannerlord.Harmony` 模块，或 `-HarmonyDll` 指定）。编译时需要它，
  构建脚本会把它一起复制进模块，所以发布出去的 MOD 是免依赖的。

### 方式 B：Visual Studio / `dotnet build`

```powershell
$env:BANNERLORD_DIR = "D:\Steam\steamapps\common\Mount & Blade II Bannerlord"
dotnet build .\src\ReSpec\ReSpec.csproj -c Release
```

`ReSpec.csproj` 把输出目录设成了 `dist\ReSpec\bin\Win64_Shipping_Client\`；如果 Harmony 不在
`Modules\Bannerlord.Harmony` 下，用 `-p:HarmonyDll="...\0Harmony.dll"` 指定。

## 6. 兼容性与已知限制

- 只针对 **v1.5.7** 验证（本项目就是按这版的程序集编译的）。1.5.x 的其它小版本大概率可用，
  但 `InitializeCharacter` / `OrgUnspent*` 这类反射目标改名时会退化为“提示重新打开界面”。
- 创意工坊更新后如果原版界面大改，可能需要重新适配（见第 4 节）。
- 洗点后**不会**撤销已经点出的专精（Perk）；如果要“连专精一起重来”，请用控制台或其它 MOD。
- 洗点目前免费且无冷却；多人游戏未支持（`ModuleCategory=Singleplayer`）。
- 自带 `0Harmony.dll`（Harmony 2.4.2）。若同时启用创意工坊的 Harmony 模块，会加载两份 Harmony；
  一般无碍，但排查冲突时建议只保留一份。

## 7. 发布到 Steam 创意工坊

1. 先确认游戏目录下有 `bin\Win64_Shipping_Client\TaleWorlds.MountAndBlade.SteamWorkshop.exe`。
2. 把 `dist\ReSpec` 复制到 `...\Mount & Blade II Bannerlord\Modules\ReSpec`（**不要**同时留在创意工坊目录里，
   否则游戏会优先加载本地 Modules 版本）。
3. 第一次发布：编辑 `workshop\WorkshopCreate.xml`，把 `ModuleFolder` 改成上面的绝对路径、`Image` 改成
   `workshop\preview.png` 的绝对路径，然后：

   ```cmd
   cd /d "...\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client"
   TaleWorlds.MountAndBlade.SteamWorkshop.exe "D:\path\to\WorkshopCreate.xml"
   ```

4. 以后更新：用 `workshop\WorkshopUpdate.xml`（填 `ItemId` 和 `ChangeNotes`）重复上一步。
5. 上传需要 Steam 云开启；`Status: k_EItemUpdateStatusInvalid 0/0` 一般代表已经传完，可以关掉控制台。

标签建议：`Utility`、`Singleplayer`、`v1.5.7`。

## 8. 目录结构

```
.
├─ build.ps1                 # 一键编译 + 组装 dist\ReSpec
├─ module/                   # 模块骨架（SubModule.xml、prefab）
│  ├─ SubModule.xml
│  └─ GUI/Prefabs/ReSpecPanel.xml
├─ src/ReSpec/               # C# 源码
│  ├─ SubModule.cs           # 入口，挂 Harmony
│  ├─ Hooks.cs               # Harmony 补丁（屏幕激活 / 帧更新）
│  ├─ RespecEngine.cs        # 纯逻辑：退属性点、退专精点
│  ├─ Localization.cs        # 中英双语文案
│  ├─ Log.cs                 # 文件日志
│  ├─ ReSpec.csproj
│  └─ UI/
│     ├─ ReSpecPanelVM.cs    # 悬浮按钮的数据源
│     └─ RespecPanel.cs      # 图层注入、确认框、界面刷新
├─ workshop/                 # 创意工坊上传模板
└─ docs/                     # 说明图
```

## 9. English

**ReSpec** adds a *ReSpec* button to the bottom-right corner of the Bannerlord character
development screen. It refunds every spent attribute point (attributes go back to 1) and/or every
spent focus point (focus goes back to 0) into the unspent pools, so you can re-allocate them.
Skill levels, perks and traits are left untouched. Works for the main hero and for companions
(pick one in the character dropdown first).

Requires Mount & Blade II: Bannerlord **v1.5.7**. Harmony is bundled, no extra module needed. Build with
`.\build.ps1` or `dotnet build src\ReSpec\ReSpec.csproj`.

## 10. 许可

MIT，见 [LICENSE](LICENSE)。
