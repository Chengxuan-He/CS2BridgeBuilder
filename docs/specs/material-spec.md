# Material generation specification

Required companion: [Material Contract](../contracts/material-contract.md). Both documents are normative; read applicable requirements from both. See the [complete scope maps](../contracts/reading-map.md) for additional relocated sections.

This document is normative within its stated scope. Responsibility-based placement does not
change requirement strength, existing specialist exceptions or explicit user authorizations.
Specifications are equally normative; this separation introduces no new precedence hierarchy.

<a id="custom-materials-are-limited-to-movable-bridge-roads"></a>

## Synthesized material scope

Only non-Network material conversion and movable-bridge road and rail running surfaces may
require or use synthesized materials. This is eligibility, not a requirement to synthesize every
material: reuse compatible original prototype materials whenever they satisfy the requirements.
Movable running-surface scope includes
measured fixed running caps and intended road markings; tracks are included. Other components
retain original prototype materials by default. The separate non-Network conversion below permits
a mod-owned precompiled custom program only where the compatible native network shader cannot
preserve required source appearance semantics. It does not authorize automatic structural
recoloring or changing the selected native road's materials. Player-selected appearance follows
the [bridge asset-color requirements](#native-bridge-instance-colors). Native Default, DefaultCutout and
Glass are native shaders, not custom programs. Geometry adaptation alone grants no additional
replacement permission. Read the complete [custom shader specification](custom-shader-spec.md)
for the two classes, reuse order, program table and lifecycle requirements.

Preserve the complete original native dependency graph through [independent owner snapshots](../contracts/persistence-contract.md#generation-17-persist-external-dependencies-as-identical-cid-copies-owned-by-each-bridge): byte-identical non-built-in resources keep their CIDs, while built-ins remain references.
A VT-bearing Surface header and its native cache/mip dependencies are not interchangeable with a
raw Texture file; retain the actual resource types and relationships. Do not persist shader copies,
program bundles or registration recipes per owner. All authorized custom programs
remain mod-owned under [program registration](#material-dynamically-generated-and-independently-persisted-material-shaders-part-2).

## Non-Network native material-template conversion



A non-Network prototype integrated into native network rendering may use a necessary conversion
from its original native object material template to the compatible native network template.
This is an explicit exception to retaining the original Surface/template identity. Prefer a
compatible native shader; when it lacks required source appearance semantics, use the scoped
mod-owned precompiled program under the [instance-palette rule](#native-material-consumers-and-instance-palette-preservation). Select the target from the
actual source and target rendering protocols; do not apply one template blindly to every source
or require original-template reuse as the only permitted implementation.

Preserve complete source appearance: actual texture/channel bindings and native dependencies,
property defaults/overrides, UV projection and sampling, alpha/cutout/blending, normals/tangents,
PBR and required keywords at every LOD. Match the target's actual vertex, deformation and instance
protocol. Keep compatible original references where conversion is unnecessary. A packed VTSurface
is not a prerequisite: standalone VTTexture dependencies are also valid. Preserve their actual
native headers, channel relationships and cache/mip dependencies for unchanged channels, rather
than rejecting their representation. Runtime descriptor/template and necessary native VT resource
conversion remain permitted when they preserve original compressed texels, all mips and appearance.
Native container decompression/repacking and header/dependency adaptation are not material baking;
per-pixel appearance evaluation into replacement texture payloads, texture resampling and lossy
codec recompression are. Ordinary shader evaluation during drawing is rendering, not baking. Do not
confuse this permission with arbitrary VT flattening or source-pixel modification.

Changed Surface descriptors receive distinct generated identities and persist with their complete
native dependency closure; unchanged external dependencies retain byte-identical owner snapshots
and original CIDs, while built-ins remain references. Never copy shader programs into an owner,
mutate source assets, or infer authorization for arbitrary custom shaders. Compare source/output
bindings, appearance properties, native vertex decoding and all LODs offline, then record native
network rendering, ordinary preview and cold-load acceptance separately. A serialized descriptor
or isolated shader test is not in-game visual acceptance.

## Native material consumers and instance-palette preservation



Establish source and target support from the actual native producers and consumers, not a Surface
property table, successful serialization or a familiar shader name. Inspect every applicable
pass/keyword and DOTS/non-DOTS variant, including referenced extra compiled parameter blobs and
instance-buffer bindings. Trace the native producer of each consumed instance value. A persisted
`_ColorMask` property does not establish consumption of `colossal_ColorMask` instance data.
Record source resource hashes, shader names, variant/record locations and producer methods;
extraction-local numeric IDs are locators, never stable protocol identities.

Resolve the actual authored palette, including alpha, its native color-space conversion (including
`Color.linear` where consumed), effective ControlMask, defaults and overrides for every material
slot and LOD. Preserve transparency, cutout/blending, normals and all PBR channels. For the native
Default palette protocol, palette alpha controls smoothness and coating, not surface transparency
or metallic: preserve BaseColor alpha, Mask metallic/R and Mask B while applying the evidenced
smoothness/A and coating/G operations. Do not infer another source's semantics from these channel
names. Follow the complete source shader through final saturation, snow/weather and infoview
branches in their actual context; an intermediate expression alone cannot establish HDR output
or the required storage range. Do not freeze dynamic native effects into a fixed texture.

When a necessary non-Network conversion cannot consume source instance-palette semantics,
preserve them in a mod-owned precompiled custom shader that uses the native network geometry
protocol and evaluates the complete source appearance on the original sampled textures.
Persist the three linear RGBA palette vectors as `_BridgeBuilderPalette0`,
`_BridgeBuilderPalette1` and `_BridgeBuilderPalette2` on native Surfaces. Apply native `Color.linear`
once when converting authored colors to these vectors; do not linearize them again when binding
or sampling. The stable family is `BridgeBuilder/NetworkPalette`, with its native queue included
in the existing family/queue identity. Persist ordinary appearance inputs; do not save shader
copies. Retain native shaders when they already express the required behavior. A pure-white
palette with every RGBA component equal to one is an identity bypass for the evidenced protocol;
an empty palette qualifies only when the actual native producer supplies that default. Neither
case needs a palette shader for default appearance alone; interactive color support follows the
[bridge asset-color specification](#native-bridge-instance-colors). Unknown valid sources require their own consumer evidence, not a
style-name whitelist, assumed white palette or another source's shader recipe.

Non-Network material conversion must not bake appearance at runtime: no per-pixel palette/color
evaluation into new texture pixels, GPU readback for baking, mip regeneration, resampling or
texture recompression during startup, loading, preview, generation, regeneration or export.
A CPU implementation, first-use cache, background worker or renamed conversion helper is still
runtime baking. Do not retain a baking fallback when the required shader is unavailable; use the
existing explicit operation-failure contract. Offline tools may prepare permitted native resources
and precompile programs, but runtime loads/binds programs and converts only the necessary native
representation while preserving source texture signals. This restriction applies to all
non-Network bridge conversions; it does not replace the separately scoped movable-road rules.

Keep the original textures, complete mips, color spaces, native sampling/filtering and dynamic
weather/infoview evaluation. Do not approximate nonlinear source sampling by filtering precolored
texels: filtering and palette evaluation need not commute. Preserve BaseColor alpha, Mask
metallic/R and B and unrelated channels while the shader applies the evidenced smoothness/coating
semantics. Compare every affected LOD and slot in ordinary preview and native placed rendering.
Keep existing saved-owner observations separate from newly generated output.

Offline acceptance records per-LOD/slot/channel mip and pixel counts, dimensions, color space,
numeric error and unchanged-component/channel checks, including the white/default-white bypass.
Exercise actual native save, unload and cold read of the complete dependency graph. Verify GPU
codec/color-space interpretation separately from serialization and CPU arithmetic. Compare actual
source and generated-owner resources and rendering; isolated Unity/GPU checks are not native game
visual acceptance. Report serialized/package/owner byte changes, GPU resident memory and measured
processing/rendering costs separately, with unmeasured performance explicit. Neither a smaller
file nor an offline PASS establishes acceptable appearance or performance. These are development
evidence obligations, not runtime internal-result validation or new self-check/migration gates.

The [native palette conversion audit](../archive/audits/native-palette-conversion.md) records a
superseded baking experiment and its evidence limits; it supplies no current runtime permission or universal palette constants.

<a id="native-bridge-instance-colors"></a>

## Bridge asset colors

Bridge Builder must not customize native archetypes to prevent map-instance coloring, remove saved instance overrides at load or any alternate automatic stage, or supply instance palette shaders, uploaders, scanners or compatibility patches. Existing saved overrides remain untouched. Preserve native ColorProperties, MeshColor rendering and asset-wide palette editing; unrelated native customization remains the game's responsibility.

### Asset palette persistence workflow

```mermaid
flowchart TD
    A[Create or management palette commit] --> B[Select owned structural render graph]
    B --> C[Preserve principal source default and each channel alpha]
    C --> D[Write native owner palette and render ColorProperties]
    D --> E[Write owned network Surface palette constants]
    E --> F[Persist atomically and refresh native resources]
    G[Self-check published owner] --> H{Current persisted palette representation?}
    H -->|No| I[Back up and migrate with the same writer]
    I --> F
    H -->|Yes| J[No writes]
    F --> K[Native rendering consumes persisted asset data]
```

Bridge Builder creation and management controls edit one generated-asset palette. There is no
Bridge Builder map-instance coloring feature, aggregate palette scanner, instance-property
uploader or historical material adapter. Native and third-party placement and rendering retain
their own behavior; unrelated Prefabs, including network lanes, never enter this asset-edit path.

Eligibility follows the recorded structural source mask channels and actual rendering consumer.
Preserve original textures, UVs, every mip and LOD, alpha, smoothness/coating semantics, PBR,
weather and infoview behavior. Apply RGB in the native linear space once. Non-colorable parts
and selected-road paving, markings and attachments remain unchanged.

The owner's native palette is the edit authority. Persist its effective values into owned render
ColorProperties and the existing `_BridgeBuilderPalette0` through `2` network Surface constants.
Never mutate original sources or another owner's resources. Keep native asset identities and
references, and preserve the original principal-structure palette for Reset independently of the
currently selected palette. Source defaults are specific to each bridge's recorded principal role;
never borrow a different bridge's default palette. A native inactive variation may retain that
original default within the owner component, without a second configuration registry.

During creation, select the principal and each editable render by its authored role and
the exact target instance in the current bridge's save plan. A matching name or a link
from an owned LOD cannot grant write access. Follow shared sections, objects and LODs
in authored order with an iterative traversal that visits each prefab once. For mixed
material slots, update only the network palette Surfaces created by the same bridge
factory. Before changing an existing ColorProperties component, verify that its native
owner is the target prefab. Existing asset edits and self-check must keep shared dependency copies read-only,
including those stored under the owner's `Dependencies` directory. Apply the ownership
rules before changing files, native color components or loaded material constants.

Creation, management commits and self-check use the same current-format writer. Historical
root-only palettes are converted persistently by self-check after backup; normal rendering does
not adapt old formats or substitute per-batch private materials. Current owners are byte-stable
on repeated inspection. Actual commit failures restore prior files and state. Native resource
refresh after a successful edit is bounded to that asset, not a continuous map scan.

Keep stable mod-owned program identities and native container layouts. Dormant published shader
slots and override branches must be removed from the authored program and payload. Keep the stable asset program identity and native geometry instancing protocol. Asset colors render only from persisted palette constants.

Color-only preview edits reuse realized private preview materials and property blocks under the
[preview refresh contract](preview-spec.md#color-only-preview-refresh). They do not create assets,
clone materials repeatedly, extract textures or compile programs. Test generation, management,
Reset, commit rollback, two owners, every LOD, migration idempotence and cold loading separately.
Offline tests are not native visual acceptance. The [retired NetLane incident](../archive/incidents/netlane-color-lookup-20261208.md)
retains historical API evidence, not a requirement to restore the removed instance feature.

## Custom shader table

Read the complete [custom shader specification](custom-shader-spec.md), including its
[two classes and reuse order](custom-shader-spec.md#two-shader-classes-and-reuse-order) and
[canonical program table](custom-shader-spec.md#custom-shader-table).

<a id="repository-offline-source-atlas-repeat-materials"></a>

## Offline source-atlas repeat materials




Apply [prototype-supported road tiling](#material-prototype-supported-road-surfaces-must-tile), [all-LOD marking removal](#material-remove-embedded-road-markings-at-every-lod), and [source-atlas derivation and producer format](#material-offline-source-atlas-repeat-materials). [Non-road reuse](#material-non-road-materials-and-road-composition-are-separate) governs structural sources; [verification](#material-verification-requirements) and [package reporting](../contracts/material-contract.md#material-5-per-bridge-material-directory-and-mod-packaging) govern acceptance and measurements. Documentation changes establish neither implementation nor visual acceptance and do not change runtime strings.

<a id="repository-dynamically-generated-persistent-material-shaders"></a>

## Mod-owned precompiled material shaders

Follow [program ownership and registration](../contracts/material-contract.md#material-dynamically-generated-and-independently-persisted-material-shaders)
and [native graphs, identities and offline compilation](#material-dynamically-generated-and-independently-persisted-material-shaders-part-2).

Offline container producers preserve format, range and seed-integrity checks across architectures,
compiler versions and options; the native-program section defines variable-length output handling.

Selected-road decals follow [source identity and coverage](material-spec.md#material-source-preserving-selected-road-decals): preserve each original texture, alpha and evaluated UV; no name/type/CID filtering or generic white/yellow replacement. Distinct transparent layers cannot erase each other by footprint alone.

Follow [mechanism wear, fixed caps and external approaches](#material-prototype-owned-mechanism-wear-including-fixed-ends)
for deterioration and colored-asphalt handling.

Native light effects and the four attachment exceptions in [movable contract section 19](movable-spec.md#movable-19-common-motion-stacking-visibility-and-underside) retain their existing native attachment/BoneHistory behavior. Ordinary nested meshes use direct skeleton binding; no new mod-driven tracking controller is permitted.

Follow [preview execution and viewport capture](../contracts/reading-map.md#bridge-preview-specification) for continuous background dispatch, batched lane preparation and viewport-sized output with optional SMAA.

<a id="material-packaged-textures-belong-to-road-running-surfaces"></a>

## Packaged textures belong to road running surfaces

A packaged `.Texture` must have a measured road-surface consumer. Check the actual
faces, appearance type, LOD and native Surface channel that references it. Asphalt,
walkable sidewalk paving, running grating, running caps and selected-road paint
qualify only on their measured road-facing domains. A structural platform, curb
sidewall, truss, cable or underside uses its original game or DLC texture references.
This requirement also applies when a road and a structural face share the same atlas.
A descriptor conversion within the movable-bridge road and rail running-surface scope or the [non-Network native-template exception](#non-network-native-material-template-conversion) may bind original native channels.
It must never give a non-road consumer a dependency on a packaged texture.

Retain valid native UV projection, sampling and mip identities. A local repeating
atlas island that cannot be sampled at a requested width through its original
representation retains its authored coordinates. Record any resulting change in
physical density. Do not bake a structural repeat or wrap individual vertices into
an atlas chart to fill that gap. This supersedes earlier structural repeat permissions,
including the earlier Lift05 profile recipe. Independently persisted external owner
copies remain governed by the dependency persistence contract.

Follow [player-controlled generation](../contracts/generation-contract.md#generation-player-controlled-generation-without-structural-rejection-gates): do not reject a generation request
because of structural shape, width, signed scale, degeneracy, overlap, clearance or appearance
quality. Such checks belong to offline verification. Material
no-match selects Original. Preserve external file/schema/index validation at IO boundaries and
actual write/native API failures; trust internal arithmetic under the execution policy. This applies to all bridge
families and LODs without changing historical dependency recovery.

<a id="material-scope-and-authority-part-2"></a>

## Road and non-road appearance routing



Related requirements: [Material Contract](../contracts/material-contract.md#material-scope-and-authority).

For movable bridges, the generation design is: **reuse original native textures for every non-road surface; compose
or precompose prototype-supported road appearance types; use compatible original or
corresponding native object road materials for other types under [section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime); preserve source density, tile prototype-supported road appearances without stretching, and
retain evidenced mapping modes for non-road materials**. This is a generation requirement, not a finding about how the original game
converts roads. Current code and prepared resources are not proof of compliance.

Road composition requires both a verified actual receiver appearance type and its corresponding
measured prototype material at the target physical part. That matching part uses prototype appearance. Otherwise use the compatible
input or corresponding native object road material under [section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime). Resolve this per type and domain, never for the whole road.
Examples of independently supported types include asphalt, sidewalks and wheel-track/rut effects.
One prototype may support only some of these; no universal support list is implied. Establish
support from that prototype's measured data. A supported layer does not authorize
replacing unrelated appearance categories. Preserve required masks, original domain boundaries
and complete source layers under [section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime)'s corresponding representation requirements.

<a id="material-physical-prototype-part-correspondence"></a>

## Physical prototype-part correspondence

Within the single selected elevated-road context, resolve the target's actual prototype part
before selecting its material. Both conditions are required: the selected receiver's complete
source appearance is identified, and a measured corresponding prototype material exists at that
physical position/part. A type label or bridge-wide support flag alone satisfies neither condition.
Apply this at every LOD to moving decks, fixed running caps, moving sidewalks, fixed sidewalk
platforms and external connecting approaches separately. Motion/bone assignment and material-part
assignment are distinct: a fixed cap inside a mechanism is not the moving deck's material domain.

Preserve different prototype materials in different parts even when they accept the same selected
input category. Same-category source/density/phase coordination applies to domains that share the
same evidenced prototype appearance; it must not erase intentionally different fixed paving,
concrete, grating or moving-road content. A measured example is retained in the [Draw01 evidence](../archive/audits/material-implementation-records.md#draw01-physical-part-correspondence).



External approaches with no corresponding prototype road part retain their original selected-road
route. Their native elevated network material, UV inputs and composition appearance states must
match the selected road. Appending mechanism edge/node rules must not inject prototype `Pavement`,
`Gravel` or `Tiles` states into this native network: these are road appearance selectors, not motion
requirements. Preserve all selected-road rules, including their conditions and appearance states;
retain non-appearance mechanism states and node match modes. Apply this common merge at every
mechanism-state producer, independent of road names, Surface identities and bridge style. Fixed
running caps within the mechanism remain governed by their separate measured appearance routing.
Do not alter their baked geometry/materials merely to repair an external approach. They must not inherit a material merely from proximity to the mechanism, its road type,
a shared section or renderer. Native network and skinned-object realizations remain distinct.
A no-match returns Original without throwing; required matched-resource failures remain explicit.

Resolve only material slots used by the requested faces. A missing original surface
or a missing source required by a selected atlas chart fails appearance assembly
through its result, identifying the source slot and affected level. Use the same
resolved surface for chart lookup and creation. A missing optional correspondence
still leaves the selected road's own surface unchanged. For Lift05 structural repeat
preparation, unchanged or fully removed domains require no prepared surface. If a
domain emits UV assignments, resolve its prepared surface before publishing the
domain and report a missing resource with its LOD and domain identifier.

#### Shared deck appearance

Where both decks of a coordinated style use a common approved road or ballast family, classify by the actual receiver on each deck. Preserve its motion, elevation, lane-aligned wear and selected-road paint at all LODs.

<a id="material-complete-material-coverage-of-a-replaced-component"></a>

## Complete material coverage of a replaced component

Evaluate the whole corresponding component, not only its upward-facing running surface.
Sidewalks, medians, fixed platforms and road caps may contain separate top, curb/edge,
vertical sidewall, bevel and end-cap material domains. Identify each actual source domain
and its measured prototype counterpart at that physical part; bind every matched domain
at every LOD. Do not leave an identified matching edge on selected-road brick/paving merely
because the top was replaced, nor treat a completed top-material route as complete component
coverage. Record original and generated face/submesh membership and actual visible bindings.

This is not a blanket instruction to give all edges the top material. Preserve the prototype's
distinct edge, closure and structural appearances. A median edge does not inherit a sidewalk
edge route from a shared atlas region, and an external approach does not inherit the mechanism's
materials. Where a domain has no measured corresponding prototype material, retain its compatible
Original route under [section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime). Do not broaden source classification or invent correspondence
to hide a material mismatch.

Material routing must not omit or delete the corresponding geometry. Preserve required bottom,
sidewall, cap and supporting faces under the source-face coverage contract, including all LODs
and their stable renderer ownership. Verify shape/indices separately from PBR/alpha/mip behavior;
do not close an apparent material hole with duplicate geometry. Density, normal frames, bones,
embedded-marking cleanup and separate intended native paint retain their existing rules.

Identify target parts from immutable prototype evidence and construction coordinates, not runtime
names, height guesses or texture resemblance. Keep original shape, bone ownership, physical
boundaries and conditional visibility. Use the same part correspondence in every LOD, including
simplified meshes, without adding period-driven cuts. Matched road appearances preserve original
physical density, complete PBR/alpha/cutout and valid mip/filter behavior; remove embedded markings
while retaining the selected road's separate intended native paint. A successful classification or
bound resource count does not prove the intended visible part actually uses that material.

<a id="material-complete-material-processing-without-propagated-exceptions-part-2"></a>

## Open-ended source material handling

```mermaid
flowchart TD
A[Read complete source graph and defaults] --> B[Compare actual receiving vertex and instance protocol]
B --> C{Compatible original reuse?}
C -->|Yes| D[Reuse original representation]
C -->|No| E{Equivalent conversion available?}
E -->|Yes| F[Convert with complete source semantics]
E -->|No| G[Construct authorized compatibility output with diagnosed differences]
D --> H[Realize once and finish native writes before consumers]
F --> H
G --> H
H --> I[Verify persistence and separately native rendering]
H -->|Actual operation failure| J[Report failure and clean owned partial output]
```


Related requirements: [Material Contract](../contracts/material-contract.md#material-complete-material-processing-without-propagated-exceptions), [Material Contract](../contracts/material-contract.md#material-complete-material-processing-without-propagated-exceptions-part-3).

This conversion plan applies only to movable-bridge road and rail running-surface materials under the [scope boundary](../contracts/material-contract.md#material-scope-and-authority). Static bridge and non-running structural source materials retain their original references except for the separately scoped [non-Network native-template conversion](#non-network-native-material-template-conversion); native geometry/instance adaptation is separate.

The set of valid selected-road materials is open-ended. Resolve actual source graphs,
shader/property semantics, receiver inputs and native capabilities through one common plan:
compatible original reuse first, evidenced equivalent conversion second, and a visible native
object compatibility representation when complete equivalence is unavailable. Never select
adapters by road/material name or source CID. Source identities remain provenance and native
asset references, not a support whitelist.

**Authorized compatibility output (current policy):** a valid material must not fail generation
solely because a shader, keyword, layer, default, stack layout, projection or transparency feature
is unsupported. Return a genuinely constructed, renderable processed material and non-blocking
technical difference diagnostics. Retain source color, texture content and mapping wherever the
receiving native protocol can express them. Report any layer-selection, blend, world-anchoring,
alpha/sorting, lighting or projection approximation; do not call it exact original reuse. Missing
optional shader features are not corrupt assets. Do not blind-bind an incompatible network shader
onto object vertices or replace source data with an empty success result.

<a id="unsupported-material-properties"></a>

Unsupported material properties are a non-blocking compatibility outcome. Remove each
unsupported property from every typed output dictionary and omit its unsupported binding;
do not merely omit copying a default while retaining a serialized override. Preserve supported
properties, textures, geometry and rendering features. Emit a deduplicated WARNING in the
technical log identifying the source/target shader and omitted property. Do not emit an ERROR,
show a dialog or panel error, or stop preview, generation or export for this outcome. Actual
resource IO, decoding, compilation and native API failures retain their failure contracts.

Full original reuse and equivalent conversion still mean all required source appearance is
retained. Compatibility output is explicitly a third, potentially lossy outcome. It may select
available source layers, approximate transparent surfaces using native object alpha modes, and
materialize source projected color on measured receivers using local source-resolution mappings.
Retained projected color must produce visible source-derived output, not a white/yellow
substitute. The mechanism asphalt normalization rule below deliberately omits its selected-road
color overlay; that requested appearance replacement is not an unsupported-material fallback. Avoid full-span texture baking, large GPU composition, arbitrary downsampling,
repeated coplanar receiver faces and unbounded per-pixel work. Preserve bones, LODs and ownership.

Every selected-road, lane and Original material within that movable-bridge road and rail running-surface conversion scope uses the same realization
entry. Non-road cables and static structures retain direct original material references. The caller supplies the actual geometry state: unchanged native network
inputs, or evaluated object-local positions/UVs with rigid procedural bones. A
Surface alone is insufficient to choose a renderer. Metadata-only prototype-source
reads do not certify that the source can render on an object.

1. Read the complete source descriptor, actual shader identity, template defaults,
   keywords, ordered texture stacks and ordinary/VT dependencies. Preserve source
   identities as provenance, not per-material adapter selectors.
2. Compare those requirements with the receiving native vertex and instance protocol.
   Direct reuse is valid only in a compatible context. Already evaluated curve or
   composition vertices must not run the source deformation again.
3. Select an evidenced native protocol conversion. The measured curved/object shader
   pair supports descriptor conversion after curve evaluation, including different
   template IDs using the same shader. Preserve resolved appearance defaults,
   overrides, valid appearance keywords, texture/VT identity and sampling. Geometry
   instance modes are derived from real inputs, not copied as appearance. Prepared
   resources are cached equivalent results of this same plan, not a separate route.
4. Realize once per generation and source/protocol, with owner-local changed identities.
   Finish native writes and required VT/cache initialization before consumers read.
   Preserve exact unchanged dependencies through the existing forward traversal.
   Failed operations expose no successful partial material and retain cleanup errors.
5. Verify the actual source and output descriptor, geometry layout and persistence;
   separately verify native rendering, motion and cold loading. For the authorized custom-program implementation, test mod-enabled loading and report the startup-registration dependency.

<a id="material-total-material-routing-by-part-and-actual-source"></a>

## Total material routing by part and actual source

```mermaid
flowchart TD
A[Resolve one elevated road context] --> B[Select actual physical and rendering part]
B --> C[Match source type and whole receiver domain]
C --> D{Measured prototype correspondence?}
D -->|Yes| E[Select matched prototype route]
D -->|No| F[Select Original source route]
E --> G[Realize in the part-specific native renderer]
F --> G
G --> H{Native operation outcome}
H -->|Success| I[Use in preview creation and export]
H -->|Failure| J[Return diagnosed failure without partial success]
```


Material matching/classification is a **noexcept decision**: when a measured corresponding
material route matches the actual source type, complete receiver domain and target part, select
that route; otherwise return the original source-material route. A missing correspondence,
unknown category, unmatched atlas region, absent optional mapping or mixed receiver not covered
by a whole-domain rule is an ordinary no-match, not a generation exception. Never infer complete
coverage from a root section named Sidewalk, one worldspace layer or a Surface family alone.
Prototype-supported appearances take priority only on their evidenced matching domains.

For every movable bridge and road LOD, classify the existing selected-road face in
its evaluated physical domain (fixed end or moving span). Plain asphalt on a
pedestrian running surface takes the prototype sidewalk appearance where that
physical part has a verified match. Replace the appearance on the same receiver
exactly once. Do not lay a second sidewalk mesh over it. Preserve curbs, gaps,
lane geometry and genuine markings. Treat dyed bicycle/bus asphalt as ordinary asphalt:
use the same measured prototype/corresponding asphalt route on the existing receiver,
including stationary mechanism caps, and do not reapply its lane-color projection.
Color coverage does not disable prototype support or split an otherwise identical asphalt
receiver. Unknown non-asphalt and genuinely mixed substrate coverage still follow the
ordinary source-routing rules. A single
selected piece can contain both walking and cycling strips. Neither a road's
display name nor a sampled RGB threshold establishes the role of a strip.

The common generation entry resolves the **elevated road-level branch once**, before width,
cloning and style processing, under [the all-bridge rule](generation-spec.md#generation-select-one-road-level-branch-before-generation).
All geometry, bridgeheads, decks, materials and LODs consume that immutable context. No material
consumer may enumerate/rank alternative levels, fall back to ground or combine another branch's
fields. Missing correspondence selects Original within the elevated context, not a new branch.

Keep all physical edge/node contributions and native local requirements, upgrades and directional
states. They are not road-level alternatives. Head/mechanism flags do not permit reselection;
measured physical height and pose remain independent of road-level choice. Mechanism and native
head material realization still use their distinct renderers.

Keep routing separate from material realization. `Original` records the actual input Surface,
channels, evaluated source coordinates and provenance; it is not a generic asphalt substitute.
Reuse that material directly in a compatible native render context. A moving object may require
a source-based native descriptor conversion or [section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime)'s evidenced corresponding object
material that preserves the complete source graph and sampling semantics. Do not change
an unrelated category or substitute a prototype patch merely to avoid a no-match. Preserve
unknown or mixed source decisions as Original; do not send them to a full-span bake or a
"missing material route" exception. A source representation must be implemented through the general complete pipeline above.
An incomplete adapter cannot certify success or invalidate an otherwise valid source.
A successful routing decision alone does not establish complete native rendering.

Branch by physical/rendering part before selecting the representation:

| Part | Material routing and realization |
| --- | --- |
| Moving deck and stationary running-surface regions inside its mechanism | Match the actual source/domain per LOD; realize a matching prototype route or the original-source route using the native skinned-object layout and existing bone assignment. |
| Native connecting bridgeheads and approach road pieces | Match their own actual composed occurrences and source faces per LOD. Keep network materials, network vertex encoding and native curve context; a matched replacement requires a compatible network descriptor and measured sampling. Do not bind an object Surface merely because the deck uses one. |
| Structure and unrelated external road | Retain their separate structural/original rules; neither a deck match nor a bridgehead match changes these bindings. |

The same evidenced prototype appearance on the two road branches must retain coherent category, PBR, physical density
and evidenced phase; do not copy one branch's UV encoding or assume their native mapping origins
are identical. Preserve all other source faces and conditional alternatives.

The non-throwing result contract applies through material realization and persistence as well
as matching. Translate actual native IO/registration failures into explicit failure results
with complete diagnostics; never translate them into successful output. Absence of a match
is a supported original-source route and does not establish corruption.
Preview, generation and export use this same routing policy at every LOD.

<a id="material-source-preserving-selected-road-decals"></a>

## Source-preserving selected-road decals




Every retained selected-road decal retains its source appearance identity: markings remain
markings and rail graphics remain rail graphics. Mechanism asphalt normalization deliberately
omits the selected road's albedo-only lane-color overlay; external native approaches retain it.
Use the actual source Surface, texture/VT channels, alpha, native texture area and evaluated
curve coordinates. Identify the lane-color role from native material effect semantics, not
road/material names, CIDs or sampled colors. Apart from explicitly specified road appearance
replacement rules, do not suppress a source or substitute a generic white/yellow ribbon. Do not extract symbols from a fixed atlas
or replace unknown artwork with constant UV paint. Reuse compatible native descriptors;
when an evaluated rigid object protocol requires conversion, retain original texture identities and sampling
through the common source-driven conversion, with a distinct derived descriptor identity.

Separate projection footprints from pixel coverage. Transparent regions do not own their
whole rectangle and must not erase another source layer underneath. Preserve native ordering
between distinct sources and share a material only for the same resolved source/protocol.
The receiving road mesh remains unchanged. Clip only the generated decal representation to
its receiver and motion domain, retain source UVs through clipping, and bind it to the existing
mechanism skeleton with the actual stack/object frame through the precompiled `BoneDecal` program.
This route applies to every retained decal, not only markings.
Decals, ordinary merged moving meshes and their corresponding bridge-leaf receivers must use
the same native motion module and motion sample. Conditional visibility, actual independent
animation, instance-color/emissive attachments and native light effects retain the existing
native attachment/BoneHistory route under [movable contract section 19](movable-spec.md#movable-19-common-motion-stacking-visibility-and-underside). Ordinary nested geometry
is not such an exception. Truly fixed components remain fixed. Following the deck through a new mod-controlled current/previous-frame transform
tracker or compensation controller is forbidden. A persisted parent connection alone is not
proof of same-sample rendering; verify moving poses under the native update order.
Static native decal materials retain continuous alpha blending; do not replace it by object
cutout, hashed coverage or alpha-renormalized mip textures. Curved source inputs must be
evaluated into the matching static decal protocol; merely rebinding a curved shader is invalid.
No runtime synchronization or full-span baking is introduced. Custom programs follow the authorized scope below; native light effects retain native positioning. Persist all required original external dependencies
independently. Record native alpha/blend limitations explicitly; a white replacement is not
source reuse. Validate original rail, line and colored sources, overlapping transparent areas,
both leaf bones and all render distances separately from human visual acceptance.

Only repeated segments of the same source occurrence share receiver-coverage bookkeeping; distinct translucent occurrences retain their ordering and coverage. Decal realization preserves existing GPU road computation and request-local LOD reuse. Descriptor identity alone does not establish native decal blend equivalence.

<a id="material-1-full-reuse-of-original-materials-must-create-no-new-materials"></a>

<a id="material-non-road-materials-and-road-composition-are-separate"></a>

## Non-road materials and road composition are separate

Except for the [non-Network native-template conversion](#non-network-native-material-template-conversion), retain original prototype materials for carried structure, towers, trusses, underside,
railings, mechanisms and other non-road components, at their corresponding LODs. Retain
original shader/template, parameters, keywords, texture bindings, channels and dependencies.
Do not recolor, clone, rebake, extract replacement structure textures or assign a new Surface
merely because geometry dimensions or the generated owner changed. Outside that native-template exception, structural texture derivation is prohibited. Fix unrelated mapping and native render-context problems separately;
a failed UV eligibility test alone does not authorize a replacement. Retain the source material
and attributes when no corresponding representation is available. Record appearance limitations
without blocking generation; actual resource or native API failures remain errors.

Within the movable-bridge road and rail running-surface processing scope, classify road appearance by actual source type and measured target physical part. Only their
verified correspondence enters prototype composition/precomposition. All other road types use
compatible input or corresponding native object road materials under [section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime). Asphalt, sidewalk surfacing and wheel-track/rut effects are
independent examples, not names for one blanket road category. Fixed structural platforms remain
structure; recorded running-surface caps retain their physical-domain rules. Selected rails,
sleepers, lane graphics, wires and attachments retain their separately specified original sources.

A shared Surface or atlas may serve both road and structure. Keep it unchanged for structural
faces for every non-road receiver,
and bind a supported type's road composite only to its road faces. Unsupported road
types follow [section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime)'s compatible road replacement rule. Never edit the shared atlas,
change its global parameters or clear embedded markings on behalf of the road. Use measured
part/material-domain membership, original bones and all LODs. Material separation grants no
additional geometric cuts or topology changes. Keep markings separate under movable section 18.

<a id="material-lane-aligned-wheel-track-appearance"></a>

## Lane-aligned wheel-track appearance

Follow the general [wheel-track placement rule](generation-spec.md#generation-wheel-track-placement-follows-actual-selected-lanes)
for movable roads requiring material processing. Test asphalt, sidewalk and wear support independently.
For a supported wear appearance, reuse the same complete measured wear source across lane uses,
with a matching background derived from the same road source. Keep BaseColor, Normal and Mask
source coordinates aligned, including any additional required channels. Preserve original physical
wear width, internal dark/light relationships and longitudinal density. Translate the whole
pattern so its measured visual wear center aligns with each actual selected native vehicle lane
center; do not retain an obsolete prototype lane-reference offset or center individual dark bands.
A dark band is not automatically an independent tire trace. Measure the complete pattern first.

Do not scale wear with lane/road width, infer lane positions from paint or distribute wear across
a stretched complete road cross-section. Do not place wear on shoulders, medians, curbs or other
regions without a corresponding vehicle lane. Those regions use the matching tiled background.
Apply the same placement and source-selection principles at every LOD, with that LOD's required
source resolution and native frames. No bridge-specific numerical width, center or source crop is
a universal constant. Keep selected geometry, bones and independent markings unchanged.
No full-span baking, period cuts or arbitrary structural derivatives are authorized.

<a id="material-2-preserve-source-resolution-and-pattern-scale"></a>

## Preserve source resolution and pattern scale



Follow the general bridge contract's [original UV projection and mapping rule](generation-spec.md#generation-preserve-original-uv-projection-and-mapping-mode).
That rule applies to fixed/non-movable and movable bridges, every part, material domain, LOD,
layer and axis. This section specifies material quality and size requirements in addition to
that common rule; it does not define a separate movable-only mapping policy.

Preserve native texture resolution, color space, normal encoding, channel correspondence, filtering,
anisotropy and complete mip/VT dependencies. Prototype-supported road appearances must tile
at original physical density, never stretch. For non-road or unsupported input appearances with
evidenced stretching axes, report the expected density change from retaining authored UVs;
do not call that density-preserving. A smaller page, different LOD or size limit never permits additional
resolution loss. Reuse original far-LOD resources only when they satisfy road tiling and marking-removal rules;
otherwise prepare a compliant road-only derivative at that LOD's source resolution. Do not
fabricate low-resolution replacements.

A newly converted VT Surface needs its own native reservation and texture parameter blocks
before publication, even when its source requires zero MidMips levels. Zero levels means no
intermediate cache file, not no virtual-texture initialization. Finish writing and closing the
descriptor before native registration/loading; keep original VT payloads unchanged. Initialization
must use the native streaming lifecycle, not a persistent mod-dependent rendering callback.
The native reservation must remain available when property references are released and later
reloaded for render-batch creation. Preserve it through the native pre-reservation API; a completed
tail read or a retained parameter-block field alone does not prove that the renderer can bind it.
Verify last-reference unload/reload and native batch reservation selection as well as source bytes.

Measure and report the complete persisted material graph of each generated bridge for information.
There is no per-bridge material byte ceiling or target range; do not reduce quality to meet one.
[Section 5](../contracts/material-contract.md#material-5-per-bridge-material-directory-and-mod-packaging) requires complete package measurements. Reduce redundant storage through valid reuse and
sharing, never omitted dependencies, downsampling or unauthorized pattern changes.

<a id="material-conversion-preserves-each-sampled-coordinate-field"></a>

## Conversion preserves each sampled coordinate field

When a moving surface requires `WorldLayeredPbr` under the
[custom shader table](custom-shader-spec.md#custom-shader-table), use the
[mod-enabled registration path](custom-shader-spec.md#custom-shader-loading-workflow).
Preserve the original base and world-coordinate sampling fields. Changing the base UV by
the ratio between layers cannot restore both fields. Verify production density in the actual
consumer as well as in isolated shader tests.
No receiver baking, mask/domain approximation, texture replacement or automatic
uniform multiplier is authorized by this program conversion.

Evaluate the source vertex coordinate protocol before material conversion. Network
encoded longitudinal rates/selectors are not ordinary mesh UVs. Preserve the resulting
base UV derivatives, offsets and any actually consumed texture transforms. An identity
Texture ST does not establish equal physical density; nor does equal texture resolution.
Do not activate an ST property that the source shader ignores.

A measured native packing/shader boundary discontinuity may require a narrowly recorded
UV representation adaptation prepared offline. For the [GO source case](../archive/bridge-styles/GOViaduct/implementation.md), only network parts 0/1/2 at source V == 1
may substitute the binary16 predecessor 0.99951171875; retain every other original UV
and leave object parts 3/4 unchanged. Record the affected source, part, LOD and vertex
membership, actual native packing/decoding and shader branch, and before/after sampling
error across all LODs. Shared generation consumes the explicit recorded UV data; it must
not rediscover membership or apply a runtime clamp. This limited representation correction
does not authorize global clamping, wrapping, atlas remapping, texture changes or mutation
of source assets. Preserve unrelated channels and report quantization separately from
native in-game appearance acceptance.

For evidenced base/worldspace layer protocols, retain each layer's own coordinate
field and the source blend mask. A base-only descriptor is processed compatibility
output, not a density-preserving conversion of the combined source. Original routing
must not bypass a supported general layered realization merely because no prototype
replacement matches. Select that realization by actual shader protocol and resolved
properties, never road names, source CIDs or template numbers alone.

A bounded common-period composite may realize such source layers when every varying
coordinate proves the same repeat period at the complete source sampling density.
Compute the required pixel footprint from all PBR channels and both coordinate fields;
never reduce it to fit a page. Reuse identical source/projection/phase results across
LODs within the request. Do not rasterize the receiver's full longitudinal extent,
truncate a period, change the blend mask, or replace the whole material by its world
layer. If a finite supported unit cannot be represented, retain explicitly diagnosed
compatibility output rather than silently claiming density preservation. Persist the
result and its dependencies independently; no runtime synchronization is introduced.

Tests must compare source coordinate derivatives and shader sampling against actual
uploaded output, including unchanged ST, non-unit source protocol rates, independent
world periods, masks and multiple LODs. Separate interpolation/filtering or mip errors
from physical-density errors and from unsupported source shader features.

<a id="material-3-tile-repeatable-materials-at-their-original-density"></a>

<a id="material-reuse-source-mapping-before-producing-pixels"></a>

## Reuse source mapping before producing pixels



Keep the original atlas and native material where they express the required mapping. Original
mesh panels may reuse an internal region through duplicated seam vertices and finite UV traversals.
This does not require a new texture. Do not infer a global period from repeated UV triangles,
rounded dimensions, a chart rectangle or source wrap flags. Do not replace a large triangle's
UVs with vertex-only modulo and claim it repeats internally.

For extracted original repeats, establish the actual source pattern, region, physical period,
orientation and boundary behavior across all channels and mips. Repeated UV triangles, a crop,
source wrap flags or a receiver rectangle alone do not prove a filterable repeat. The road rule
below permits authored repeats from original road content. Non-road textures remain native. A sampling variant is not a new content identity.

Prepare each necessary known content unit once offline and share it across uses. Preserve measured
bounds and physical scale. Fractional source extents may use upward-rounded sampling grids and
required native block alignment without padding the physical repeat interval. The bounded two-period
rule below is the only multiple-period storage exception. Record reconstruction/encoding errors.

<a id="material-prototype-supported-road-surfaces-must-tile"></a>

## Prototype-supported road surfaces must tile



For a movable bridge requiring road-material processing, a road appearance type supported by the corresponding
prototype must use that prototype's appearance through composition/precomposition, with tiling
at its original physical texel density and resolution. This includes asphalt, sidewalk paving
and other evidenced road-surface types, at every LOD and on moving and stationary road domains.
Do not stretch a finite source region to fit road width, lane width, length, caps or terminals.
A finite geometric domain limits where the material is drawn; it does not authorize stretching
its grain. Preserve selected geometry, lane layout, bones and independent markings. A Repeat
flag without continuous coordinates and the correct physical period/density does not satisfy this rule.
Non-road structure retains its own evidenced finite/stretch or repeating mapping; this road rule
does not authorize general structural remaking. Unsupported road categories follow [section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime).

Reuse a compliant native material where possible. Otherwise prepare a bounded independent repeat
outside the game from the prototype's pure corresponding road content. Original nonperiodic
road grain may be assembled into an authored repeat, with the same donor coordinates in BaseColor,
Normal and Mask and corresponding handling of every other required channel. Record donor regions,
physical scale, new period, phase and operations explicitly; an authored period is not evidence
of an original prototype period. Do not include gray curbs, concrete caps or other categories in
an asphalt region simply because its descriptor is labelled Asphalt. Domains of the same actual
appearance must have coherent source/PBR parameters, density, orientation and phase across
moving/fixed seams and LOD transitions. Preserve genuine category boundaries.

Preserve base-level source texel density in both directions, including the complete Jacobian
for oblique projections; keep the original grain scale. Do not downsample to meet a byte limit.
Generate a complete legal native mip chain for the new periodic content. Use periodic filtering,
linear-light BaseColor RGB filtering, correctly decoded/filtered/normalized/re-encoded normals,
and the actual semantics of mask, alpha and control channels. Unchanged resources retain their
original mip bytes; a newly authored road repeat need not copy old finite-atlas coarse mips that
contain unrelated edges, markings or nonperiodic neighborhoods. Record source inputs, reconstruction,
compression and per-channel/mip errors. This permission is limited to preparing the required road
repeat, not arbitrary replacement of other original mip signals or a global tolerance increase.
Validate both seams, all mip/filter/aniso behavior, native frames/loading and complete dependencies.
Report owner measurements without a ceiling and retain complete package-size reporting. No full-span pixels, per-receiver
texture copies or period-driven geometry cuts are permitted.

<a id="material-remove-embedded-road-markings-at-every-lod"></a>

## Remove embedded road markings at every LOD



Draw02 moving-leaf exception: remove embedded markings, but do not add selected-road paint on moving leaves. Keep intended paint on fixed running caps and external approaches. This paint-only exception preserves receivers, bones and other styles. See the movable integrated-paint section.

Processed movable-road materials, whether reused, prototype-derived or composed, must contain no embedded road
markings at any LOD, including
caps, transitions, terminal regions and distant merged atlases. Remove their contribution from
all affected PBR channels and every mip, not only BaseColor mip zero. Use an evidenced same-category
donor or explicit offline composition recipe; preserve grain scale, normals and unrelated content.
Do not modify a shared source atlas used by structure. Bind a new road-only derivative where needed,
with its own CID and complete dependency graph. A finite original-road binding is not an exception.

Continue generating the selected road's intended markings from its actual layout through that
bridge's decal path. Movable bridges use the authorized direct-skeleton decal program
on the mechanism's current motion sample, preserving source continuous alpha.
Do not delete this paint, change its layout or duplicate it with texture markings. Check near,
middle and far output: removing a line from one LOD or one cap is not completion.

<a id="material-integer-grid-mip-resampling-and-bounded-two-period-storage"></a>

## Integer-grid mip resampling and bounded two-period storage

For fractional lower-mip extents (for example $\frac{827}{2}=413.5$), offline preparation
may resample original mip signals onto the legal integer grid of a native texture.
Preserve physical period, phase, source bounds, channel correspondence and independent
axes. Record per-level density ratios and reconstruction errors; physical-scale
preservation does not imply identical rounded samples. This is a narrow exception
to exact mip-grid preservation under [section 2](material-spec.md#material-2-preserve-source-resolution-and-pattern-scale), not arbitrary downsampling.
Dimensions must follow the complete native chain, not independent per-level choices.
The current Texture2D path uses integer halving: 827, 413, 206, 103, 51, 25, 12, 6, 3, 1.

Alternatively, where necessary for this fractional-grid problem, exactly two copies
of one evidenced unit may be stored along the affected repeat axis. Keep the whole
chain consistent: base 1654 followed by 827 stores two physical periods at both
levels. Do not place an isolated 827-wide second level below a one-period 827 base.
Compensate UV and phase so one physical period advances half a texture interval;
verify derivatives, trilinear transitions and all PBR channels. Deeper levels can
still have fractional per-period extents: use necessary integer-grid resampling,
not recursive doubling. Storage must not grow with receiver length or sampler count.

This authorization permits necessary rounding/resampling and bounded two-unit storage
only. It does not itself permit deliberate boundary blending or unrelated mip-signal replacement;
the separate prototype-supported road rule above governs filtering of newly authored road repeats.
Neither rule permits arbitrary resolution reduction, omitted channels, full-span baking,
new period cuts or increased budgets. Original assets remain unchanged; changed derivatives
receive independent CIDs. All normal-frame, alpha, filter/aniso, every-mip, native-load,
informational owner measurements and complete package-size reporting remain mandatory. No global error threshold or
automatic quality acceptance is implied.

<a id="material-offline-source-atlas-repeat-materials"></a>

## Offline source-atlas repeat materials

```mermaid
flowchart TD
A[Establish eligible road content and source evidence] --> B[Prepare necessary unit once offline]
B --> C[Validate channels alpha normals seams and every mip]
C --> D[Assign independent identities to changed resources]
D --> E[Package complete finished native graph]
E --> F[Runtime copies and binds without baking]
F --> G[Verify native loading and report complete sizes]
```


Do not cut movable road or structural triangles, or add seam vertices, solely to reset a repeated
atlas coordinate. Where such new seams would otherwise be necessary, bake an independent tiling
material from original road content only for an eligible running surface. Structural domains use their native material and authored atlas mapping.

Retain existing native seams and necessary cuts at actual shape, motion and distinct material-domain
boundaries. Preserve selected-road shape, lane layout, original attributes and bone ownership.
Road eligibility still requires the prototype-supported actual type/domain gate; this rule does not
admit unrelated appearance categories. [Section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime) separately permits corresponding road replacement
with complete network-layer/worldspace semantics preserved. Non-road components retain their native
materials and authored mapping; this rule grants no structural texture derivative exception.

Establish original source identity/version, all applicable LODs, complete repeat bounds and physical
period from prototype evidence for extracted repeats. Authored road repeats follow
[the supported-road rule](material-spec.md#material-prototype-supported-road-surfaces-must-tile) instead. Preserve density,
orientation and phase across neighboring uses and independent sampling axes/layers. Retain physical
terminal domains without stretching road patterns. Non-road finite axes retain their own evidence.
A crop is not automatically a repeat unit. Do not force a common layer period or turn unrelated
finite structural content into repetition.
Bake each necessary content unit once, shared across uses rather than per triangle or sampler.

Validate all PBR channels and masks, alpha/cutout, normal encoding and tangent-frame semantics,
source resolution, filtering/aniso behavior, seams and every mip against the original sampling.
Record reconstruction/compression and per-layer error; existing tolerance requirements remain in
force. Mip-zero, interior-only or file-format checks do not establish equivalence. Failed filtering,
phase, native representation or budget checks remain unresolved; they do not authorize new cuts,
arbitrary crops, lower resolution, full-span baking or a global error-threshold increase.

Leave original atlas, Surface and dependency files unchanged. Derived Surface/texture/VT resources
receive independent identities, never the original source CID for changed bytes. Unchanged shared
dependencies and byte-identical owner copies retain their own CIDs. Package the complete finished
native resource graph once; runtime only copies/binds it, without baking or a continuing runtime controller. The authorized generated-program route below does not authorize runtime texture baking or an exception to this offline texture route.
Verify independent native loading and all affected LODs, and count the complete dependency graph
as an informational owner measurement and in complete package-size reporting. This rule specifies the required
route; it does not assert current feasibility, implementation or acceptance.


### Repeat-unit producer format and sampling




A native full-atlas Repeat sampler cannot express local repetition $a+w\operatorname{frac}\left(\frac{x}{P}\right)$ inside one atlas rectangle. The extracted true-unit format below is limited to eligible road content under the source-atlas requirements above.

Reaching human acceptance is sufficient for this task's completion criterion: visual quality,
actual opening/closing and cold-load observations may be performed by the user. Complete
preview, creation and persistence must still be available first. Missing required prepared
material keys prevent that readiness; they are not deferred visual checks.

Run the producer using [the isolated preparation procedure](../guides/preparing-repeat-materials.md#run-the-repeat-unit-producer).

The manifest uses `recipe: "BridgeBuilder/RepeatUnits/2"`, `style`, and `units`.
Each unit has the following fields:

- `id`: diagnostic semantic-unit name; not a pixel identity.
- `sourceCid`, `sourceDigest`: authoritative source Surface identity/version.
- `min`, `max`: measured two-component normalized source rectangle.
- `physicalSize`: measured two-component physical period for this evidence record.
  Different use frames remain in the bridge's existing mappings; they are not pixel keys.
- `evidence: { path, sha256 }`: reviewed prototype and periodic-boundary evidence.
- `descriptor: { path, sha256 }`: original native Default/Cutout Surface, VT or non-VT.
- `channels`: records `{ name, cid, sha256, path }` for complete authored native Texture
  payloads. BaseColor, Normal and Mask are required. Preserve authored Control and required
  Emissive channels. A verified transparent control may only replace an absent control;
  it must not replace an authored control map.
- `aliases`: equivalent existing road sampler keys, independently verified by the bridge
  agent. These are use records, never additional texture variants.

Paths are absolute or relative to the manifest. The producer hashes every source and evidence
file before use. Native Texture inputs must contain their complete authored mip pyramid;
an absent original authoring CID or a mip-zero VT extraction is not valid input. Search the
actual built-in Blob archives as well as VT archives before concluding an original Texture
is unavailable. For VT-only inputs, follow [source extraction](../guides/preparing-repeat-materials.md#extract-vt-only-sources).

The resulting `manifest.json` is directly accepted by `Prepare-RepeatUnits.ps1`. Channel `kind`
is `Texture` (default), `VTTexture`, or `VTSurface`; combined surfaces specify `stack` and `layer`.
The adapter recovers original square BC7 blocks from native tiles, the native tail and the
appropriate game's `MidMips*.cok` entries. It checks the first intermediate mip against the
independent trilinear tile copy. It does not regenerate mips or recompress BC7. Its full-source
Texture outputs and source reports are private offline inputs, not packaged materials. In
combined VT files, the tail offset is relative to the end of the 498-byte header. All intermediate
levels are individually hashed in `extraction.json`; large original MidMips caches stay in the game.

The producer samples each output level from the corresponding original source mip, retaining
color-space interpretation, instead of generating all levels from mip zero. Its default is native
RGBA8 Texture serialization and lossless file compression. A channel may explicitly request
`"encoding":"BC7"` after a source-specific quality and size check. This is lossy native encoding,
not a resolution reduction. The single-period sampling grid is rounded upward to a four-texel
block boundary without changing the source region or physical period. Each authored mip is
encoded independently at Best quality; partial last blocks replicate edge texels outside the
logical mip extent. Those block-only texels are not added to the texture's native sampling extent.
Preserve the healthy RGBA comparison, native-read every saved mip, and report encoded channel,
alpha-cutout and decoded normal errors before selecting an output. Do not blanket-convert channels
whose size or quality worsens. Sampler variants must still share the chosen unit payload.
Integral spans retain their dimensions, including 638 texels rather than 640. Fractional spans
use one semantic period on a grid rounded upward to the next whole texel. The source region and
physical period remain unchanged; the extra sampling point does not widen the pattern or round
its measured bounds. This necessary offline reconstruction has no lower base sampling density
than the source and avoids huge rational-period images. It is not a pixel-identical conversion:
filtering differences, including repeat seams, remain part of native and manual appearance checks.
Reports include original fractional spans, output dimensions and both density ratios. All output
levels sample their corresponding authored source mips, not a mip-zero-generated chain. Every
complete generated owner has an informational material measurement, and the complete deliverable must
have its size reported without a hard byte ceiling. Prepared-directory size is reported separately.
An evidenced composite unit may provide `bands`, each with `start`, `end`, `min`, `max` and
integer `repeatY`. Bands cover the horizontal unit interval continuously from zero to one;
their original proportions and source regions are retained. The output grid meets the highest
directional source sampling density of every band. Bands are part of the source semantic unit,
not receiver-dependent crops; they do not authorize arbitrary chart consolidation. Authored
Control data is sampled through the same mapping rather than replaced with transparent Control.

Pixels are keyed by source texture identity/content and the actual unit rectangle. Diagnostic
names, aliases, physical use frames, receiver geometry and descriptor settings are excluded.
Outputs are `Shared/<payloadCID>.Texture` plus CID sidecars. Source material fields and
keywords are preserved; VT binding is replaced with the extracted native Texture binding.
Template 1 remains DefaultCutout, not template 14 DefaultCutoutDoubleSided. The producer does
not infer a double-sided material requirement.

The optional `-ProductStore` retains verified conversion products outside the published output.
Identical source content, genuine region and conversion state reuse those bytes across aliases
and descriptor variants. A content mismatch fails verification rather than silently replacing
an existing product.

Each report's `key` is a **material binding key**, derived from the resulting Surface identity,
not a pure texture-unit identity. It selects `RepeatUnits/<key>/Repeat.Surface`. Opaque and
cutout descriptors may therefore have different binding keys while sharing identical texture
files. Do not rebake pixels for those descriptor differences.

`MovableRepeatUnits` contains per-style partial alias resolvers. Each bridge's own file
implements `static partial void <StyleId>(string samplerKey, ref string? unitKey)` and assigns
only validated aliases to the report binding key. `BridgePreparedMaterials.Repeat` uses that
mapping before the ordinary source path. Existing per-use UV frames remain in the actual
calling geometry path. A composite-band recipe cannot be aliased to one rectangle merely
because its main region matches.

<a id="material-no-full-road-pattern-expansion"></a>

## No full-road pattern expansion

Never rasterize a pattern along the complete road/span into generated texture pixels. This covers
repeating, finite, non-repeating and mixed appearances, all channels, masks, worldspace layers,
markings and every LOD. Splitting the same expansion across charts, strips, pages or VT tiles is
also prohibited. Failure to find a period, Clamp addressing or an unsupported conversion is not a
fallback permission. The GPU maximum texture size is not a material budget; 4096 is not a universal
permitted size either. Smaller full-span images still violate the rule.

Express length through geometry and supported source mapping, with immutable texture content.
Evidenced non-road or unsupported-input stretching retains original UVs without a new
length-dependent image; prototype-supported road surfaces tile even within finite terminals. A
necessary local non-repeating result must be bounded by the actual local content, not the receiver
length. Do not hide failure through downsampling, omitted layers, arbitrary repeated crops or
excessive subdivision. Existing geometry and topology constraints remain in force.

<a id="material-independent-material-layer-sampling"></a>

## Independent material-layer sampling

These exact layer-composition requirements govern retained/composed source layers.
[Section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime) requires complete corresponding native object road representation.
[Section 3](material-spec.md#material-3-tile-repeatable-materials-at-their-original-density)'s supported-road rule governs newly authored repeats and their periodic mip chains.
Neither permission authorizes unrelated material categories or structural changes.

Retained layers preserve their own coordinates, scale, phase, period, wrap and mip behavior;
eligible authored road repeats use their explicitly recorded new mapping and periodic mips. Do not force prototype road samples, selected-road inputs,
worldspace detail and blend masks to share one common period. Constant sampling is a valid
separate case. A finite mask does not force repeating layers into a finite full-span bake.

Within a layer, keep color/normal/mask/control correspondence and source channel-specific
transforms. These channels are not automatically independent layers. Preserve original blend
weights, normal frames and material parameters; blending separately lit meshes is not proof of
equivalent material blending. Keep marking geometry/layout separate from road-base pixels.

Apply the mapping and blend through a verified native, persistable rendering path. Metadata alone,
a shader keyword, a diagnostic shader or network-template support does not prove skinned-object
capability. Register the applicable [precompiled program](custom-shader-spec.md#custom-shader-table)
with the mod enabled at startup. Per-frame manager-dependent rebinding remains prohibited. An unresolved
native layer representation is incomplete work, not permission to flatten the road into pixels.

<a id="material-period-detection-error-tolerance"></a>

## Period-detection error tolerance

Replace the universal 0.01-source-pixel cumulative phase cutoff with measured per-layer tolerances.
No replacement numeric threshold is established yet. Derive it from source-coordinate precision,
local boundary error and cumulative drift over supported extents, covering relevant dimensions,
channels, mip/filter behavior and mask transitions. Do not increase it merely until a case passes
or use tolerance to invent repetition, change scale or reinterpret source mapping.

Diagnostics distinguish constant sampling, nonperiodic addressing, no bounded candidate and
phase rejection. Record source/layer/channel, frequency, wrap, candidate period, threshold and
measured errors. A rejected layer must not trigger full-road baking or invalidate another layer's
valid mapping. Preserve independently measured source quantization rather than forcing one ideal lattice.

<a id="material-4-persist-constant-reusable-materials-before-runtime"></a>

<a id="material-corresponding-native-road-materials-for-movable-objects"></a>

## Corresponding native road materials for movable objects



When an actual road appearance type is absent from the prototype domain, reuse a
compatible original material or replace the incompatible network material with the
corresponding native animated-object road material. This replacement is required
where it enables the movable road: asphalt remains asphalt, pathway/sidewalk paving
remains its evidenced paving category, and ballast remains ballast. Establish the
actual category from source texture identities and receiver coverage; a template
number, road name or a single supported layer is not a whole-receiver classification.
Unknown third-party sources without an evidenced corresponding material select the original-source
route under the noexcept routing rule above, never a generic asphalt fallback. Prototype-supported types still use prototype appearance.

An equivalent representation preserves required source layers, blends and dynamic projection.
When that cannot be expressed, use the authorized compatibility-output outcome above instead of
rejecting valid input. Select or map source channels by semantic property, retain original local
texture resolution, and diagnose omitted/blended/frozen behavior without claiming equivalence.
Preserve geometry, bones and all LODs. Owner-local persistence and mod-enabled cold loading follow the registration requirements below. No full-span baking or runtime animation/renderer synchronization is authorized. Source assets
remain unchanged; changed derivatives receive their own identity and complete dependencies.
Informational owner measurements, complete package-size reporting and other quality requirements remain required.

Native curve templates 16, 31 and 34 map to compatible object templates 0, 1 and 35.
Prepare their descriptors offline while retaining the exact VT header, original texture and
VT resource identities, property overrides and keywords. Resolve missing appearance scalars
from the measured source template. Do not decode, rebake or duplicate built-in texture payloads.

Store each source variant under `Lanes/<source-descriptor-SHA256>/` within every style.
Runtime selection must match the complete source bytes and the current resolved source-template
defaults; matching a CID or a resource name alone is insufficient. Compatible object materials
remain direct original references. Unknown custom sources retain their distinct appearance while
their conversion coverage is unfinished. This does not make runtime descriptor conversion compliant.

`tools/PrepareLanes` performs the conversion from installed archives and the extracted template
evidence in `NativeTemplates.json`; `--check` verifies all packaged variants without writing.
The variant key uses the complete source descriptor digest. The output CID additionally includes
the template-evidence digest, recipe `BridgeBuilder/SkinnedLane/1` and output bytes.

<a id="material-current-multilayer-compatibility-limit"></a>

## Current multilayer compatibility limit

The [inspected protocol limit](../archive/audits/material-implementation-records.md#investigated-layered-protocol-limit) is evidence, not a universal engine claim. Authorized programs must preserve independent sampling and mask blending with mod-enabled registration; no transform-tracking controller is permitted.



Compatibility materials remain usable approximations with diagnosed differences;
they are not a complete multilayer repair. Keeping texture dimensions or changing
one UV scale does not restore an omitted layer, its coordinate system or blend
weights. Verify those computations in the production and preview consumers of the
[layered program](custom-shader-spec.md#decal-and-layered-program-behavior).
Earlier shader experiments alone do not establish completion.
The loading limitation is bounded to the investigated current game interfaces, not every
possible future engine implementation.

<a id="material-dynamically-generated-and-independently-persisted-material-shaders-part-2"></a>
<a id="historical-program-identity-and-native-containers"></a>

## Native program graphs and registration

Read [native graphs, identity and registration](custom-shader-spec.md#native-program-graphs-stable-identity-and-registration) in the complete custom shader specification.

<a id="material-dynamically-generated-and-independently-persisted-material-shaders-part-4"></a>

## Decal and layered program behavior

Read [decal and layered behavior](custom-shader-spec.md#decal-and-layered-program-behavior) in the complete custom shader specification.

<a id="material-prototype-appearance-composition"></a>

## Prototype appearance composition

```mermaid
flowchart TD
A[Resolve measured supported appearance and domains] --> B{Identical native or descriptor-only result sufficient?}
B -->|Yes| C[Reuse or bind descriptor result]
B -->|No| D{Known constant inputs?}
D -->|Yes| E[Bind once-prepared eligible road result]
D -->|No| F[Apply only authorized bounded local conversion]
C --> G[Preserve unsupported neighboring types and complete dependencies]
E --> G
F --> G
```


First dispatch each appearance type/domain by the prototype's measured support and actual source
coverage. A no-match returns the original-source route without throwing. Realize that route by
compatible original reuse or an evidenced corresponding native object conversion above.
Do not extend prototype support to admit it into prototype composition. The existing
measured descriptor-only track conversion is a native representation rule, not this composition
entry condition; it preserves source pixels and appearance and must not become a general fallback.

Only supported types that must use prototype appearance enter the following plan:

1. Resolve the measured prototype appearance, source masks, required input layers and physical
   domains. Keep unsupported neighboring types on their corresponding compatible road materials.
2. Reuse an identical resolved native result where available, or use descriptor-only handling
   where sufficient without baking pixels.
3. Bind a once-prepared composite, evidenced original repeat or eligible authored road repeat
   for known constant inputs; all supported road paving tiles at source density without embedded markings.
4. Compose genuinely variable local content only where the supported-type combination needs it,
   subject to [section 3](material-spec.md#material-3-tile-repeatable-materials-at-their-original-density)'s prohibition on full-road rasterization.
5. If an actual selected third-party input required by that supported-type composition was
   unavailable before runtime, perform only the necessary bounded conversion. Unknown input
   alone does not admit an unsupported type into prototype composition or permit an unrelated replacement.

Known constant road resources and descriptor conversions must be prepared offline and packaged.
Runtime copies and binds them; no first-use bake, resampling or recompression. A missing prepared
key, incomplete library or deleted file is not an unknown-input exception. Do not convert an entire
known prototype at runtime. These exceptions do not authorize remaking non-road prototype materials.

Both runtime exceptions preserve [section 2](material-spec.md#material-2-preserve-source-resolution-and-pattern-scale)'s mapping-specific scale, original channels/resolution,
normal and blend semantics, all mips and native persistence. Record the actual source and why
reuse/descriptor conversion is insufficient. Share equivalent results within the current owner,
never through a cross-bridge generated-result cache. Preview and saved creation apply the same rules.

<a id="material-texture-content-and-sampling-parameters-must-be-separate"></a>

## Texture content and sampling parameters must be separate

Identify texture payloads by authoritative source content, format, channel semantics, color space,
normal encoding and mip data. Store per-use source region, UV transform, orientation, phase and
sampling separately. Different receivers, rotations, reflections, roads or LODs do not create new
texture identities. Keep native global sampler settings on the resource; metadata cannot grant
unsupported per-use sampler overrides.

Use one shared payload per identical source texture or necessary eligible prepared unit within each
style and each owner. Different source units may need distinct payloads, but each is converted once.
Do not resample per triangle/sampler, rebake to discover equal bytes, alias unequal data to one CID,
or pack duplicate baked images into a container and call that sharing. Built-in references require
no copied payload. Per-style and per-owner copies retain identical bytes/CIDs and are not rebakes.

<a id="material-native-resource-implementation"></a>

## Native resource implementation



Resolve the complete Surface/Texture/VTTexture/VTSurface/MidMips graph by verified identities.
Preserve ordered stacks, channel bindings, implicit Surface-to-MidMips membership and matching
preprocessed mip counts. Provenance texture IDs are not necessarily loadable payload references.
A mip-zero decoder cannot establish full-chain preservation. Do not force mip counts to zero to
hide inconsistent resources. Complete dependencies before registration/publication.

Each native Surface property read owns one data reference from the start of the read.
Release it on failed IO, cancellation and ordinary completion. A failed acquisition must
leave no cache entry that suppresses the next read. A cached material load needs its own
data reference because native object release also releases data. Keep each authored
composite's original data reference through VT binding and release it when ownership
transfers or generation unwinds. Preserve existing VT reservations under the
[Surface lease lifecycle](preview-spec.md#surface-lease-lifecycle). Never force-release a
reference held by a different consumer.

Publish a prepared database only after native registration succeeds. A callback can
fail after changing the registry. Keep a failed registration or removal out of use
until cleanup succeeds, and never dispose a database still reachable through the
global registry. Report acquisition and cleanup failures together when both occur.
If the native registry lock is occupied, keep the pending operation and report the
material as unavailable. Resume on the next request without creating a second
database or blocking generation. During final mod disposal, finish outstanding
operations on the main thread and log slow completion times.
An unavailable receiver Surface or template leaves that render prefab's native decal
layers intact and allows initialization of other prefabs to continue.

Retain native network context for non-road NetPieces; do not convert them merely because an object
mesh writer is shared. Validate any required road conversion in its actual procedural-bone and
vertex-layout path. Native VT allocation transforms describe the registered texture, not arbitrary
atlas-island views. Full-texture wrap, region-local wrap and triangle reflection are not interchangeable.
Do not modify global compression settings or use runtime patches to repair persisted sampling.

Prepared assets remain immutable and independent of generated owners. Resolve installed sources
relative to the loaded mod, never a developer directory or another generated bridge. Deleting a
bridge must not delete prepared sources. Follow [section 5](../contracts/material-contract.md#material-5-per-bridge-material-directory-and-mod-packaging) for packaging and source independence.

<a id="material-5-per-bridge-material-directory-and-mod-packaging-part-2"></a>

## Prepared material directory layout

Related requirements: [Material Contract](../contracts/material-contract.md#material-5-per-bridge-material-directory-and-mod-packaging).

The authoritative prepared-material directory is `assets/Materials/<BridgeStyleId>/` in the
repository. Each bridge style with actual prepared payloads must have its own directory, using its exact stable, unlocalized
catalogue ID, for example `Draw01`, `Draw03` or `Lift03`. Do not combine different bridge styles
into one flat material directory or use a generated bridge UUID as a source-directory name.
If a style has multiple source variants, keep those in distinct subdirectories within that style.

Do not create or retain empty material directories in the repository, build output, installation
or distributed mod package. Create a style or variant directory only when it contains actual
material/dependency payloads. Do not use `.gitkeep`, documentation or dummy files to preserve an
otherwise empty material directory. A style that only references built-in original materials
and has no prepared external payloads must have no material directory. If neither a style nor
the shared MidMips source has required payloads,
omit the packaged `~Materials/` root as well.

The distributed mod must carry these assets beside `BridgeBuilder.dll` under
`~Materials/<BridgeStyleId>/`, preserving relative paths for populated directories only.
The following examples specify paths, not directories that must exist without payloads:

```text
Repository                            Mod package
assets/Materials/Draw01/               ~Materials/Draw01/
assets/Materials/Draw03/               ~Materials/Draw03/
assets/Materials/Lift03/               ~Materials/Lift03/
```

Store each finished material with all required native texture payloads, mip/VT data, CID
sidecars and other non-built-in dependencies. Preserve native file extensions and reference
identities; the prepared-material directory layout must not require recomposing or rebaking
known constant materials at runtime. Results allowed by [section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime)'s bounded runtime exceptions
belong to the current generated bridge's native asset/dependency graph; do not write them into
the installed prepared-material source directory or share them with other generated bridges.
Except for the shared immutable MidMips source cache below, even when two styles use identical
resources, each style's prepared directory must contain its required non-built-in resources
rather than depending on another style's folder.
Variants within one style may reference a shared texture stored as
`Shared/<payloadCID>.Texture` with its CID sidecar, retaining the original CID for unchanged
resources or the prepared identity for a necessary conversion. Sampler variants of the same
texture or genuine unit must reference that single file under [section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime), not retain independently
baked texture copies.
Store one byte-identical shared payload per CID within that style. The same one-payload rule
applies within each generated bridge's dependency snapshot; different bridge owners still
retain independent byte-identical snapshots. Validate the complete variant dependency graph before native
registration; shared lookup must stay within the selected style, except for the explicit
shared native cache or reviewed road paint source below, and must not fall through to another style or generated bridge.
Sharing storage must not resample or rebake the texture.

<a id="material-shared-immutable-midmips-source-cache"></a>

## Shared immutable MidMips source cache



The retained historical paint package contains three byte-identical channels in
`~Materials/Shared/Paint/<cid>.Texture` and the native cache in
`assets/Materials/Shared/MidMips/<cacheCID>/TS512_MB3.MidMips` and its `.cid` sidecar,
shipped as `~Materials/Shared/MidMips/<cacheCID>/TS512_MB3.MidMips` beside the mod DLL.
The MidMips subtree contains only native cache dependencies. The Paint subtree contains only the
base color, flat normal and white mask referenced by the historical SkinnedPaint.Surface. This retained package is not the selected-road decal route and must not replace original decal artwork. Each
owner snapshots the exact dependencies of its Surface. Preserve native cache bytes, CID, tag-bearing filename,
texture stacks and primary/duplicate Surface CID membership. The style's complete dependency
graph may reference this common source; other per-style resource rules remain unchanged.

Treat the installed common cache as read-only. Before native registration, verify each
Surface's required cache membership and matching preprocessed mip count. Include these implicit
Surface-to-MidMips edges in dependency traversal and package validation. Missing membership or
inconsistent cache/texture levels must fail explicitly; do not force a zero mip count or rebuild
known prepared resources at runtime.

Each generated bridge copies only the cache dependencies required by its own graph into its
independent owner-local snapshot, retaining original bytes and CIDs under the persistence
contract's native MidMips filename exception. Do not copy the whole source catalogue, share
generated-owner files, or depend on the installed cache after persistence. Count those copies
in the informational generated-owner material measurement; count each common source file
once in the complete official SDK ZIP measurement. This source-storage exception
grants no additional runtime baking permission or cross-bridge generated-result caching.

<a id="material-prototype-owned-mechanism-wear-including-fixed-ends"></a>

## Prototype-owned mechanism wear, including fixed ends

The movable bridge mechanism includes its moving span and its stationary end caps.
Colored asphalt follows the same ordinary-asphalt and actual-vehicle-lane rules;
it neither blocks supported prototype wear nor grants a missing wear capability.
Generate wheel-track/wear appearance there only from the measured prototype's
WheelTrack road representation. Do not overlay selected-road deterioration on any
mechanism receiver, even when its bone is stationary or its substrate uses an
Original fallback. Prototype-provided wear remains in the road material and must
not be duplicated as a hashed-alpha object layer.

The external fixed elevated approaches are separate native network assets. Keep
their selected-road deterioration and original network rendering unchanged. Do not
mistake a stationary cap within the mechanism for such an approach, or delete wear
from external roads. Source line/rail artwork remains on the source-preserving decal
route; colored asphalt follows ordinary asphalt replacement without its color overlay. Classify deterioration by native shader
protocol identity, not road/material names or CIDs. No hard-alpha threshold,
texture erasure, or replacement white ribbon is a wear-noise repair.

<a id="material-stable-projected-coverage-and-preview-precision"></a>

## Stable projected coverage and preview precision

Preserve the source marking's actual initial alpha rule, including whether clipping
is enabled, its resolved cutoff when enabled, continuous blend factors, original
alpha samples and mip chain. A template's serialized cutoff default is not an
active threshold when its alpha-test feature is disabled. Do not substitute the
receiving object template's cutoff and describe it as the source cutoff.

For an actually alpha-tested source, resolve the source override or native template
default and retain that value through conversion, persistence and preview refresh.
For a continuously blended source, matching a numeric cutoff cannot reproduce the
source rule. Do not set an arbitrary epsilon, disable clipping on an opaque object
and expose its whole rectangle, or re-enable stochastic hashed testing as a supposed
source-equivalent repair. A native representation must also consume the real motion,
vertex and instance protocol; material identity alone is insufficient.

Inspect generated city rendering and preview independently. Place the isolated
preview stage at coordinates whose float32 spacing preserves the 0.001 m surface
clearance on absolute-coordinate paths. This does not prove a depth failure in
camera-relative paths. Preserve private scene/layer isolation and source resources.

<a id="material-projected-chart-coverage-across-mips"></a>

## Projected chart coverage across mips

Do not renormalize source alpha or its mip coverage to compensate for an incompatible
receiving cutoff. Such a change modifies the initial source rule even when mip zero,
texture dimensions and UV-to-metre density remain approximately unchanged. Cropping
and coverage counts are not proof of original alpha/blend equivalence. Preserve the
original source mip signals; a reported approximation must not be presented as a
repair satisfying the source-alpha requirement.

Historical defects and inspected protocol limitations are recorded in the [material audit](../archive/audits/material-implementation-records.md#native144-coverage-and-native-decal-capability). Preserve source alpha and native motion requirements; do not deploy a regression as a completed repair.

The inspected projection protocol is recorded in [native decal evidence](../archive/audits/material-implementation-records.md#static-decal-projection-protocol).

Use correctly oriented closed projection volumes, native receiver layers and source projection
frames. Preserve the source sampling transform when clipping motion domains. Validate clipped
volume boundaries separately, especially oblique seams; do not present an untested silhouette
clip as an exact shader-space clipping predicate.

<a id="repository-packaged-textures-belong-to-road-running-surfaces"></a>

## Packaged textures belong to road running surfaces

Related requirements: [Generation Contract](../contracts/generation-contract.md#repository-packaged-textures-belong-to-road-running-surfaces-part-2), [Constitution](../constitution.md#repository-packaged-textures-belong-to-road-running-surfaces-part-3).

See [Packaged textures belong to road running surfaces](material-spec.md#material-packaged-textures-belong-to-road-running-surfaces).

<a id="contract-index-specialist-contracts-part-2"></a>

## Material correspondence and source projection

This reading scope connects the following canonical requirements for movable material generation; it is not an audit finding or implementation-compliance claim.

- [Physical prototype-part correspondence](#material-physical-prototype-part-correspondence) and [road/non-road routing](#material-scope-and-authority-part-2) define independent receiver/type/domain matching and preserve distinct physical-part appearances.
- [Original non-road material retention](#material-non-road-materials-and-road-composition-are-separate) protects shared structural Surfaces; [corresponding native road materials](#material-corresponding-native-road-materials-for-movable-objects) governs unmatched road categories.
- [Non-throwing material interfaces](../contracts/material-contract.md#material-complete-material-processing-without-propagated-exceptions) and [open-ended source handling](#material-complete-material-processing-without-propagated-exceptions-part-2) govern failures and unknown sources.
- [Supported-road tiling](#material-prototype-supported-road-surfaces-must-tile), [embedded-marking removal](#material-remove-embedded-road-markings-at-every-lod), and [selected-road decals](#material-source-preserving-selected-road-decals) govern every LOD, stationary running cap and finite terminal.
- [Lane-aligned wheel tracks](#material-lane-aligned-wheel-track-appearance) and [mechanism wear](#material-prototype-owned-mechanism-wear-including-fixed-ends) govern source/background identity, measured centers and lane eligibility.
- [Source resolution and mapping](#material-2-preserve-source-resolution-and-pattern-scale), [no full-road pattern expansion](#material-no-full-road-pattern-expansion), and [source-atlas derivation](#material-offline-source-atlas-repeat-materials) govern quality and period cuts.
- [Authorized custom programs and attachment exceptions](../contracts/material-contract.md#material-dynamically-generated-and-independently-persisted-material-shaders-part-3) and [decal/layered behavior](#material-dynamically-generated-and-independently-persisted-material-shaders-part-4) retain the movable-program boundary and existing native attachment/BoneHistory exceptions; the [custom shader table](#custom-shader-table) owns the complete program scope.

<a id="documentation-index-current-requirements-part-2"></a>

## Material representation overview

Related requirements: [Documentation Contract](../contracts/documentation-contract.md#documentation-index-current-requirements), [Documentation-Material-Evidence](../archive/audits/documentation-material-evidence.md#documentation-index-current-requirements-part-3).

Current behavior follows [road routing](#material-scope-and-authority-part-2), [program registration](../contracts/material-contract.md#material-dynamically-generated-and-independently-persisted-material-shaders) and [size reporting](../contracts/material-contract.md#material-5-per-bridge-material-directory-and-mod-packaging). The [former overview](../archive/audits/material-implementation-records.md#former-representation-overview) is historical; its mod-independent loading premise is superseded by the current mod-enabled requirement.




Compatibility scope, release provenance and current-format consumption follow the
[constitution](../constitution.md#backward-and-cross-environment-compatibility).

<a id="material-verification-requirements"></a>

## Verifying material output



Compare the actual original and generated material assignments by part, road/structure role,
LOD and axis. Do not certify the entire output from one preview, a material name, a reused
texture count or an eligibility flag. Required evidence includes:

1. **Non-road reuse and necessary native conversion:** apply [consumer and instance-palette acceptance](#native-material-consumers-and-instance-palette-preservation) to any native-template conversion; otherwise preserve original Surface identities, templates, parameters, textures and complete
   dependencies under [non-road retention](#material-non-road-materials-and-road-composition-are-separate).
   Structural repeat derivatives are prohibited. Record
   byte-identical external ownership copies separately from conversions. Confirm changing road
   composition leaves structural bindings and source assets unchanged.
2. **Road dispatch and composition:** verify the complete non-throwing pipeline and Original for unknown types,
   unmatched regions and mixed coverage; test deck and network-head branches separately at every LOD.
   Verify receiver classification and target-part correspondence independently, with same-type/different-part
   negative controls, external no-match approaches and actual visible bindings. Do not certify grating
   from a name or resource identity without full PBR/alpha evidence.
   Include each replaced component's top, edges/curbs, sidewalls, bevels and caps; test distinct
   sidewalk/median/approach counterparts and unmatched edges instead of accepting top-only coverage.
   Verify one common elevated context shared by geometry and materials, no alternative-level
   enumeration/fallback or downstream reselection, and all physical contributions retained.
   Missing material matches still select Original within that context.
   Exercise previously unseen valid source identities without adding a whitelist, including
   mixed receivers and layered/worldspace sources. Inject missing payloads, corrupt descriptors
   and native operation failures at each stage; verify explicit failure results, ERROR context,
   cleanup and zero propagated exceptions or false-success results.
   Distinguish routing no-match from resource/realization failure. Prove support per prototype/type/domain; unsupported types
   use compatible originals or [section 4](material-spec.md#material-4-persist-constant-reusable-materials-before-runtime)'s corresponding native object road replacement, never an
   invented prototype support flag. Verify complete layer/projection preservation on original-source domains. For supported types, record source layers,
   prototype/selected-input roles, masks, source frames,
   separate markings and whether the result uses direct binding, descriptor conversion,
   precomposition or bounded runtime composition. Do not label complete selected-road appearance
   preservation as a universal requirement. Verify the specified composite rather than a substitute.
3. **Mapping and road cleanliness:** prototype-supported road appearances tile at original
   resolution/physical density in every LOD; no width/length-dependent stretching, including caps.
   Verify complete projection Jacobians, actual uploaded UVs, shared phase/PBR across domains of the same evidenced prototype appearance, and independent layers. Non-road and unsupported-input mappings retain their own
   evidenced modes, including finite/stretch axes. Audit removal of embedded markings in all road
   domains/channels/mips while preserving independent selected-road paint. Verify complete wear
   source, matched background, measured visual-center lane alignment and fixed physical wear width.
4. **Layers and filtering:** test independent periods, finite/constant masks, differing resolutions,
   blend transitions, normals, alpha/cutout, source edges and all mip levels. Record unresolved
   per-layer tolerance validation; mip-zero/interior-only checks are insufficient.
   Verify semantic part ownership across independently selected native render-group LODs.
   Identical material payloads at near/middle levels do not rule out a missing-part window
   when the far version moves to another renderer; follow the movable contract's
   [material-batch rules](movable-spec.md#movable-material-selection-projection-and-render-batches).
5. **No span rasterization:** compare different bridge lengths and verify that base-pattern pixel
   storage does not expand with the receiver, even across multiple resources. Rejected period
   tests must not enter a full-road bake. Record every necessary local raster's content extent,
   dimensions and reason; hardware limits or small pages are not acceptance evidence.
6. **Reuse and lifetime:** known resources are prepared once offline; identical sampling uses share
   payloads. All preview/create/regenerate/export paths use the same representations. Verify cold
   loading with Bridge Builder enabled, complete current-owner dependency closure, and independence
   from other generated bridges or deleted sources. Preserve healthy existing assets.
7. **Size reporting:** report prepared bytes and the complete persisted owner
   material graph separately, with no per-owner ceiling. Report the actual official SDK package without a hard byte ceiling. List built-in references separately. Mark missing owner measurements unavailable. Keep the
   general contract's whole-Prefab measurement separate and reject empty material directories.

Record generation, decoding, composition, readback, VT/mip writing and persistence timing without
double counting. Native file checks and code review do not establish game appearance, animation,
traffic or performance acceptance. Human near/far, motion and cold-load checks remain explicit.
Changing this specification does not change installed code or certify current generators.

Preview acceptance additionally requires the actual ordinary MeshRenderer path,
including its complete Surface defaults and overrides, property block, open-pose
bone buffer, nonzero stage/world transform, and selected non-DOTS variants. A
successful identity-transform GBuffer or BRG test is not evidence that this path
renders correctly. Compare the shaded camera image with the separately rendered
Forward coverage image before attributing a missing preview region to geometry or
material selection. Coverage must not erase a correctly shaded opaque receiver.

For an otherwise unreproduced preview defect,
`ModsData/BridgeBuilder/PreviewMaterialCapture.request` arms a single matching preview.
An empty or whitespace-only file selects a draw whose shader name starts with `BridgeBuilder/`.
Otherwise, the trimmed text selects a case-insensitive substring of a draw's source name,
including native fixed geometry. Unrelated previews leave the request pending.
[`BridgePreviewMaterialCapture.Begin`](../../src/BridgeBuilder/Runtime/Preview/BridgePreviewMaterialCapture.cs)
moves the matched request to `ModsData/BridgeBuilder/PreviewMaterialCaptures/<id>/request.txt`
and records the preview identity in `request-identity.txt`.
After the already submitted frame completes, record its linear
HDR shaded image, separate coverage image, raw mesh streams and indices, actual
private material properties/keywords, Surface/VT identities, property blocks,
camera/draw transforms and open-pose matrices. Diagnostic failure is isolated from
normal preview completion. The capture is not a generated-asset dependency or a
claim that rendering has been repaired; it must not modify saved owners or sources.

When testing an adapter, observe its actual interpolated normal and tangent as
well as final color: a packed tangent interpreted as a tiny ordinary floating-point
vector can normalize to a non-finite direction even when positions, UVs and the
normal appear correct. An albedo-only or hash comparison that accepts non-finite
lighting channels does not establish a valid rendered material.

The decal adapter transports the projection frame through the same current bone
matrix as its volume vertices. The fragment stage receives the resulting object
and inverse-object matrices; it retains the inspected native DBuffer depth
reconstruction, receiver clipping, texture sampling, PBR channel operations,
continuous alpha and distance fade. It does not use a previous-pose attachment or
replace source blending with a cutoff. The source projection frame is vertex data,
so independent volumes can share the mechanism's current bone range.

The mixed mechanism RenderPrefab must not acquire `DecalProperties`: that component
classifies the whole render resource. Its decal Surface instead supplies the
`DBufferMesh` pass, enabled pass state, projection properties and an opaque-range
queue. Native HDRP selects that pass through its renderer list. Do not add ordinary
ShadowCaster, DepthOnly or GBuffer writes to the decal volume. Actual mixed native
batch drawing remains a separate integration check.
Preview depth configuration identifies projection materials by their enabled
`DBufferMesh` pass as well as native decal components. Mixed mechanism meshes
have no whole-render decal component; their projection Surface must still retain
its source depth/write state during initial material creation and refresh.
Capture the original lane mesh's native distance grade with its source snapshot.
The mixed render does not receive the decal-only native material-property block;
its Surface must carry the captured `CalculateDistanceFactor` value. That grade is
not the bridge's zero-based LOD array index. Include the factor in material grouping
so sources with different distance semantics cannot accidentally share a Surface.

Every pass and variant must declare one consistent `UnityPerMaterial` layout in both
the common parameter table and every referenced serialized parameter record. Append
bone parameters after the complete source block, without overlapping source fields.
The second integer in a parameter record is not a fixed record-kind discriminator;
filtering records by a few observed values can leave DOTS variants with stale sizes.
Verification must include a real Unity `BatchRendererGroup` submission: an immediate
non-DOTS draw can succeed while the native batch rejects an inconsistent material block.
Preserve source fragment offsets and verify the resulting source-texture draw, not
only compilation or material property readback.
DOTS variants retain their native DOTS program headers and keyword identity.
When current-bone vertex varyings replace all fragment `UnityPerDraw` consumers,
remove that obsolete fragment declaration and binding from the DOTS parameter
record. Renaming a buffer containing built-in fields is not a valid substitute:
Unity enforces the built-in buffer protocol during native batch submission.

For a reported missing appearance, first map the saved RenderPrefab's ordered
Surface references to the actual Geometry submeshes and their receiver domains.
Separate Original, prepared prototype, and decal coverage: a road can use all
three in one render group. A complete dependency graph or a logged texture binding
does not prove the final pixel result. Compare the actual source coordinates,
material defaults/overrides, packed attributes, and native instance inputs in the
selected pixel variant. Do not add unused UV channels or change a serialized
receiver-mask default when the native batch supplies the correct instance value.
Validate unmatched curbs/medians separately from prototype carriageways, and
validate decal projection over both receiver types at every LOD.
