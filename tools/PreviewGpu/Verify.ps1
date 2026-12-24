$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$manifest = Get-Content (Join-Path $root 'assets/preview.bundle.json') -Raw | ConvertFrom-Json
foreach ($file in 'tools/PreviewGpu/BuildPreview.py','tools/PreviewGpu/PreviewResolve.compute','assets/bridgebake','assets/preview.bundle','tools/PreviewGpu/Smaa/SMAA.hlsl','tools/PreviewGpu/Smaa/Area.bin','tools/PreviewGpu/Smaa/Search.bin','tools/PreviewGpu/Smaa/LICENSE.txt') {
    if ((Get-FileHash -LiteralPath (Join-Path $root $file)).Hash -ne $manifest.$file) {
        throw "Changed preview program input $file. Run tools/PreviewGpu/BuildPreview.py."
    }
}
Write-Host 'Verified preview GPU bundle and inputs.'
