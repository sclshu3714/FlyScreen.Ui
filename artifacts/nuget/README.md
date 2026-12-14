# 本地 NuGet 源

打包产物：

| 包 | 说明 |
|----|------|
| `FlyScreen.Ui.Icons` | 图标库，**独立发包**（无 UI 框架依赖） |
| `FlyScreen.Ui.Wpf` / `Maui` / `Avalonia` | 各端控件库（内含 `FlyScreen.Ui` + Icons 程序集） |

`FlyScreen.Ui` 核心不单独发包，随端包输出。

```powershell
.\pack-local.ps1
dotnet build .\samples\FlyScreen.Ui.Samples.sln
```
