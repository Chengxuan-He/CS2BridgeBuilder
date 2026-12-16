# Run one offline verification pass. Keep each run's diagnostics for comparison after repairs.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$GameDir,
    [Parameter(Mandatory)][string]$UiPackage,
    [string]$OutputDirectory = (Join-Path (Split-Path -Parent $PSScriptRoot) 'work/creation-checks')
)
$ErrorActionPreference = 'Stop'
$gameData = Join-Path (Resolve-Path -LiteralPath $GameDir).Path 'Cities2_Data'
$ui = (Resolve-Path -LiteralPath $UiPackage).Path
$pass = Join-Path ([IO.Path]::GetFullPath($OutputDirectory)) ([guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $pass -Force | Out-Null
Write-Output "Verification pass $pass"
$results = [Collections.Generic.List[object]]::new()
function Invoke-BridgeCheck([string]$Name, [string]$Command, [string[]]$Parameters) {
    $log = Join-Path $pass "$Name.log"
    & $Command @Parameters *> $log
    $code = $LASTEXITCODE
    $results.Add([pscustomobject]@{ Check = $Name; ExitCode = $code })
    if ($code -ne 0) {
        Write-Output "FAIL $Name ($code)"
        Get-Content -LiteralPath $log -Tail 8
    } else { Write-Output "PASS $Name" }
}

$previous = @{}
foreach ($key in 'GameManagedDir','RestoreSources','NuGetAudit','DOTNET_CLI_TELEMETRY_OPTOUT') {
    $previous[$key] = [Environment]::GetEnvironmentVariable($key)
}
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $env:GameManagedDir = Join-Path $gameData 'Managed'
    $env:RestoreSources = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $HOME '.nuget/packages' }
    $env:NuGetAudit = 'false'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    Invoke-BridgeCheck 'SharedSources' 'pwsh' @('-NoProfile','-File','tools/CheckSharedSources.ps1')
    Invoke-BridgeCheck 'UnityKeys' 'node' @('tools/OptionalRoadBuilderCheck/UnityObjectKeys.mjs',(Join-Path $gameData 'resources.assets'))
    Invoke-BridgeCheck 'CheckUiRefresh' 'node' @('tools/CheckUiRefresh.mjs',$ui)
    foreach ($name in 'CheckAppearancePlacement','CheckGenerationDiagnostics','CheckBridgeGeneratorStructure',
            'CheckStartupInspection','CheckCatalogLoading','CheckRuntimeLocalization') {
        Invoke-BridgeCheck $name 'node' @("tools/$name.mjs")
    }
    foreach ($test in 'PrototypeSourceCheck/RequestAdmission','PrototypeSourceCheck/CreationWarnings',
            'PreviewCleanupCheck/Run','CheckMovableRoadSampling') {
        $name = if ($test -eq 'PreviewCleanupCheck/Run') { 'PreviewCleanup' } else { Split-Path $test -Leaf }
        Invoke-BridgeCheck $name 'pwsh' @('-NoProfile','-File',"tools/$test.ps1",'-OutputDirectory',(Join-Path $pass $name))
    }
    foreach ($name in 'AssetMetadataCheck','NativeLocaleCheck','AssetColorsCheck','PublicationCheck',
            'OptionalRoadBuilderCheck','BridgeNetworkFieldsCheck','Lift01SectionRolesCheck','TowerAssemblyCheck',
            'RoadContextCheck','NativePaletteCheck','MovableUvFrameCheck','MovableUvChartCheck',
            'RepeatRegionCheck','MovableProjectionCheck',
            'DerivedGeometryCheck','MaterialPropertyOmissionCheck','MaterialPreparationCheck','PreparedRoadCheck',
            'MaterialMappingCheck','BulkRemovalCheck','DeletionIntentCheck','MappedPathCheck','UuidReservationCheck',
            'UnlockSnapshotCheck','PortableMigrationCheck','LocalizationCheck','ExportStateCheck','DependencyCopyCheck',
            'DependencySourceCheck','AssetLayoutCheck','DiskAuditCheck','PackIconCheck') {
        $parameters = @('run','--project',"tools/$name",'-c','Release')
        if ($name -in 'MaterialPreparationCheck','PreparedRoadCheck') { $parameters += @('--','assets/Materials') }
        Invoke-BridgeCheck $name 'dotnet' $parameters
    }
} finally {
    Pop-Location
    foreach ($key in $previous.Keys) { [Environment]::SetEnvironmentVariable($key, $previous[$key]) }
    $results | Export-Csv -LiteralPath (Join-Path $pass 'results.csv') -NoTypeInformation
}
$failed = @($results | Where-Object ExitCode -ne 0)
if ($failed.Count) { throw "$($failed.Count) failed checks. See $pass" }
Write-Output "All $($results.Count) offline checks passed."
