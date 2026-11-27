# 创意工坊上传 XML 注意事项

- **第一行必须是 `<Tasks>`**，不要写 `<?xml version="1.0" ...?>` 声明。
  实测带 XML 声明时，`TaleWorlds.MountAndBlade.SteamWorkshop.exe` 会打印
  `Starting...` / `Finished...` 后**静默退出**，既不报错也不上传。
- 路径里的 `&` 必须写成 `&amp;`（例如 `Mount &amp; Blade II Bannerlord`），
  否则 XML 解析会报错。
- 从游戏 `bin\Win64_Shipping_Client` 目录运行：

  ```cmd
  TaleWorlds.MountAndBlade.SteamWorkshop.exe "D:\path\to\ReSpec.Create.xml"
  ```

- `ReSpec.Create.xml` 用于首次发布（`<CreateItem/>` + `<UpdateItem>`）；
  `ReSpec.Update.xml` 用于更新，已填 ItemId `3846812053`。
- 只改简介/标签/可见性、不想重新传内容时，用
  [`tools/WorkshopItemUpdater`](../tools/WorkshopItemUpdater/README.md)。
