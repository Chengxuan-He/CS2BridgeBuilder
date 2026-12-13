# Preparing repeat materials

Use this procedure for eligible road content under the [source-atlas requirements](../specs/material-spec.md#repeat-unit-producer-format-and-sampling). Read the complete material specification and contract first. The specification owns eligibility, manifest fields, sampling, native formats and acceptance criteria; this guide owns command execution. A successful producer run is not in-game visual or cold-load acceptance.

## Prepare an isolated workspace

Use a private Unity project, source-output directory, prepared-material output and log. Follow the [coordination and environment obligations](../contracts/development-contract.md#project-implementation-requirements) for ownership and cleanup. Obtain the exact original Surface, complete native channel/mip inputs and reviewed periodic-boundary evidence identified by the manifest. Search the actual built-in Blob archives and VT archives before concluding an original Texture is unavailable.

Check that the private project contains `Assets/Editor` and `ProjectSettings/ProjectSettings.asset`.
The [producer script](../../tools/Prepare-RepeatUnits.ps1) switches that project to linear
color space and copies editor scripts and a compute shader into its Assets directory.
Use a dedicated project and a fresh log. Set `-Unity` to the installed editor executable
if the default location differs. Keep the product store private as well. By default
the script appends `.products` to the output path.

## Extract VT-only sources

For a VT-only source, set `$Manifest` to the reviewed input JSON, `$SourceOutput`
to a fresh private directory and `$GameData` to the installed `Cities2_Data` directory.
Run the adapter from the repository root before the repeat producer.

```powershell
python tools/PrepareRepeatUnits/ExtractVtSources.py $Manifest $SourceOutput $GameData
if ($LASTEXITCODE -ne 0) { throw "VT extraction failed" }
$Manifest = Join-Path $SourceOutput 'manifest.json'
```

Use its resulting `manifest.json` directly with the producer below. Keep reconstructed full-source Textures and source reports in the private workspace; they are offline inputs, not packaged prepared materials. Review `extraction.json` and source provenance against the specification's reconstruction and complete-mip requirements. Do not copy the game's large original MidMips caches into the prepared package.

## Run the repeat-unit producer

Set `$Style` to the registered style ID, such as `Lift01`. Supply the private Unity
project, product output root, prepared Materials root, JSON report and Unity log
as separate paths. Use the reviewed manifest directly for sources that need no
extraction. Run the shared entry point from the repository root.

```powershell
.\tools\Prepare-RepeatUnits.ps1 -Style $Style -ProjectPath $PrivateProject `
  -GameData $GameData -Manifest $Manifest -Output $OutputRoot `
  -PreparedMaterials $PreparedMaterials -Report $Report -LogPath $LogPath
```

Check for a successful process exit and `PASS genuine repeat units:` in this run's
Unity log. Inspect the report, then verify the emitted complete native resource graph
under the [material verification procedure](../specs/material-spec.md#material-verification-requirements).
Preserve source files and report unresolved failures instead of substituting lower resolution,
incomplete mips or a full-span bake. Retain reproducible evidence outside temporary
environments before their required cleanup.
