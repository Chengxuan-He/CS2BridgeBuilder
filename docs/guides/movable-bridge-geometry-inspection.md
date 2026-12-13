# Movable bridge geometry inspection

## Purpose

`tools/GeometryMetaprogram` supports `--skin-report` for inspecting actual native `.Geometry`
files before identifying replacement road triangles and authored structural parts. It runs
offline and does not start the game, register prefabs, construct bridges or modify game assets.

This command is measurement tooling. Its bone groups are not runtime widening profiles and do
not establish road/structure membership, correct bind poses, animation or visual acceptance.

## Run the inspection

From the repository root, set `$GameDir` to the actual game installation and
`$Scratch` to an isolated output directory. Build the tool against the matching
[managed assemblies](../../tools/GeometryMetaprogram/GeometryMetaprogram.csproj).

```powershell
$managed = Join-Path $GameDir 'Cities2_Data/Managed'
dotnet build tools/GeometryMetaprogram/GeometryMetaprogram.csproj -c Release "-p:GameManagedDir=$managed"
if ($LASTEXITCODE -ne 0) { throw "GeometryMetaprogram build failed" }
$tool = (Resolve-Path 'tools/GeometryMetaprogram/bin/Release/net8.0/GeometryMetaprogram.dll').Path
```

Extract the required geometry bytes from their original game package into a scratch directory.
Use the exact CID/package entry from the resource audit and verify its SHA-256 against the audit
before decoding. Include every object mesh and every referenced LOD; do not stop at the first mesh
or treat a main-mesh report as coverage of its support meshes.

Set `$SourceName` to the extracted filename stem. Resolve the input and report paths
before switching to the installed game's `Cities2_Data/Plugins/x86_64` directory for
native `PipelinePlugin.dll` resolution. Use a separate report path for each input.

```powershell
$geometry = (Resolve-Path -LiteralPath (Join-Path $Scratch "$SourceName.Geometry")).Path
$report = Join-Path (Resolve-Path -LiteralPath $Scratch).Path "$SourceName.md"
Push-Location -LiteralPath (Join-Path $GameDir 'Cities2_Data/Plugins/x86_64') -ErrorAction Stop
try {
    dotnet $tool --skin-report $geometry $report
    if ($LASTEXITCODE -ne 0) { throw "Skin inspection failed" }
} finally {
    Pop-Location
}
```

The output is a Markdown report and one `.mesh-N.obj` inspection file for each skinned mesh.
Keep OBJ files in scratch storage. User-facing reports belong in the task's output directory and
must remain Markdown. Each report records the source filename and SHA-256, vertex/triangle counts,
raw bone groups, per-group bounds and mixed-bone triangle counts.

## Native format evidence

The reader follows the installed `GeometryAsset.DecompressIndexData` and
`GeometryAsset.DecompressAttributeData` implementations:

- File flag 1 selects meshopt; file flag 2 selects ZSTD. When both are present, ZSTD is removed first.
- Mesh flag 1 selects 32-bit indices; otherwise indices are 16-bit. Vertex count does not select this.
- Positions in this inspection path must be `Float32x3`.
- The opt-in skin inspection requires the audited rigid `BlendIndices:UInt32x1` layout.
- A geometry mesh without skin data is reported as such; it does not receive an invented bone.
- Unsupported skin layouts are rejected explicitly, rather than interpreted as the audited layout.

The ordinary position/index analysis commands do not opt into the rigid-skin layout check.
The [report writer](../../tools/GeometryMetaprogram/MovableSkinReport.cs) checks decoded
positions for finite values and validates triangle index ranges. Use the report as an
offline measurement only.

## Interpret the results

Geometry bone indices, procedural connection IDs and attachment parent identifiers are different.
Join geometry indices to the exact corresponding render prefab's `ProceduralAnimationProperties`
array before interpreting motion. Compare the hierarchy, bind poses and procedural types as well.

A bone group can contain road, railings and structural members simultaneously. A triangle with
vertices assigned to different native bones can be intentionally authored structure. Preserve it;
do not delete it just to make the report show zero mixed-bone triangles. The generated road's
rigid seam constraints are a separate requirement.

For widening, identify complete authored logical parts using the highest-detail evidence and
transfer that classification to every LOD. Native bone membership alone is not a widening rule.
The project contract's `x = 0` rule remains unchanged.

## Recorded execution

Consult the [archived inspection and evidence limits](../archive/implementation/movable-bridges-implementation.md#native-skeleton-persistence)
for the previous run. Record the source hashes, tool revision and decoder results
for each new inspection.
