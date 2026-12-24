# LOD specification

Read this complete specification with the [generation contract](../contracts/generation-contract.md). It governs all bridge LOD work; material, mechanism and geometry obligations remain applicable.

## Native selection and source preservation

Object and network renderers can derive different effective LOD transitions from the same
authored bias. Copying a source bias, including zero, is not proof of equivalent near/far
behavior after conversion. Compare the source's native transition calculation with the final
network composition, including the actual selected road and structural index density, native
bias aggregation and threshold quantization. Retain every source LOD and its part coverage
under the applicable generation and source-representation requirements.

Use the actual prototype's native LOD parameters and the game's native selection implementation.
Every formula used to document or justify LOD behavior must meet the
[native LOD formula provenance requirements](../documentation-standards.md#evidence-and-normative-text),
including verified local Game.dll identity and exact native class/method evidence. A project
derivation, fit or inverse calculation is not a native formula and does not authorize an adjustment.

Preserve the actual prototype's authored LOD bias, shadow bias and complete LOD chain,
according to the applicable generation and source-representation requirements. Rebuild LOD mesh references to the
corresponding owned derived meshes and leave selection to the native forward calculation.
Do not compensate for object-to-network or road-composition differences by reverse-solving
or rewriting bias from road density, piece counts or a target distance, or by applying an
opposite shadow-bias adjustment. Moving that compensation offline, hardcoding its result or
renaming it does not change this restriction. Keep source assets and global quality settings
unchanged; no per-frame LOD controller is permitted. The game's normal native selection and
player-controlled graphics/LOD quality settings remain available.

## Required and optional source levels

Use the source contract for the part being assembled. A recorded child slot requires
a live root, its native `LodProperties`, an array covering that slot and a live mesh
at that exact index. Report the source render and missing component or level through
the existing generation failure path. Do not pad, reorder or synthesize geometry.
When the recording resolves each mesh separately by name, require the root's descriptor
for its authored biases without requiring an unused nested mesh list.

The recorded moving mechanisms require LOD1 and LOD2 except for PedestrianDraw02,
whose mechanism and footing require only LOD1. Its column still requires both lower
levels. Keep all declared levels when assembling an entire chain.
For fixed towers and pieces, read each source LOD declaration once per assembly
and pass it to the derivation step. Resolve each declared slot at its original index
before assigning the completed array to private LodProperties. Reject null holes
even when later slots are valid. Preserve legal absent and empty lists. Never
attach a partially built chain or write through source-owned properties. The Draw02 approach
includes a root-only intersection piece. Native roads, lanes and attachments may have
no lower meshes. In that case use the root, and for a distance beyond a nonempty native
list use its last mesh. An unresolved reference inside a selected slot cannot stand in
for a missing optional list.

Private sampling preserves source order, shared references and separate ownership
using iterative graph copying. Rebind every output slot within its owned render
group before publication. A missing source-to-owned mapping fails the graph without
assigning a partial list. The managed cases in `tools/DerivedGeometryCheck`
exercise these rules independently of live renderer selection.

## Generated geometry and level ownership

For every generated render level, preview and permanent creation must use the same final
model buffers for geometry and metadata. Follow `Game.AssetPipeline.AssetImportPipeline.CreateRenderPrefab`
for generated geometry. Use the model array length for the mesh count and the native
`Colossal.AssetPipeline.Geometry` methods `CalcTotalVertices`, `CalcTotalIndices` and
`CalcSurfaceArea` for the remaining statistics. Include all emitted models, retained
positions and final index buffers after widening, railing removal and recorded face
selection or subdivision. Preserve an authored LOD index override independently of the
actual index count. Keep authored placement and stacking bounds under the geometry rules.

For widened structures, the root's `LodProperties.m_LodMeshes` lists the replacement
meshes in authored order. Each listed mesh contributes one owned level using that root's
profile and railing plan. Its own LOD list belongs to its role as a separate root and must
never be copied, measured or expanded when deriving a child. This keeps self-references
and mutual references finite and allows separate roots to share a source mesh without
sharing derived state. Keep all other required components and preserve the source graph.

Offline checks must cover filtered and unfiltered geometry, changed area with unchanged
index count, multiple models, self-references, mutual references and shared sources.
Compare persisted metadata with the corresponding decoded geometry. Existing assets
remain subject to the [self-check migration rules](../contracts/self-check-contract.md).
A statistics discrepancy alone does not authorize removing a bridge or changing its identity.

## Native calculation sources and notation

The following are forward calculations transcribed from the inspected native implementation,
not a project inverse, fitted distance rule or permission to change authored parameters.
The local Game.dll SHA-256 is
`F076DF4B70AA0F21A80345E03A052CA2273BC6754F41DAB7E63D837837A43745`;
assembly/file/product versions are all `0.0.0.0`. The [native source record](../archive/audits/native-lod-formula-sources.md)
identifies the exact extracts, hashes and line ranges. Recheck them when the binary changes.

Lengths and bounds sizes use native world metres; surface area uses square metres. Index
counts are index entries, not triangle counts. Biases, logarithms, quantized limits and LOD
indices are dimensionless. `m` below is the native `metersPerPixel` rendering-size quantity,
not a camera distance. Preserve native float operations, constants, branches and ordering;
mathematical notation does not authorize replacing bit operations with a fitted logarithm.

### Mesh bias preparation

Source: `Game.Prefabs.MeshSystem.OnUpdate`, extract lines 453–510, with
[identity and locator](../archive/audits/native-lod-formula-sources.md#mesh-bias-preparation).
When the native LOD buffer exists, authored `LodProperties` contributes:

$$
\begin{aligned}
B&=\mathrm{component.m\_Bias} \\
S&=S_{\mathrm{existing}}+\mathrm{component.m\_Bias}+\mathrm{component.m\_ShadowBias}
\end{aligned}
$$

`S_existing` is the previously prepared native shadow bias, not assumed zero.
Without that buffer, the small-mesh branch applies only when maximum bounds dimension
`d` is positive and at most 5 metres:

$$
\begin{aligned}
B&=1.2\left(\frac{d}{5}\right)^3 \\
S&=\max(S_{\mathrm{existing}},1.5B)
\end{aligned}
$$

When $\mathrm{prefab.surfaceArea}>0$, let $(x,y,z)=\mathrm{bounds.max}-\mathrm{bounds.min}$
and $A=\mathrm{prefab.surfaceArea}$. Native area/shape corrections then apply:

$$
\begin{aligned}
a&=\log_2\sqrt{\operatorname{clamp}\left(\frac{A}{2(xy+yz+zx)},10^{-6},1\right)} \\
c&=\log_2\sqrt{\operatorname{clamp}\left(\frac{3\max(\min(x,y),\min(y,z),\min(z,x))}{x+y+z},10^{-6},1\right)} \\
B&\gets B-a \\
S&\gets S-(1.5a+c)
\end{aligned}
$$

These are native preparation steps, not custom shadow compensation. Preserve the actual
native branch and previously prepared fields instead of applying all branches unconditionally.

### Network composition density and bias

Source: `Game.Prefabs.NetCompositionMeshRefSystem.CompositionMeshRefJob.CalculatePieceData`,
lines 161–205, with [identity and locator](../archive/audits/native-lod-formula-sources.md#composition-density-and-bias).
For the actual supplied composition-piece buffer, use each piece's prepared MeshData:

$$
\begin{aligned}
F&=\sum_i\frac{I_i}{\max(1,z_{\max,i}-z_{\min,i})} \\
B_{\mathrm{net}}&=\frac{\sum_i B_i}{N}\quad(N\ne 0) \\
S_{\mathrm{net}}&=\frac{\sum_i S_i}{N}\quad(N\ne 0)
\end{aligned}
$$

`F` is index density per native metre (the denominator has a one-metre floor),
`I_i` is the piece index count and `N` is piece count. Both biases start at zero
and remain zero for an empty buffer. Bias averaging is arithmetic per piece, not weighted
by triangles, length or area. Include the actual selected-road and structural pieces in the
native buffer; do not substitute structure-only density for the combined composition.

### Object and network rendering size

Source: `Game.Rendering.RenderingUtils.GetRenderingSize` and
`GetShadowRenderingSize`, lines 137–208, with
[identity and locator](../archive/audits/native-lod-formula-sources.md#rendering-size-and-quantization).
For a non-stacked object with native bounds sizes `(x,y,z)` and index count `I`:

$$
\begin{aligned}
\mathrm{R3}(x,y,z)&=(x+y+z)\cdot\frac{1}{3} \\
\mathrm{R3I}(x,y,z,I)&=(x+y+z)\cdot 0.57735026\cdot\operatorname{rsqrt}(I)
\end{aligned}
$$

The unweighted overload supplies the initial rendering size; the indexed overload supplies
lower-mesh boundary calculations. For network width `w`, height range size `h`
and composition index density `F`:

$$
\begin{aligned}
L&=\max(8w,4h) \\
\mathrm{R2}(w,h)&=\mathrm{R3}(w,h,L) \\
\mathrm{R2F}(w,h,F)&=\mathrm{R3I}(w,h,L,FL) \\
\mathrm{ShadowR2}(w,h)&=\mathrm{R3}(w,h,\max(2w,2h))
\end{aligned}
$$

For stacked Object lower-mesh boundaries the same native overload maps dimensions
and index density as follows; `meshSize` is the lower mesh's bounds size, while `boundsSize`
is the root group's size:

| Stack direction | Two-dimensional bounds input | Index density |
| --- | --- | --- |
| Right | boundsSize.z, boundsSize.y | $\frac{I}{\max(1,\mathrm{meshSize.x})}$ |
| Up | $\max(\mathrm{boundsSize.x},\mathrm{boundsSize.z}),\min(\mathrm{boundsSize.x},\mathrm{boundsSize.z})$ | $\frac{I}{\max(1,\mathrm{meshSize.y})}$ |
| Forward | boundsSize.x, boundsSize.y | $\frac{I}{\max(1,\mathrm{meshSize.z})}$ |
| None | Full boundsSize through R3I | Uses I directly, without density conversion |

The unindexed stacked overload uses the same dimension mapping through R2; its shadow
overload uses ShadowR2. Do not apply the unstacked object formula to a stacked source.

### Quantized limits and batch boundaries

Source: `Game.Rendering.RenderingUtils.CalculateLodLimit`, lines 75–84, and
`Game.Rendering.RequiredBatchesSystem.RequiredBatchesJob.InitializeBatchGroup`,
lines 510–712; see [rendering source](../archive/audits/native-lod-formula-sources.md#rendering-size-and-quantization)
and [batch source](../archive/audits/native-lod-formula-sources.md#batch-boundaries).
The exact limit helper is:

$$
\begin{aligned}
m&\gets m\cdot 2^{-\mathrm{bias}} \\
t&=m\cdot m \\
Q(m,\mathrm{bias})&=\left(255-\left(\operatorname{asint}(t\cdot t\cdot t)\gg 23\right)\right)\mathbin{\&}\mathtt{0xFF}
\end{aligned}
$$

`asint` reinterprets float bits as a signed integer; it is not a numeric cast.
Do not replace this discrete expression by a continuous distance formula. For Net groups,
the initial ordinary boundary uses Q(R2(w,h), B_net); the initial shadow boundary uses
Q(ShadowR2(w,h), S_net). Object groups instead begin with MeshData.m_MinLod and
MeshData.m_ShadowLod. With `K` lower-mesh references:

$$
\begin{aligned}
x&=\min(\text{initial ordinary boundary},255-K) \\
s&=\operatorname{clamp}(\text{initial shadow boundary},x,255)
\end{aligned}
$$

For $j=K-1,\ldots,0$ in descending order, emit the lower-mesh batch using the
current $x$ and $s$, then update them in order.

$$
\begin{aligned}
x&\gets\operatorname{clamp}(Q(\text{lower rendering size},\text{root ordinary bias})+1,x+1,255-j) \\
s&\gets\max(s,x)
\end{aligned}
$$

Emit the final root-mesh batch using the resulting $x$ and $s$.

The lower Net size uses that lower composition's index factor, with root width/height.
The lower Object size uses root bounds, lower mesh bounds and lower index count with
its stack direction. Zone uses its native ZoneMeshHelpers-generated count and root bounds
instead of reading a lower Object mesh. For Decal/Impostor lower meshes, the native branch substitutes one
quarter of the root index count. Lane handling uses lower index count divided by the lower
mesh's longitudinal bounds length with the same one-metre floor. These branch conditions
and the coarse-to-fine iteration matter: `CalculateLodLimit` alone is not the next batch's
minimum; the +1 and monotonic clamps must remain visible in reports.

## Acceptance

Acceptance compares source and generated effective thresholds, all retained LODs and shadow
behavior with differing selected-road compositions. Check preview, placed near/far rendering
and persisted reload separately; formula reconstruction and isolated native tests do not prove
camera-distance or visual acceptance. The [native source record](../archive/audits/native-lod-formula-sources.md) identifies the inspected implementation; numerical reconstruction does not establish game acceptance.

## Per-level triangle disclosure and reference scope

Before importing a non-Network prototype, record the triangle count of every source and generated LOD for each structural part. Identify the exact source version, mesh identity, retained or omitted levels, material partitions and corresponding generated parts. Distinguish a unique mesh from instantiated copies, a main span from towers/supports, and one variant or conditional piece from the whole realized bridge. State selected road, span count and placement multiplicities before giving an assembled total; do not sum mutually exclusive variants or every conditional section. A missing authored lower mesh is not a zero-triangle LOD.

Compare like-for-like scopes against the [installed non-mod bridge inventory](../archive/audits/native-bridge-lod-inventory.md). Approximately 5,000 triangles is a comparison reference only, not a hard limit, automatic simplification target or eligibility gate. Disclose visual/structural differences and costs rather than omitting members to meet that number. Do not substitute one main-mesh count for complete bridge cost or infer gameplay performance from triangle counts alone. Retain source evidence and report offline geometry, native rendering and performance acceptance separately.
