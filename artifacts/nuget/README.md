# 本地 NuGet 源

控件库 `dotnet pack` 输出目录。演示项目通过仓库根目录 `nuget.config` 的 `flyscreen-local` 源引用此处的包。

```powershell
# 在仓库根目录执行
.\pack-local.ps1

# 控件库
dotnet build .\FlyScreen.Ui.sln

# 演示（仅 PackageReference，无 ProjectReference）
dotnet build .\samples\FlyScreen.Ui.Samples.sln
```

改完 `src` 后需重新打包，再还原/编译 `samples`。请用 **Visual Studio 重新打开** `samples\FlyScreen.Ui.Samples.sln`（不要与库项目混在同一解决方案里），依赖项下应只见「包」不见「项目」。
