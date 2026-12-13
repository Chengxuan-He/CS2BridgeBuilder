# Native mechanism configurations for eight movable styles

## Scope and generators

The eight extraction records covered the same native fields and source audit. Each style used its own measured configuration. The compilation check covered the extracted mechanism data only. Follow the generator links for the integration code. The [Draw02 record](../bridge-styles/Draw02/draw02-mechanism-implementation.md) separately preserves its object IDs, timing and hinge measurements.

| Style ID | Integration code |
| --- | --- |
| `Draw03` | [Draw03 generator](../../../src/BridgeBuilder/Bridges/Types/Draw03/Draw03BridgeGenerator.cs) |
| `Lift01` | [Lift01 generator](../../../src/BridgeBuilder/Bridges/Types/Lift01/Lift01BridgeGenerator.cs) |
| `Lift02` | [Lift02 generator](../../../src/BridgeBuilder/Bridges/Types/Lift02/Lift02BridgeGenerator.cs) |
| `Lift03` | [Lift03 generator](../../../src/BridgeBuilder/Bridges/Types/Lift03/Lift03BridgeGenerator.cs) |
| `Lift04` | [Lift04 generator](../../../src/BridgeBuilder/Bridges/Types/Lift04/Lift04BridgeGenerator.cs) |
| `Lift05` | [Lift05 generator](../../../src/BridgeBuilder/Bridges/Types/Lift05/Lift05BridgeGenerator.cs) |
| `PedestrianDraw01` | [PedestrianDraw01 generator](../../../src/BridgeBuilder/Bridges/Types/PedestrianDraw01/PedestrianDraw01BridgeGenerator.cs) |
| `PedestrianDraw02` | [PedestrianDraw02 generator](../../../src/BridgeBuilder/Bridges/Types/PedestrianDraw02/PedestrianDraw02BridgeGenerator.cs) |

## Implemented data

The style-specific mechanism class records the native object components, three mesh
placements, authored child placements and complete procedural bone arrays for each
main-render LOD. Bind matrices, transforms, speeds, accelerations, connection IDs and
source IDs are emitted from each LOD independently. No inferred mirroring or cross-style
mechanism constants are used. Native empty attachment configurations remain empty.

The extraction used `all-movable-audit.json` from game 1.6.2f1 with SHA-256
47EF0F1723E8643E74A17751AA480F97260BF6E549AA60EC9F14F8E003B12070.
LOD references are followed from the native LodProperties component. Path IDs are offline
provenance only. The emitter asserts fields represented by fixed zero/false values.

## Assembly responsibilities and status

The caller supplies private prepared render graphs to Meshes and native content to
ApplyComponents. These feed the existing owned-object assembly path and its asset writer. AuthoredAttachments retains the native placements as evidence. The recorded integration required selected-road placements for ordinary attachments and measured parent transforms for bridge-specific attachments.
