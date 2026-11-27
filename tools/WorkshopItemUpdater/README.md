# WorkshopItemUpdater

维护者工具：更新 ReSpec 在 Steam 创意工坊的简介、标签、可见性、内容和封面。

## 用途

游戏自带上传器可用，但要求 XML **第一行是 `<Tasks>`**：带 `<?xml ...?>` 声明时，
上传器会打印 `Starting...` / `Finished...` 后**静默退出**（实测）。另外它每次 Update
都会重新扫描/上传整个 content 文件夹。

如果只想改简介、标签、可见性，用这个工具直接调 Steamworks.NET 的 `ISteamUGC`，
不需要重传内容；也适合在 XML 上传器不可用时做兜底。

## 构建

需要：Windows + .NET Framework 4.8（系统自带）+ 已安装的 Bannerlord（提供
`Steamworks.NET.dll` / `steam_api64.dll`）。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\WorkshopItemUpdater\build.ps1
# 或指定游戏目录
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\WorkshopItemUpdater\build.ps1 -BannerlordDir "D:\Steam\steamapps\common\Mount & Blade II Bannerlord"
```

产物在 `tools\WorkshopItemUpdater\bin\`，包含 `UpdateItem.exe`、`Steamworks.NET.dll`、
`steam_api64.dll` 和 `steam_appid.txt`（261550）。

## 运行

先启动 Steam 并登录，然后：

```powershell
Push-Location "...\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client"
& "<仓库目录>\tools\WorkshopItemUpdater\bin\UpdateItem.exe" `
  3846812053 `
  - `
  - `
  "<仓库目录>\docs\workshop-description.bbcode.txt" `
  Public `
  "v1.4.5" `
  "ReSpec - 骑马与砍杀2 角色洗点 重置 属性点 专精点 专长 改名 同伴 | Bannerlord Respec Stats Perks Rename"
Pop-Location
```

参数：

```
UpdateItem.exe <itemId> <contentFolder|-> <previewImage|-> <descriptionFile|-> <Public|Private|FriendsOnly|-> [changeNote] [title]
```

- `-` 表示跳过该字段（例如只改简介：内容/封面写 `-`）。
- `contentFolder` 指向模块文件夹（里面有 `SubModule.xml`）。
- 简介文件用 UTF-8，内容是 Steam BBCode。
- 标签固定写入 `Utility`、`UI`、`Singleplayer`、`v1.5.7`。Steam Web API 的 `tags` 字段只
  返回数量、不返回名字，属正常现象。

成功时输出 `ERESULT=k_EResultOK` 和 `NEED_AGREEMENT=False`；后者为 `True` 时，需要到
创意工坊页面同意《创意工坊法律协议》后再发布。

## 注意

- 会上传 `contentFolder` 下的**所有文件**，不要把日志、备份、`.pdb` 放进去。
- 工具只依赖游戏自带的 Steamworks.NET，不修改游戏文件。
