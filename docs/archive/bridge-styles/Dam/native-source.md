# Dam source and geometry audit

## Scope

Inspected the installed Windows Steam game 1.7.0f1 against the local game assembly
SHA-256 `7E90CBAFECCCA140F70E91FD7F57C5C4BDA5C1A7797187EB01BC05F6593B2760`.
UnityPy read `resources.assets` with type trees generated from the installed Managed folder.
The PrefabsMap and component references identify the following inputs by local path ID.
These IDs describe this inspection only.

## Native graph

The road root `Hydroelectric_Power_Plant_01 Dam` (124616) references bridge 192463,
placements 190266, overhead 162000 and underground 38150. The overhead section 124615
uses the front-flipped variant and the ordinary orientation elsewhere. Its four records
distinguish a regular wall, wall node at the spillway, spillway edge and end pieces.
The native five segment lengths are 64, 0, 32, 0, 64. Positive lengths have count range
(1, 1), variable lengths (1, 0). All unset Elevated. The first, middle and last set
Front, Spillway and Back respectively. Flow is Left. The native water elevation is 10.

The matching road surface spans 15 m from two 3.5 m sidewalks, two 3 m drive sections and
a 2 m median. Road Side 0 contributes zero on an ordinary non-elevated run. The recorded
piece width is 34 m and its terrain offsets are 9.5 m per side. The resulting terrain span
is also 15 m. The historical 17/63 pair in the general measurement table does not describe
these boundaries. The recorded variant uses the measured surface and authored piece width.
The selected road retains its own lanes. The node sidewalk flags follow actual footways.

The two placements reference building 121099 and extension 121100 at course start and end,
with local $X=4$ and $Z=+44$ and -44. Both anchors follow the electrical bank by half the width change. The plant
carries WaterPowered and PowerPlant. Game.Prefabs.NetInitializeSystem maps the Bridge flow
to placement flags. Game.Buildings.WaterPoweredInitializeSystem and
Game.Simulation.PowerPlantAISystem consume flow-marked subnet composition. The network
also references the electricity service, ground cable, spillway effect and
HydroelectricPowerPlantNode. No external content prerequisite was observed on this root.

## Electricity category and progression

A second inspection of the same resources and assembly used the Unity PrefabsMap and
ILSpy 9.1.0.7988. Root 124616 has active UIObject 10017 pointing to UIAssetCategoryPrefab
Electricity (128125, GUID `3e272309249a8204b8f2964c1fa13ebf`). Its menu is UIAssetMenuPrefab
Electricity (128181). The source priority is 8000. New generated dams adopt the category
while retaining the selected transport network's sorting priority. Game.Prefabs.UIObject
adds its category to dependencies and resolves the group in LateInitialize before adding
the asset to the group. ServiceObject 22497 separately references ServicePrefab Electricity
(126549). Game.Prefabs.ServiceObject.LateInitialize sets ServiceObjectData without assigning
a menu. The network has no Localization component. The Dam aggregate (124613) has a
RandomLocalization component with key `Assets.DAM_NAME` for the map name.

Root Unlockable 9418 has one explicit RequireAll entry, DevTreeNodePrefab
HydroelectricPowerPlantNode (123393, GUID `b369253acbf32924a8c97be8df57e13b`), an empty
RequireAny list and IgnoreDependencies false. In the electricity tree BasicElectricityNode
(123390) precedes AdvancedElectricityNode (123389, cost 1), which precedes the hydroelectric
node (cost 2). The plant building's own Unlockable 149109 has no explicit requirement and
ignores dependencies. It cannot stand in for the network gate.

Game.Prefabs.ManualUnlockable.LateInitialize supplies a self-edge on the hydroelectric node.
Dam inherits SelectedRoadUnlocks false. Non-preview composition calls DamBridgeGenerator.ApplyUnlocks,
which passes the explicit node and prototype dependencies to MovableUnlockInputs.Apply.
BridgeUnlockSnapshot.CaptureRequirements keeps the manual node as an identity leaf.
BridgeNativeUnlock.Install replaces the cloned road's gate with explicit requirements on the
generated root and sets IgnoreDependencies true to avoid reintroducing the road's implicit
conditions. This stores the requirement rather than the creating city's progression state.
This is source and asset evidence only. Menu placement, locked and unlocked cities and
persistence after a game restart still require native verification.

## Placement and extension registration

The affected saved network referenced a private plant at CourseStart and the
original extension at CourseEnd. The original ServiceUpgrade lists only the
original plant. In game build 1.7.0f1, ServiceUpgrade.LateInitialize calls
BuildingPrefab.AddUpgrade for each listed host. RefreshArchetype adds the
InstalledUpgrade buffer when BuildingUpgradeElement exists. The native
ServiceUpgradeReferencesSystem.UpdateUpgradeReferencesJob indexes the owner's
buffer directly for a newly placed extension. Cloning both ends and assigning
the private host to the cloned upgrade restores that registration path.

The crash log ended in native code without a managed stack. The missing host
registration is confirmed in the saved graph. The exact faulting instruction
and placement after the change remain unverified.

## Internal extension visibility

In game build 1.7.0f1, UpgradesSection checks UIObjectData when counting
and listing installed upgrades. UpgradeMenuUISystem also requires UIObjectData
before listing a building upgrade. The affected private BuildingExtensionPrefab
contained an active UIObject with a `coui://ail/` icon. Asset Icon Library's
IconReplacerSystem.UpdatePrefab can add UIObject to a live donor after native
initialization. Cloning that component before the private extension registers
creates UIObjectData on the new prefab. Omitting the component keeps the
endpoint internal while retaining native service upgrade registration.

## Tooltip ownership

In the inspected build, `Game.UI.InGame.PrefabUISystem.BindPrefabDetails`
follows the first network subobject carrying `SubObjectFlags.MakeOwner` before
calling `GetTitleAndDescription`. Its building name selects the keys
`Assets.NAME[...]` and `Assets.DESCRIPTION[...]`. The creation panel still
refers to the network. The earlier generated sample contained the correct
owner locale entries and the hydroelectric node, but referenced the shared
plant GUID `0ff187df5960bdc4aa2bccdab86ae618` and retained the road category.

The private course-start building allows the native tooltip to resolve the
owner's label without changing the base asset. Preview uses a disposable copy of the same
plant and extension pair. The native locale fixture checks publication and rename in all
12 languages. Native gameplay and reload still require separate verification.

## Measured geometry

The three source CIDs in `Content/Game/Blob.cok` matched the recorded native inventory.
Each root has one mesh, one surface `93e741d5d80d52f5db2cf5b7942291c5`, and no declared
lower levels. The service buildings have separate renderer chains.

| Native piece | Geometry CID | Vertices | Triangles | Decoded X bounds in metres |
| --- | --- | ---: | ---: | --- |
| Wall | 55cb35075a771f191bde69a879fba080 | 1181 | 902 | -8 to 14.821533 |
| End | 6ba9902ffe45c5d87f44130ae9d81943 | 582 | 334 | -8 to 14.821533 |
| Spillway | d039dce706e9855e40e14558367110df | 12004 | 7064 | -8 to 19.376465 |

PipelinePlugin via UvDensityAudit.NativeGeometry supplied source-order positions and faces.
Welding positions rounded to three decimals for connectivity yielded 26, 2 and 310 islands.
Two detached eight-vertex spillway patches share the 1.2948914, -17.746582 XY edge of
their respective 340-vertex outer partitions. The centre partition includes equivalent
patches. Each detached patch therefore follows its corresponding partition. The previous per-island scaling
moved the downstream rim at $X=8$ by only 0.41 times the half-width delta while
the adjoining rigid part moved by the entire half-width delta. Use shared X
anchors at the upstream inner crest (-7.5) and innermost rigid gate vertex
(1.1362915). Move both exterior regions rigidly and interpolate the connecting
region with its corresponding affine frame. Coincident vertices now receive
the same displacement. The spillway effect (123672) has only an SFX component.

## Course sides and plant clearances

Native root 124616 uses Road Side 0 with RequireAny Intersection, DeadEnd or
Front on both sides. The affected road used unconditional Highway Side 0
(125499). Its ground piece lowers its bottom to terrain. At the crest edge,
the vertical skirt intersects the view into recessed ports and the gate.
Keep the road's shoulder and drive sections while applying the native dam
conditions to the terrain sides.

The plant (121098 render) and terminal (121101 render) each contain two
disconnected banks. Positive mesh X begins at 7.55139 and 7.57935 m
respectively. The negative electrical bank ends at -10 m. The composed
mesh rotation reverses X at both ends. For width difference D relative to
15 m, the anchor adds $\frac{D}{2}$ in course X and the control bank adds D in mesh X.
The result in course coordinates is $\frac{-D}{2}$ for the control bank and $\frac{+D}{2}$
for the electrical bank. Electrical lanes and subnets retain their local
coordinates. Props use opposite building-local shifts at the two ends.
The plant's apron, two smoothing areas and control-room effect follow it.

The plant has two meshes at levels zero and one, then one at level two.
The terminal has one at every level. Replay the eight recorded arrays with
`tools/GeometryMetaprogram/CheckDamBanks.py` against the installed game.
The 8, 15, 22.5, 24 and 32 m cases preserve clearance, rigid gate offsets
and coordinate order. These checks do not simulate water or terrain.

## Evidence limits

The human-created sample width audit, visual transitions,
plant placement, actual water retention, electricity production and delivery, road use,
service unlocks, export and cold load remain unverified.
