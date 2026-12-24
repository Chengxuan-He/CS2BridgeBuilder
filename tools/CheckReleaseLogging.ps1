[CmdletBinding()]
param([Parameter(Mandatory)][string]$AssemblyPath)

# Local checks only. Never load the candidate into the game or invoke a publisher.
$ErrorActionPreference = 'Stop'
$assembly = (Resolve-Path -LiteralPath $AssemblyPath).ProviderPath
if ([Reflection.AssemblyName]::GetAssemblyName($assembly).Name -ne 'BridgeBuilder') {
    throw "Expected the BridgeBuilder assembly: $assembly"
}
$hash = (Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash

# CLI user strings are UTF-16LE and need not begin on an even file offset.
# Use a byte-preserving projection for an ordinal substring search.
$bytes = [Text.Encoding]::GetEncoding(28591)
$image = $bytes.GetString([IO.File]::ReadAllBytes($assembly))
foreach ($marker in @(
    'Bridge dependency persistence UUID=', 'Preview generation scheduling:',
    'Selected-road stages:', 'Selected-road preparation stages:', 'Appearance page:',
    'Road appearance: style=', 'Moving road GPU construction:', 'Moving road CPU native streams:',
    'Road GPU: input=', 'Prepared material IO:', 'Rail seam post-lane audit:',
    'Placed composite binding:', 'PreviewMaterialCapture.request', 'CatalogCapture.request',
    'PlacementDiagnostics', 'RenderDiagnostics', 'capture.once', 'source-colors.json',
    'cacheTraversals=', 'cacheHeaders=',
    'Game restart scheduled after normal process exit.',
    'Moving-road texture page constrained:', 'Keeping existing mechanism lighting for '
)) {
    $pattern = $bytes.GetString([Text.Encoding]::Unicode.GetBytes($marker))
    if ($image.Contains($pattern)) {
        throw "Release logging check failed. Diagnostic marker '$marker' in $assembly. Remove routine output, disable BRIDGE_PROFILING and rebuild."
    }
}
$image = $null

& node (Join-Path $PSScriptRoot 'CheckGenerationDiagnostics.mjs') | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Generation logging policy checks failed.' }
& dotnet run --project (Join-Path $PSScriptRoot 'QueuedLogCheck/QueuedLogCheck.csproj') -c Release | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Queued logging checks failed.' }
if ((Get-FileHash -LiteralPath $assembly -Algorithm SHA256).Hash -ne $hash) {
    throw 'Candidate changed during logging checks. Repeat the checks on the final DLL.'
}

[pscustomobject]@{
    AutomatedChecks = 'PASS'
    SHA256 = $hash
    CheckedUtc = [DateTime]::UtcNow.ToString('o')
    ManualReview = 'REQUIRED_IN_RELEASE_RECORD'
}
