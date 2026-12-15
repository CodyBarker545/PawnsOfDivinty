# Asset-migration regression run: smoke test plus windowed captures copied into a named folder.
# Usage (repository root, Godot editor closed):
#   powershell -File Pipeline/capture_regression.ps1 -Label before
#   powershell -File Pipeline/capture_regression.ps1 -Label after-B4
# Output: artifacts/asset-migration/captures/<Label>/ (PNGs and logs). Compare two labels with
#   python Pipeline/compare_captures.py artifacts/asset-migration/captures/before artifacts/asset-migration/captures/after-B4
param(
    [Parameter(Mandatory = $true)][string]$Label,
    [string]$Godot = $env:GODOT_BIN
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Godot) {
    $meta = Get-Content (Join-Path $root '.godot/editor/project_metadata.cfg') -Raw
    if ($meta -match 'executable_path="([^"]+)"') { $Godot = $Matches[1] -replace '\.exe$', '_console.exe' }
}
if (-not (Test-Path $Godot)) { throw "Godot not found; set GODOT_BIN" }
$out = Join-Path $root "artifacts/asset-migration/captures/$Label"
New-Item -ItemType Directory -Force $out | Out-Null
$runs = @(
    @{ name = 'smoke';     args = @('--headless', '--path', $root, '--', '--beta-smoke-test'); files = @() },
    @{ name = 'five';      args = @('--path', $root, '--', '--capture-five');                 files = @('moba_5v5_overhead.png', 'moba_5v5_blue_castle.png', 'moba_5v5_red_castle.png') },
    @{ name = 'hud';       args = @('--path', $root, '--', '--capture-hud');                  files = @('moba_hud_*.png') },
    @{ name = 'gallery';   args = @('--path', $root, 'res://Scenes/Tests/CharacterGallery.tscn', '--', '--verify-gallery-abilities'); files = @('ability_gallery.png') },
    @{ name = 'animation'; args = @('--path', $root, 'res://Scenes/Tests/CharacterAnimationVerification.tscn'); files = @('animation_*.png') }
)
$summary = @()
foreach ($r in $runs) {
    foreach ($pattern in $r.files) { Get-ChildItem (Join-Path $root "artifacts/$pattern") -ErrorAction SilentlyContinue | Remove-Item -Force }
    $log = Join-Path $out "$($r.name).log"
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process $Godot -ArgumentList $r.args -WorkingDirectory $root -NoNewWindow -PassThru -RedirectStandardOutput $log -RedirectStandardError "$log.err"
    $null = $p.Handle  # cache the handle so ExitCode is available
    if (-not $p.WaitForExit(240000)) { $p.Kill(); $code = 'TIMEOUT' } else { $code = $p.ExitCode }
    $errors = @(Select-String -Path "$log.err", $log -Pattern '^(ERROR|SCRIPT ERROR):' -ErrorAction SilentlyContinue).Count
    $copied = 0
    foreach ($pattern in $r.files) {
        Get-ChildItem (Join-Path $root "artifacts/$pattern") -ErrorAction SilentlyContinue | ForEach-Object { Copy-Item $_.FullName $out -Force; $copied++ }
    }
    $summary += [pscustomobject]@{ run = $r.name; exit = $code; seconds = [int]$sw.Elapsed.TotalSeconds; errors = $errors; images = $copied }
}
$summary | Format-Table -AutoSize | Out-String | Tee-Object (Join-Path $out 'summary.txt')
