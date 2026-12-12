#!/usr/bin/env pwsh
<#
.SYNOPSIS
  将控件库打包到 artifacts/nuget，供 samples 从本地源还原。
#>
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$out = Join-Path $root "artifacts\nuget"
New-Item -ItemType Directory -Force -Path $out | Out-Null

# 清掉旧包，避免同版本残留
Get-ChildItem -Path $out -Filter "FlyScreen.*.nupkg" -ErrorAction SilentlyContinue | Remove-Item -Force
Get-ChildItem -Path $out -Filter "FlyScreen.*.snupkg" -ErrorAction SilentlyContinue | Remove-Item -Force

$projects = @(
    "src\FlyScreen.Ui\FlyScreen.Ui.csproj",
    "src\FlyScreen.Ui.Icons\FlyScreen.Ui.Icons.csproj",
    "src\FlyScreen.Ui.Wpf\FlyScreen.Ui.Wpf.csproj",
    "src\FlyScreen.Ui.Maui\FlyScreen.Ui.Maui.csproj",
    "src\FlyScreen.Ui.Avalonia\FlyScreen.Ui.Avalonia.csproj"
)

foreach ($rel in $projects) {
    $proj = Join-Path $root $rel
    Write-Host "Pack $rel" -ForegroundColor Cyan
    dotnet pack $proj -c Release -o $out --nologo
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

# 同版本重打包时清全局缓存，否则 restore 可能仍用旧包
$cache = Join-Path $env:USERPROFILE ".nuget\packages"
foreach ($id in @(
    "flyscreen.ui",
    "flyscreen.ui.icons",
    "flyscreen.ui.wpf",
    "flyscreen.ui.maui",
    "flyscreen.ui.avalonia"
)) {
    $dir = Join-Path $cache $id
    if (Test-Path $dir) {
        Remove-Item $dir -Recurse -Force
        Write-Host "Cleared cache $id" -ForegroundColor DarkGray
    }
}

Write-Host ""
Write-Host "Local packages:" -ForegroundColor Green
Get-ChildItem $out -Filter "FlyScreen.*.nupkg" | ForEach-Object { "  $($_.Name)" }
Write-Host "Samples restore from nuget.config → flyscreen-local (artifacts/nuget)"
