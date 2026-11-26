# AutoEquip · 骑砍2 自动换装

> 在**装备/物品界面**点一下，把队伍背包里更好的装备自动换上当前查看的角色，换下来的旧装备自动放回背包。

- 游戏版本：Mount & Blade II: Bannerlord **v1.5.7**
- 依赖：**无**（不用 Harmony）
- 平台：单人战役
- 许可证：MIT

## 规则

| 装备 | 规则 |
| --- | --- |
| 武器 | **只替换同类型**（单手剑换单手剑、弓换弓、箭换箭），评分更高才换；空武器槽不会凭空塞武器 |
| 护甲（头/身/腿/手/披风） | 按对应护甲值比较，更高就换；空槽会补上最好的 |
| 马 | **只在角色已经有马时**才换更好的马；没马的角色不会被配马 |
| 马具 | 角色有马时才会更换/补上更好的马具 |
| 来源 | 队伍物品栏（换下来的旧装备原样放回） |

评分口径：
- 近战武器：`max(挥砍, 刺击) × 2 + 长度 × 0.05 + max(挥速, 刺速) × 0.1`
- 远程武器：`弹药伤害 × 2 + 精度 × 0.1 + 弹速 × 0.02`
- 盾牌：`护甲 × 3 + 挥砍 × 0.5`
- 护甲：对应部位的护甲值
- 马：`速度 + 机动 + 冲撞 × 2 + 生命 × 0.1`

## 使用

1. 启动器勾选 `AutoEquip - 自动换装`。
2. 进游戏按 `I` 打开物品/装备界面，切到要换装的角色。
3. 界面右上角会出现 **「自动换装 Auto-Equip」** 按钮；没看到就按 **F9**。
4. 点一下即完成，聊天栏会提示换了多少件；详细清单在 `文档\Mount and Blade II Bannerlord\Logs\AutoEquip.log`。

战斗/平民/潜行三套装备分别处理：界面当前显示哪套，就换哪套。

## 安全说明

- 不会读取或写入存档数据；
- 每次换装都会写日志（换了什么、从谁换到谁）；
- 所有操作都在 try/catch 里，失败只写日志，不会把异常抛给游戏；
- 如果发现装备丢失/复制，请立刻把 `Logs\AutoEquip.log` 发出来。

## 构建

```powershell
.\build.ps1            # 产物在 dist\AutoEquip
```

需要 .NET SDK（只用其中的 csc）与 .NET Framework 4.7.2 参考程序集，和 ReSpec 相同。

## 目录

```
autoequip/
├─ build.ps1
├─ module/                     # 模块骨架
│  ├─ SubModule.xml
│  └─ GUI/Prefabs/AutoEquipPanel.xml
└─ src/AutoEquip/
   ├─ SubModule.cs             # 入口 + OnApplicationTick
   ├─ Driver.cs                # 判断物品界面、F9
   ├─ InventoryPanel.cs        # 按钮图层、取当前角色、刷新界面
   ├─ EquipmentUpgrader.cs     # 换装规则
   ├─ AutoEquipPanelVM.cs      # 按钮数据源
   ├─ Localization.cs
   └─ Log.cs
```
