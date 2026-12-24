[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Destination,
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release'
)

# Local staging only: this script never calls ModPublisher or installs into the game.
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$destinationRoot = [IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath $destinationRoot) { throw "Destination already exists: $destinationRoot" }
& (Join-Path $PSScriptRoot 'Build.ps1') -Configuration $Configuration
$output = Join-Path $projectRoot "src/BridgeBuilder/bin/$Configuration"
[xml]$project = Get-Content -LiteralPath (Join-Path $projectRoot 'src/BridgeBuilder/BridgeBuilder.csproj') -Raw
$version = [string]$project.Project.PropertyGroup.Version
$assemblyVersion = [Reflection.AssemblyName]::GetAssemblyName((Join-Path $output 'BridgeBuilder.dll')).Version.ToString()
$ui = Get-Content -LiteralPath (Join-Path $output 'BridgeBuilder.mjs') -Raw
$uiVersion = [regex]::Match($ui, '(?m)^\s*\*\s*Version\s*:\s*(\S+)').Groups[1].Value
$docs = Join-Path $projectRoot 'docs/publishing'
[xml]$draft = Get-Content -LiteralPath (Join-Path $docs 'PublishConfiguration.draft.xml') -Raw
$expectedAssemblyVersion = [string]$project.Project.PropertyGroup.AssemblyVersion
if (-not $expectedAssemblyVersion) { $expectedAssemblyVersion = "$version.0" }
if ($assemblyVersion -ne $expectedAssemblyVersion -or $uiVersion -ne $version -or $draft.Publish.ModVersion.Value -ne $version) {
    throw "Release versions differ: project=$version, assembly=$assemblyVersion, UI=$uiVersion, draft=$($draft.Publish.ModVersion.Value)"
}
$files = @('BridgeBuilder.dll', 'BridgeBuilder.pdb', '0Harmony.dll', 'Harmony-LICENSE.txt', 'BridgeBuilder.mjs', 'BridgeBuilder.css', 'Thumbnail.png')
# Use the project's declared packaged SVGs, not a stale manually maintained icon subset.
$files += @($project.Project.ItemGroup.None | Where-Object { $_.CopyToOutputDirectory -and $_.Include -like '*.svg' } | ForEach-Object { Split-Path -Leaf $_.Include })
$files = @($files | Select-Object -Unique)
foreach ($file in $files) {
    if (-not (Test-Path -LiteralPath (Join-Path $output $file) -PathType Leaf)) { throw "Missing build output: $file" }
}
$loggingCheck = $null
if ($Configuration -eq 'Release') {
    $loggingCheck = & (Join-Path $PSScriptRoot 'CheckReleaseLogging.ps1') -AssemblyPath (Join-Path $output 'BridgeBuilder.dll')
    if (@($loggingCheck).Count -ne 1 -or $loggingCheck.AutomatedChecks -ne 'PASS' -or !$loggingCheck.SHA256) {
        throw 'Missing or invalid production logging check result.'
    }
}
$content = Join-Path $destinationRoot 'content'
[IO.Directory]::CreateDirectory($content) | Out-Null
foreach ($file in $files) { Copy-Item -LiteralPath (Join-Path $output $file) -Destination $content }
if ($loggingCheck -and (Get-FileHash -LiteralPath (Join-Path $content 'BridgeBuilder.dll')).Hash -ne $loggingCheck.SHA256) {
    throw 'Staged DLL changed after the logging check. Rebuild and repeat the review.'
}
& (Join-Path $PSScriptRoot 'Copy-PreparedMaterials.ps1') -Source (Join-Path $output '~Materials') -DestinationRoot $content
Copy-Item -LiteralPath (Join-Path $projectRoot 'LICENSE') -Destination (Join-Path $content 'LICENSE.txt')
& (Join-Path $PSScriptRoot 'CheckReleasePaths.ps1') -Files @(
    Get-ChildItem -LiteralPath $content -Recurse -File | Select-Object -ExpandProperty FullName)
foreach ($file in @('mod-description.md', 'PublishConfiguration.draft.xml', 'Thumbnail.png')) {
    Copy-Item -LiteralPath (Join-Path $docs $file) -Destination $destinationRoot
}
Copy-Item -LiteralPath (Join-Path $projectRoot 'assets/licenses/Rajdhani-OFL.txt') -Destination $destinationRoot
$sourceRoots = @((Join-Path $projectRoot 'src/BridgeBuilder'),
    (Join-Path $projectRoot 'vendor/CS2ModShared/src'))
$sourceHashes = @($sourceRoots | ForEach-Object { Get-ChildItem -LiteralPath $_ -Recurse -File } |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } |
    Sort-Object FullName | ForEach-Object {
        @{ Path = [IO.Path]::GetRelativePath($projectRoot, $_.FullName); SHA256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
    })
$manifest = [ordered]@{
    Status = 'NOT_READY_TO_PUBLISH'
    Version = $version
    AssemblyVersion = $assemblyVersion
    SourceCommit = (& git -C $projectRoot rev-parse HEAD).Trim()
    SourceBranch = (& git -C $projectRoot branch --show-current).Trim()
    WorkingTreeStatus = @(& git -C $projectRoot status --porcelain)
    ProductionLoggingCheck = $loggingCheck
    SourceFiles = $sourceHashes
    ContentFiles = @(Get-ChildItem -LiteralPath $content -Recurse -File | Sort-Object FullName | ForEach-Object {
        @{ Name = [IO.Path]::GetRelativePath($content, $_.FullName); SHA256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
    })
    OfficialPostProcessing = 'PENDING; must run on an isolated copy and retain its output/log before upload'
    InGameValidation = 'NOT_PERFORMED_ON_THIS_CANDIDATE'
    UploadPerformed = $false
}
[IO.File]::WriteAllText((Join-Path $destinationRoot 'Readiness.json'),
    ($manifest | ConvertTo-Json -Depth 6), [Text.UTF8Encoding]::new($false))
Write-Host "Staged candidate (not publish-ready): $destinationRoot"
