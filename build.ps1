param(
    [string]$GameDir = '',
    [switch]$Install
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not $GameDir) {
    # 仅在 D:\Application\<分类>\ 下寻找纯 ASCII 名称的 Casualties Unknown V* 目录（排除“副本”）
    $hit = @(Get-ChildItem 'D:\Application' -Directory -ErrorAction SilentlyContinue | ForEach-Object {
        Get-ChildItem $_.FullName -Directory -Filter 'Casualties Unknown V*' -ErrorAction SilentlyContinue
    }) | Where-Object { $_.Name -match '^[\x20-\x7E]+$' -and (Test-Path (Join-Path $_.FullName 'CasualtiesUnknown_Data\Managed')) } |
        Sort-Object Name -Descending | Select-Object -First 1
    if (-not $hit) { throw 'game folder not found; pass -GameDir explicitly' }
    $GameDir = $hit.FullName
}
Write-Host ("GameDir = " + $GameDir)
$core = Join-Path $GameDir 'BepInEx\core'
$managed = Join-Path $GameDir 'CasualtiesUnknown_Data\Managed'
$dist = Join-Path $root 'dist'
$obj = Join-Path $root 'obj'

New-Item -ItemType Directory -Force -Path $dist, $obj | Out-Null

$refs = @(
    (Join-Path $core 'BepInEx.dll'),
    (Join-Path $core '0Harmony.dll'),
    (Join-Path $managed 'Assembly-CSharp.dll'),
    (Join-Path $managed 'UnityEngine.dll'),
    (Join-Path $managed 'UnityEngine.CoreModule.dll'),
    (Join-Path $managed 'UnityEngine.UI.dll'),
    (Join-Path $managed 'UnityEngine.UIModule.dll'),
    (Join-Path $managed 'UnityEngine.TextRenderingModule.dll'),
    (Join-Path $managed 'UnityEngine.IMGUIModule.dll'),
    (Join-Path $managed 'UnityEngine.InputLegacyModule.dll'),
    (Join-Path $managed 'UnityEngine.ImageConversionModule.dll'),
    (Join-Path $managed 'UnityEngine.AudioModule.dll'),
    (Join-Path $managed 'Newtonsoft.Json.dll'),
    (Join-Path $managed 'System.IO.Compression.dll'),
    (Join-Path $managed 'System.IO.Compression.FileSystem.dll'),
    (Join-Path $managed 'netstandard.dll')
)
foreach ($r in $refs) { if (-not (Test-Path $r)) { throw "missing reference: $r" } }

$sources = @(Get-ChildItem -Path (Join-Path $root 'src') -Recurse -Filter *.cs | ForEach-Object { $_.FullName })
$outDll = Join-Path $dist 'CSTCU.dll'
$legacyDist = Join-Path $dist 'UnknownCasualtiesCS2UI.dll'
if (Test-Path -LiteralPath $legacyDist) { Remove-Item -LiteralPath $legacyDist -Force }
$argList = @('/nologo', '/target:library', '/langversion:5', '/optimize+', '/debug-', '/codepage:65001', '/nowarn:0219,0414,0168,0169,0649', "/out:$outDll")
foreach ($r in $refs) { $argList += "/reference:$r" }
$art = Join-Path $obj 'Lobby2D'
if (-not (Test-Path (Join-Path $art 'cavefar.png'))) {
    & python (Join-Path $root 'tools\lobby-art.py') $GameDir
    if ($LASTEXITCODE -ne 0) { throw 'Install Python UnityPy, Pillow and numpy for first asset preparation' }
}
$artKeys = @('cavefar','seat0','seat1','seat2','seatm0','seatm1','seatm2','seatd0','seatd1','seatd2','seatface','charthumb1','charthumb2','charthumb3','charhead1','charhead2','charhead3','campcard','lines','shadow','sliders','normal','relaxed','paradise','desolate','unchipped','endless','glow','overlayback','holidaylights','holidaytree','loadbg','frostcave','frostcaveholiday','frostload','gameblock','gameblockon','gamecheck')
foreach ($i in 2..11) { $artKeys += @("bgwg$i", "frostwg$i") }
foreach ($key in $artKeys) {
    $png = Join-Path $art ($key + '.png')
    if (-not (Test-Path $png)) { throw "Missing lobby image: $key" }
    $argList += "/resource:$png,Lobby.$key"
}
$argList += $sources

Write-Host ("Compiling {0} files -> {1}" -f $sources.Count, $outDll) -ForegroundColor Cyan
& $csc $argList
if ($LASTEXITCODE -ne 0) { throw ("compile failed ({0})" -f $LASTEXITCODE) }

Get-Item $outDll | Select-Object FullName, Length, LastWriteTime | Format-List

if ($Install) {
    $target = Join-Path $GameDir 'BepInEx\plugins\CSTCU'
    New-Item -ItemType Directory -Force -Path $target | Out-Null
    Copy-Item $outDll (Join-Path $target 'CSTCU.dll') -Force
    # 清理旧项目名留下的插件目录/DLL，避免同一个 GUID 被加载两次。
    $legacyTarget = Join-Path $GameDir 'BepInEx\plugins\UnknownCasualtiesCS2UI'
    if (Test-Path -LiteralPath $legacyTarget) { Remove-Item -LiteralPath $legacyTarget -Recurse -Force }
    $legacyRootDll = Join-Path $GameDir 'BepInEx\plugins\UnknownCasualtiesCS2UI.dll'
    if (Test-Path -LiteralPath $legacyRootDll) { Remove-Item -LiteralPath $legacyRootDll -Force }
    Write-Host ("Installed to " + $target) -ForegroundColor Green
}
Write-Host 'Build OK.' -ForegroundColor Green