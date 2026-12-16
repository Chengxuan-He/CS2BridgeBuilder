param([string]$OutputDirectory)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$source = Join-Path $repo 'src/BridgeBuilder'
$out = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { Join-Path $repo 'work/preview-cleanup-check' }
New-Item -ItemType Directory -Path $out -Force | Out-Null

# Compile the production methods against independently failing native handles.
# Absent boundaries must fail the check instead of running a stale implementation.
function Read-PreviewMethod([string]$file, [string]$pattern) {
    $body = [IO.File]::ReadAllText((Join-Path $source $file))
    $match = [regex]::Match($body, "(?ms)$pattern")
    if (!$match.Success) { throw "Missing preview method in $file" }
    return $match.Value
}
$fixture = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Harness.cs.in'))
$system = 'Systems/BridgeGenerationSystem.Preview.cs'
$operation = Read-PreviewMethod $system '^    private bool _clearingPreview;.*?(?=^    private void BuildPreview\()'
$priority = Read-PreviewMethod $system '^    private bool YieldPreviewToCreation\(\).*?^    \}'
$dispatch = Read-PreviewMethod 'Systems/BridgeGenerationSystem.cs' '^        if \(YieldPreviewToCreation\(\) \|\| UpdatePreviewWork\(\)\) return;'
$failure = Read-PreviewMethod $system '^    private void FailPreview\(.*?^    \}'
$fixture = $fixture.Replace('/*operation*/', $operation).Replace('/*failure*/', $failure)
foreach ($part in 'Renderer','DrawList','RenderResources','Camera','Stage','Session','NetMesh','LaneMesh','Geometry') {
    $file = if ($part -eq 'Geometry') { 'Bridges/PreviewGeometry.cs' } else { "Runtime/Preview/BridgePreview$part.cs" }
    $method = Read-PreviewMethod $file '^    public void Dispose\(\).*?^    \}'
    $fixture = $fixture.Replace("/*$part*/", $method)
}
Set-Content -LiteralPath (Join-Path $out 'Program.cs') -Value $fixture -Encoding UTF8
Copy-Item -Path (Join-Path $source 'Runtime/Preview/BridgePreviewCleanup*.cs') -Destination $out
$creation = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'CreationPriority.cs.in'))
$creation = $creation.Replace('/*priority*/', $priority).Replace('/*operation*/', $operation).Replace('/*dispatch*/', $dispatch)
Set-Content -LiteralPath (Join-Path $out 'CreationPriority.cs') -Value $creation -Encoding UTF8
foreach($file in 'Bridges/GenerationWork.cs','Bridges/GenerationParameters.cs','Bridges/GenerationGpuLease.cs',
    'Runtime/Infrastructure/BridgeRuntimeRequests.cs','Runtime/Preview/BridgePreviewState.cs') {
    Copy-Item -LiteralPath (Join-Path $source $file) -Destination $out
}
Set-Content -LiteralPath (Join-Path $out 'NuGet.Config') -Value '<configuration><packageSources><clear/></packageSources></configuration>'
Set-Content -LiteralPath (Join-Path $out 'Cleanup.csproj') -Value '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>'
dotnet run --project (Join-Path $out 'Cleanup.csproj') -c Release
if ($LASTEXITCODE -ne 0) { throw 'Preview cleanup tests failed' }
