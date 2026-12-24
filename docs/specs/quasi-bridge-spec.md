# Quasi-bridge specification

This specification and the [quasi-bridge contract](../contracts/quasi-bridge-contract.md)
supplement the [generation requirements](../contracts/reading-map.md#bridge-generation-contract).
They define required behavior. Inclusion here makes no claim of implementation or acceptance.

## Scope and variants

Only native networks with a `Game.Prefabs.Bridge` component in these families are in scope.

| Family | Included uses |
| --- | --- |
| Quay | Ordinary road, pedestrian and bicycle quays in three wall patterns |
| Pier | Leisure, ferry, fishing and oil piers |
| Dam | Hydroelectric dams with a transport deck |

Embankments, retaining walls and breakwaters have no separate generator or catalogue entry.
Leave existing road upgrades intact. Preserve terrain and wall behavior wherever the selected
prototype requires it. A build style such as `Raised` alone cannot identify a family.

Group sizes of the same structure and function under one stable style ID. Keep each variant's
dimensions, geometry, placement rules, transport modes and required sources distinct. Preserve
separate service roles even when two variants look alike. Use the
[native inventory](../archive/audits/native-bridge-length-handling-audit.md) within its recorded
scope. Establish applicability against the target game build before relying on a source.

## Catalogue and request identity

Follow the [UI entry restriction](ui-spec.md#new-style-integration). Use the existing
style cards and six-field recipe. Preview, appearance, settings export and both
creation actions use the same plain style ID. Do not expose a variant picker or
encode a native name in the ID.

| Card | Stable ID | Eligible native sources |
| --- | --- | --- |
| Concrete block quay | `Quay` | Ordinary Quay series 01 |
| Shallow rib quay | `QuayShallow` | Ordinary Quay series 02, with the provider checked per size |
| Deep rib quay | `QuayDeep` | Ordinary Quay series 03, requiring Bridges and Ports |
| Leisure pier 01 | `Pier` | Base-game LeisurePier01 sizes |
| Leisure piers 02 through 04 | `LeisurePier02`, `LeisurePier03`, `LeisurePier04` | One card per matching series, all three sizes |
| Ferry, fishing and oil piers | `FerryPier`, `FishingPier`, `OilPier` | One card per matching service, retaining its own host and waterway |
| Hydroelectric dam | `Dam` | Native hydroelectric network |

Use three independent families in the existing category filter, `Quay`, `Pier` and
`Dam`. Group sizes within each card. Never show a second variant selector.
Name all ten Pier and Quay cards in every shipped language from the game's visible
labels in Game and BridgesAndPorts. Use Assets.NAME for leisure piers and the
pattern-bearing pedestrian quays, and Assets.UPGRADE_NAME for ferry, fishing and oil.
Omit size and road qualifiers shared across grouped variants. Keep material, support
and wall pattern distinctions, including shallow/deep where a translation merges them.
In Simplified Chinese, put the pattern before 埠头 and omit the separator and 样式 suffix.
Use corresponding nouns in category filters. Never expose prefab names or series numbers
as labels. Keep user names, export identifiers and stored style keys unchanged.

Keep the original `Pier` ID for the base series. Existing saved assets retain their
bound graphs. Hide DLC-only cards without Bridges and Ports. Reject unavailable
styles without switching to another service. Within a card, filter by availability
and deck mode, prefer the matching road classification and then the closest native
transport width. Break ties in catalogue order. Never compare sizes across cards.

Establish the complete dependency set offline, including conditional pieces, auxiliary networks,
service buildings, effects, materials and lower levels. Register the reviewed ordered source array
per style. Base-game-only styles use an empty array. Show only the direct source when present
and require every declared source to be active. Never merge variants in a way that hides a
required provider or imposes unrelated DLC on a base-game style. Keep generated assets out of
prototype discovery. Optional Road Builder integration must remain optional.

Apply the [style registration rules](generation-spec.md#generation-22-new-bridge-styles-require-immediate-ui-synchronization-generator-routing-and-multilingual-names)
to direct and queued operations. Missing prerequisites prevent dependent loads. An available
registered style remains selectable during development. Dispatch its actual route and report a
missing generator explicitly. Do not add eligibility tests based on estimated fit, width or
structural complexity.

## Transport layout and side ownership

Resolve the [elevated branch](generation-spec.md#generation-select-one-road-level-branch-before-generation)
once per selected transport network before measurement or cloning. Keep the native source,
direction, edge and node conditions, upgrades and physical section contributions together.
Use that context for deck width, transitions, lane connections, materials, preview and every LOD.
An unavailable elevated branch follows the generation failure path. Never switch to a ground
branch or patch flags after sampling.

The branch supplies transport data. The structural prototype still determines how a quay meets
the bank, how a pier terminates and how a dam contacts terrain. Do not turn the output into an
ordinary elevated viaduct or force elevated placement on a shoreline network.

Apply [sidewalk adaptation](generation-spec.md#generation-25-adapt-sidewalk-dependent-components-to-the-actual-elevated-road)
independently on each side. Only `Sidewalk` sections qualify. Preserve actual widths and offsets
with no sidewalks, one sidewalk or unequal sidewalks. Adapt embedded pavement and inner railings
on quay edges, pier end platforms and dam approaches. Retain unrelated safety barriers, walls,
structural bases and service access. A curb or a pier's own pedestrian surface cannot establish
a selected-road sidewalk.

## Component responsibilities

Reconstruct the complete functional graph from measured, immutable authoring data under
[source independence](../contracts/generation-contract.md#generation-hardcoding-and-source-independence-are-retained).
Do not clone the authoring network at runtime. Preserve permitted unchanged native references
and apply the existing snapshot rules to external dependencies.

| Input | Required behavior |
| --- | --- |
| Structural prototype | Preserve build style, placement flags, segment ranges and counts, fixed indices, piece conditions, terrain, service relationships, native costs and unlocks. |
| Selected transport network | Use the selected layout, lanes, paths, tracks, markings, surfaces and supported upgrades in the selected elevated branch. Preserve connections through endpoints and transitions. |
| Shared interfaces | Reconcile utility links, stops, pedestrian access, attachments and service lanes by native role. Retain required connections exactly once. Never overwrite the whole structural component set with a road component set. |
| Generated output | Assign independent asset identities. Recompute derived positions, bounds, counts and resource references affected by the change. Retain identity for unchanged native dependencies. |

Use the same variant and ordered source requirements for selection, preview, creation and export.
Apply the [content availability rules](cross-environment-spec.md) to queued requests and after
asynchronous preparation. Missing content must leave unrelated styles and healthy saved owners intact.

## Geometry and native behavior

Identify sides, endpoints, fixed parts and spanning members from the authored geometry and native
placement rules. Apply the [general geometry rules](generation-spec.md) in the measured local frame.
Preserve asymmetric offsets and the physical dimensions of fixed parts. A change in deck width
cannot justify uniform scaling of the entire structure. Carry each physical part's mapping through
attachments, terrain interfaces and [every LOD](lod-spec.md). Preserve original non-road materials
and apply the [material specification](material-spec.md) to the selected running surface.

### Dimensions and derived parts

Apply the [width allowance](generation-spec.md#generation-14-preserve-each-archetypes-width-allowance)
using identical structural and transport boundaries in the source and output. Preserve the
difference between complete structure span and complete deck span. Measure each as $\mathrm{maxX}-\mathrm{minX}$.
Record both boundaries independently so a shifted quay wall or displaced dam face cannot pass
on total width alone. Never double a one-sided offset or apply a complete-span change to each side.

Use [authored part mappings](generation-spec.md#generation-crossing-side-and-centre-touching-parts)
for spanning, side and centre-touching members. Translate fixed sections as units and adapt
spanning geometry according to measured membership. Preserve authored longitudinal spacing,
fixed indices, anchors, rotation, conditions, probabilities and parent mesh bindings. Distinguish
a repeating pier support from a fixed end or spillway. Keep derived geometry private. Preserve
non-road faces and remove superseded deck fragments without cutting away structural surfaces.

Use [embedded numerical data](generation-spec.md#generation-numeric-storage-in-embedded-typed-arrays)
and [shared affine execution](generation-spec.md#generation-cpu-affine-geometry-execution).
Load parameters on demand for the request and release them on every exit. Keep identification
and corrections offline. No runtime prototype Boolean operations, coordinate guesses or
style-specific correction tables are permitted. Keep native API work on the required thread.

### Placement, lighting and pricing

Preserve [default land and water heights](generation-spec.md#generation-preserve-default-bridge-placement-height),
including `Bridge.m_ElevationOnWater`. A change to deck-to-structure alignment grants no change
to automatic placement height. Apply the [structural water rule](generation-spec.md#generation-structural-parts-must-not-block-placement-in-water)
to walls, supports and ends. Structural contact alone must not cause an `InWater` blocker.
Retain native transport restrictions, shoreline and host requirements, collision identity and
shipping clearance. Do not remove parts, suppress validation or falsify render bounds. Keep
the authored network height range distinct from actual mesh bounds.

Preserve [lighting behavior](generation-spec.md#generation-15-bridge-lighting-is-copied-from-the-archetype-as-behavior)
through nested attachments, including activation, effect references, intensity, range and culling.
Rebind references to derived parents. Retain unchanged native effects and their conditions.
Apply [native pricing](generation-spec.md#generation-16-preserve-native-construction-and-upkeep-pricing)
to every selected piece, auxiliary network and facility. Leave construction, elevation and
upkeep calculations to the game without compensating totals or price-only copies.

### Materials and render levels

For fixed networks retain the selected native running surfaces and markings. Keep quay walls,
pier supports and dam faces on their corresponding non-road materials. Preserve UV projection,
mapping mode, density, channels, alpha and mips at every level. Use the material contract's
Original route for valid unmatched sources. Preserve actual resource failures. Do not apply
movable paint conversions or mechanism-specific LOD exceptions to stationary parts.

Follow [mesh complexity](generation-spec.md#generation-prototype-referenced-mesh-complexity)
and [native LOD selection](lod-spec.md#native-selection-and-source-preservation) per renderer.
Keep authored order, bias, shadow bias and part coverage. Preserve legal root-only assets.
Resolve declared slots at their original indices and rebind owned meshes as a complete chain.
Never fill a missing slot with another level or publish a partial chain. Derive geometry and
bounds from the same final buffers in preview and creation. Check actual native transitions
with the selected deck without compensating bias or changing global graphics settings.

### Quay

The [native wall inventory](../archive/bridge-styles/Quay/implementation.md) distinguishes
five concrete block, five shallow rib and four deep rib networks. `HarborQuay01`
belongs to a separate port network with a crane condition. Exclude it from the
three ordinary wall cards. Its suffix does not imply a concrete block wall.

For previews only, raise both sides of the course without a low
transition. Preserve the authored depth of asymmetric walls on the preview draw copy
by clearing LowerBottomToTerrain there. Preserve both native side rules on disk. When a bridge uses the native default segment length, resolve the network's
maximum edge length from the selected source or the registered saved asset before
constructing spans for a quay. Keep the placement length unchanged.

Preserve the relationship between land, wall and water when placement direction changes.
Keep the wall aligned with its terrain boundary and the deck connected to adjoining networks.
Exercise straight runs, supported curves, endpoints, junctions and upgrades on both orientations.
Check pedestrian and cycle continuity where present, utility continuity and harbor access where
required. Compare terrain cuts, exposed edges and shoreline transitions with the native control.

### Pier

Use the selected road or track in elevated mode for **every pier**. Only an
explicit developer request may change its cross-section. Otherwise preserve
the full elevated section array, widths, orientation, conditions, node states
and lanes, including narrow paths, asymmetric roads and tracks.

All 15 pier variants have developer approval to add the two native side
sections. Filter the elevated road clone first, then wrap its sections in
their original order with the left side inverted and the right side normal.
Preserve the native widths and transition rules. Exclude all visible transport and side sections at DeadEnd.
Retain existing section restrictions. Only the native head supplies the terminal
top surface. Keep the hidden functional service slots at non-abrupt dead ends.
Do not modify either source prefab or add transport pavement or median bands.

Use the prototype fence or raised curb on spans, bends and intermediate nodes.
Remove the elevated road railing even at DeadEnd. The native head owns
the terminal fence or curb. Preserve separate road transition pieces.
Hide the selected road Bottom layer and omit duplicate service bottoms.
LeisurePier04 uses its continuous slopes without a separate bottom or pillars.
Use Pier01Bottom for leisure 01 and fishing, and Pier02Bottom for leisure
02, leisure 03, ferry and oil. Pack equal strips on each side of the service
origin across the transport width. Keep the head in charge at DeadEnd. Measure the resulting main network
before fitting the head, supports and service attachments. Keep both side
widths in this measurement exactly once. Use zero-width overhead sections
only for service layers and keep buried utilities separate.

Seat the pier assembly at the lower of the two outer elevated surface
heights, including the selected pieces' vertical offsets. Use one datum for
the continuous sides, rigid heads, supports, service fittings and berths.
Keep waterway and underground routing independent. On 04 retain the full
native side profile, including its vertical foot, in the main network.
Remove MatchPieceVertices from private elevated side pieces only. The
selected road owns the three non-median vertex matches per side. Extra
matches from the sides can displace different anchors on opposite halves
of a bend. Overhead pier pieces do not consume these matches.

Use the [per-style preview courses](preview-spec.md#per-style-preview-courses) in both
creation and management. Leisure, ferry, fishing and oil piers use four 64 m edges (256 m).
Ferry and fishing berths occur at the edge centres, 32, 96, 160 and 224 m per side.
Where berth spacing exceeds one edge, fit whole spacing intervals symmetrically about
the course centre. One full 200 m oil berth interval fits per side, centred at 128 m. Keep shared node supports unique.
Preserve the native 10,000 m service pier parameter,
the default length on leisure piers and the selected road or track's placement limits.

Fit node and edge-middle supports to the same width in preview and construction.
Align the outermost support faces to the elevated deck edges. Subtract the
assembly's largest lateral extent from half the deck width. Use that displacement
for each side of a spanning support or as the spacing from centre for paired
posts. Select a smaller native assembly before contraction would cross a brace.
Measure the lateral displacement from the full native structure width, including
both edges. Use 9.8 m for ferry, 10 m for fishing and 11 m for oil. Keep at least
the native service footprint on narrower decks so opposite fittings cannot cross.
Fit ferry and fishing heads to the packed sides independently of this minimum.
Keep oil head sockets aligned with the service pipes.
Keep the transport width unchanged. Hide duplicate pavement surfaces over the deck.
Extend crossbeams and carry shafts and footings together
at both authored detail levels. Keep centred posts rigid and move paired posts
as units.

For LeisurePier04 place the original Side01 (2 m each for Small and Medium)
or Side02 (3 m each for Large) at zero offset, left inverted and right normal.
Use the native DeadEnd exclusion and preserve the original piece requirements,
including fences and transitions. The prototype defaults to Raised. Keep the
selected road in Elevated mode and let the side sections select their elevated
pieces. The total width is the selected elevated width plus both sides.
Use no auxiliary network or pillars. Place the native dead-end head at its
authored 5 m height. Translate each half by sign(x) times half the difference
between the measured width after adding sides and the prototype full width
(7, 11 or 15 m). Pass the modified road and this measured width to the generator. Do not scale the profile or add end plates.

For the ferry pier mirror the same private pavement section on both sides
of one centreline median. Retain its native lamp and lifebuoy placement rules.
Only the median carries the bench pair and bin. Keep both bench centres at
$x=0$ and preserve the original spacing, orientation and bin offset. Use the
same layout for preview and creation without adding transport sections.

For oil piers retain mirrored pipe runs and their intersection conditions.
Bake the bundle centre and the local centring correction into the vertices
and bounds of each detail level before mirroring. Keep both section origins
centred. Restore the native dead-end mask so the head supplies the terminal pipes.
The four axes lie 3.4, 2.6, 1.8 and 1.0 m inside each structure edge. Match the
berth elbows and end sockets. Keep the service lane on the private service strip. In deck coordinates
move each berth half by sign(x) times half the change from 11 m.
Extend the oil tank shell, roof and base rails together. Keep the left
wall with the roof sockets and move the entire right wall with its four
inlet collars and the right pipe rack. Preserve the native pipe lengths
and penetration at the wall. Keep the central outlet
and deck opening fixed. Apply this once across object and mesh
transforms at all detail levels. Leave the underground resource connection centred.
Service upgrades need native upgrade name and description keys in live and saved
locales. Let the native upgrade menu show each registered pier asset separately,
including assets with identical display names and deck IDs.

Distinguish the shore connection from the outer end. Preserve end caps, support spacing, deck
access, attachment orientation and native length rules. Retain leisure access and the prototype's
actual services. For functional piers, preserve the applicable host, service upgrade, auxiliary
networks, stops, routes and transfer points. Respect native host placement requirements.

Verify ferry boarding and alighting, fishing activity and associated transfers, or oil handling
and transport according to the corresponding native role. Use a functioning native control with
the same service prerequisites. A visible pier or a connected road alone cannot establish service.

### Dam

Use the native Electricity asset category and Electricity service. Preserve the
`HydroelectricPowerPlantNode` requirement in the network's unlock snapshot.
The [native tooltip owner](../archive/bridge-styles/Dam/native-source.md) is the
power plant at the start of the course. Give each new permanent dam its own
`<owner>_PowerPlant` building, retaining its simulation components and placement.
Clone the course-end extension as `<owner>_PowerPlant_End` and replace its
`ServiceUpgrade.m_Buildings` array with the single private plant. Persist both
in the same Prefab batch as the dam. Reject a mismatched source pair before saving.
Never mix a private host with the shared extension.

The course-end extension is installed by the network. Remove any inherited
`UIObject` from its private clone before registration and persistence. Keep
`ServiceUpgrade` and its host reference intact. The mandatory endpoint must
not appear in either the selected building's upgrade list or the upgrade menu.
Do not change the donor, the plant or unrelated extensions.

Use the player's display name and
the standard localized `BridgeAssetDescription` for the network and plant. Keep both titles
synchronized on rename and leave the shared game's power plant and its keys alone.

Preserve upstream and downstream orientation, `Bridge.m_WaterFlow`, fixed and variable segments,
end sections, spillway selection and terrain contact. Preserve the distinction between default
length entries and fixed lengths. Maintain crest continuity when replacing the transport deck.

Restrict the road terrain sides to the native dam states (Intersection, DeadEnd
or Front). Keep continuous side skirts out of the intake and spillway openings.
Translate the control and electrical banks to opposite sides by half the width
difference in course space at every LOD. Preserve the relative positions of
attachments, service connections, gates and discharge structures. Share the
displacement at adjoining spillway seams. See the [dam measurements](../archive/bridge-styles/Dam/native-source.md#course-sides-and-plant-clearances).

Retain the native power plant and end extension relationships through `NetSubObjects`, including
attachment transforms, power connections and native placement semantics. Preserve the flow flags,
composition roles and subnet relationships consumed by native water-power systems. Let the game
establish instance links and calculate production. Do not inject production values or store
mod-owned links in city entities.

Independently verify water retention and downstream response, plant initialization, generation
under suitable flow and head, grid delivery under load and crest traffic. Compare with a working
native dam under comparable terrain, water and grid conditions. Record water conditions and
simulation time. A capacity estimate or production reading alone cannot establish water retention.

## Preview, persistence and recovery

Use the [preview requirements](../contracts/reading-map.md#bridge-preview-specification)
for creation and management. Frame the complete assembly, including approaches, terminal
structures, visible host attachments and the selected deck. Preserve the native endpoint roles
without inventing a second approach at a pier head. Retire superseded preview resources without
publishing temporary objects or leaking errors into the next request.

Apply the [persistence rules](../contracts/reading-map.md#bridge-asset-persistence) to the entire
dependency graph. Reserve an independent UUID for each new asset. Preserve unchanged native
references and store required external snapshots with their original CIDs inside each owner.
Deduplicate only within that owner. Include required dependencies in export and exclude preview
resources and offline evidence. Keep service relationships in native placement data and all
mod-owned state outside city saves.

Normal consumers read the current format. Route published-format recovery through
[self-check](../contracts/reading-map.md#bridge-self-check-contract). Preserve healthy independent
snapshots when an original authoring source is absent. Apply [deletion rules](../contracts/reading-map.md#bridge-deletion)
to single and bulk removal, including pending requests, stale readers and interrupted cleanup.
Removing a pier must leave the shared native host asset and other owners intact.

## Acceptance

| Case | Required comparison |
| --- | --- |
| Native dimensions and original layout | Normalize and diff complete native and generated Prefabs. Explain every functional difference, including omitted components, defaults and references. |
| Width audit | Compare the matching native source with a newly created player sample under the full section 14 procedure. Record both sides and the prescribed binary32 decision. A missing sample leaves the audit pending. |
| Layout and water | Exercise directional upgrades, absent and asymmetric sidewalks, default heights and both ends. Distinguish structural contact from valid transport, host and navigation constraints. |
| Effects and economy | Compare active and inactive lighting, parent attachment positions, native unlocks and itemized fee inputs under equivalent conditions. |
| Equal-width replacement | Isolate transport changes. Verify lane and service connectivity, placement and structural alignment. |
| Wider and narrower decks where applicable | Inspect both sides, ends, transitions, attachments, materials and all LODs. Exercise applicable fixed and variable lengths. |
| Preview and placement | Compare the same style, variant, layout and upgrades. Inspect near and far in game. Preview must leave no persistent assets or live services. |
| Lifecycle | Check creation, export, native placement, supported upgrades, save and user-performed cold load. Recheck service behavior and stable references. Remove one owner and verify an independent owner and the original remain usable. |
| Ownership and failure | Cancel and replace previews, exercise a missing declared resource and a real isolated file denial, and check cleanup, warning classification and preservation of committed assets. |
| Regression | Exercise existing bridges sharing changed code, localized controls, missing sources and restored availability. |

Record evidence per style, variant, game build and transport input. Distinguish unavailable
prerequisites from observed failures. Keep comparison assertions in offline tests. Pending human
checks remain explicit and do not block independent implementation work.
