# ReSpecHarness

ReSpec 的回归测试工程：加载**本机 Bannerlord v1.5.7 的真实程序集**和**正式构建的 `ReSpec.dll`**，
用反射在内存里构造 Hero / HeroDeveloper / 属性与专精容器，然后跑真实代码路径（不是 mock）。

## 为什么要这个

v1.4.1 及以前只做了“能编译”的验证，结果漏掉了 `Hero.ClearPerks()` 的隐藏副作用：
它内部会调用 `PerkHelper.ClearPerksForSkill` → `ClearPermanentBonusesIfExists`，把赠点专长
（VigorousSmith 等）赠送的属性/专精点一起扣掉，导致“洗点 + 重选专长”二次扣除。

这个工程就是用来在发版前跑一遍这些组合场景的。

## 构建

```powershell
$sdk   = "D:\deepseek\.tools\dotnet\sdk\8.0.428"          # 任意 .NET SDK
$net8  = "D:\deepseek\.tools\dotnet\packs\Microsoft.NETCore.App.Ref\8.0.34\ref\net8.0"
$game  = "D:\Steam\steamapps\common\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client"
$out   = "D:\deepseek\tools\ReSpecHarness\bin"

$refs = (Get-ChildItem $net8 -Filter *.dll | ForEach-Object { "-r:`"$($_.FullName)`"" })
$refs += (Get-ChildItem $game -Filter "TaleWorlds.*.dll" | Where-Object { $_.Name -ne 'TaleWorlds.Native.dll' } | ForEach-Object { "-r:`"$($_.FullName)`"" })

& "$sdk\..\..\dotnet.exe" "$sdk\Roslyn\bincore\csc.dll" -nologo -target:exe -langversion:latest -nostdlib `
    -out:"$out\ReSpecHarness.dll" $refs "D:\deepseek\tools\ReSpecHarness\Program.cs"
'{ "runtimeOptions": { "tfm": "net8.0", "framework": { "name": "Microsoft.NETCore.App", "version": "8.0.0" } } }' |
    Set-Content "$out\ReSpecHarness.runtimeconfig.json" -Encoding utf8
```

## 运行

```powershell
dotnet tools\ReSpecHarness\bin\ReSpecHarness.dll "<游戏目录>" "dist\ReSpec\bin\Win64_Shipping_Client\ReSpec.dll"
```

输出示例：

```
PASS  ComputeRefund
PASS  CanBeRepicked
PASS  Apply refunds bought attribute/focus points   | attributes 3/2 -> 1/1, focus 2/3 -> 0/0, pools 3/5
PASS  Apply is idempotent                            | second click refunds nothing
PASS  Apply keeps perk-granted points out of the refund
RESULT: ALL PASSED
```

## 加用例

在 `Program.cs` 的 `Main` 里加 `Scenario("名字", 方法)`；方法里用 `BuildHero(...)` 造角色，
`AddPerk(hero, "VigorousSmith")` 挂赠点专长，`Expect(期望, 实际, "说明")` 断言。

## 已知限制

- 只覆盖纯逻辑与数值路径；UI（按钮、图层、提示框）仍需进游戏验证。
- `Hero.ClearPerks()` 的完整路径需要 `PartyBase.MainParty` 与 `PerkObject.All` 已初始化，当前用例用
  `Campaign.AllPerks` 注入假专长来验证“赠点不被退款”，没有完整仿真清专长流程。
