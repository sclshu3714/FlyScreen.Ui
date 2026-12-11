#!/usr/bin/env pwsh
<#
.SYNOPSIS
  将各端控件库打包到 artifacts/nuget（Ui / Icons 不单独发包，打进各端包）。
#>
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$out = Join-Path $root "artifacts\nuget"
New-Item -ItemType Directory -Force -Path $out | Out-Null

Get-ChildItem -Path $out -Filter "FlyScreen.*.nupkg" -ErrorAction SilentlyContinue | Remove-Item -Force
Get-ChildItem -Path $out -Filter "FlyScreen.*.snupkg" -ErrorAction SilentlyContinue | Remove-Item -Force

# 仅打包三端；FlyScreen.Ui / Icons 以程序集形式并入（端工程 PrivateAssets=all，nuspec 不写假依赖）
$projects = @(
    "src\FlyScreen.Ui.Wpf\FlyScreen.Ui.Wpf.csproj",
    "src\FlyScreen.Ui.Maui\FlyScreen.Ui.Maui.csproj",
    "src\FlyScreen.Ui.Avalonia\FlyScreen.Ui.Avalonia.csproj"
)

foreach ($rel in $projects) {
    $proj = Join-Path $root $rel
    Write-Host "Pack $rel" -ForegroundColor Cyan
    # 清掉旧的中间 nuspec，避免 Debug 残留依赖污染排查
    Get-ChildItem (Join-Path $root (Split-Path $rel)) -Recurse -Filter "FlyScreen.*.nuspec" -ErrorAction SilentlyContinue |
        Remove-Item -Force -ErrorAction SilentlyContinue
    dotnet pack $proj -c Release -o $out --nologo
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$ids = @(
    "flyscreen.ui",
    "flyscreen.ui.icons",
    "flyscreen.ui.wpf",
    "flyscreen.ui.maui",
    "flyscreen.ui.avalonia"
)
# 清除实际 global-packages（可能是沙箱缓存）与默认用户缓存
$cacheRoots = @(
    (Join-Path $env:USERPROFILE ".nuget\packages")
)
try {
    $listed = & dotnet nuget locals global-packages -l 2>$null
    if ($listed -match "global-packages:\s*(.+)$") {
        $cacheRoots += $Matches[1].Trim()
    }
} catch { }
$cacheRoots = $cacheRoots | Select-Object -Unique
foreach ($cache in $cacheRoots) {
    foreach ($id in $ids) {
        $dir = Join-Path $cache $id
        if (Test-Path $dir) {
            Remove-Item $dir -Recurse -Force
            Write-Host "Cleared cache $id ($cache)" -ForegroundColor DarkGray
        }
    }
}

Write-Host ""
Write-Host "Local packages (platform only; Ui/Icons embedded):" -ForegroundColor Green
Get-ChildItem $out -Filter "FlyScreen.*.nupkg" | ForEach-Object { "  $($_.Name)" }
Write-Host "Samples restore from nuget.config → flyscreen-local (artifacts/nuget)"
