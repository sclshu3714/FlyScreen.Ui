# 本地 NuGet 源

只打包三端：`FlyScreen.Ui.Wpf` / `Maui` / `Avalonia`。  
它们已 `ProjectReference` 核心与 Icons；`FlyScreen.Ui`、`FlyScreen.Ui.Icons` 不单独发包，程序集随端包输出。

```powershell
.\pack-local.ps1
dotnet build .\samples\FlyScreen.Ui.Samples.sln
```
