# Burrard portal connection and combined arched decks

## Delivered behavior

DIYTruss retains its stable identifier and original source palette, moves to the Arch family, and is named Burrard Street Truss Arch Bridge (布勒街桁架拱桥). All twelve translations were updated. Its Approach style and the official source-mod title are unchanged.

The saved DIYTruss owner `b7923a0cd-a267-49c2-9f55-ac83cdae517c` used one portal object whose native collision bounds enclosed the opening. Each new endpoint now has four measured solid-part objects, with every original face retained exactly once at every LOD. Native pillar collision and placement components remain enabled. See [the endpoint record](../bridge-styles/DIYTruss/endpoint-collision.md).

The original ArchedTruss/Pitt is restored to its single-deck source geometry. The new ArchedTrussDouble combines its complete arch with the Hollow through-truss structure. Hollow remains a separate double-deck style. Both double-deck variants use the upper selected network as primary and carry the lower network at -10 m, with linked end offsets. Both network types use bridge map naming, including road, track, and pathway selections. Original gold and white source palettes remain separate. The current [non-network specification](../../specs/non-network-spec.md) records this primary-network and naming policy. Earlier follow-up records describe superseded Pitt double-deck revisions.

## Verification

- Production build, 2,148 embedded numerical resources, material payload ownership, and portable artifact checks passed.
- All 47 styles in twelve languages, 113 recorded-variant cases, 106 source-availability cases, 26 compiled unlock routes, and native locale behavior passed.
- The actual native `CheckOverlap3D` method passed 108 assertions across three LODs, both portal orientations, and slopes 0 and 0.003: old whole bounds block the opening, four split bounds clear the controlled elevated road, and all four solid-part controls still collide.
- Six actual compiled `AttachSecondDeck` cases passed for both double-deck styles and native road, track, and pathway Prefabs. They verify private selected-network clones, -10 m offset, linked endpoints, retained sections and placement/service behavior, unchanged source Prefabs, and bridge aggregate identity.
- A production-source-linked combined-generator fixture verifies upper-primary role assignment, two retained independent structural sections, six LOD requests per owner, original per-part RGBA palettes, measured negative height ranges, and the arch's preferred span. Its material/geometry factory is substituted.

Both final native editor probes exited cleanly. Earlier probe attempts failed on a reflection overload and an incorrect ground-control expectation; their logs are retained. Twelve ExclusiveGround observations returned false because the synthetic finite edge bounds rejected the buried footing early. They do not prove ground-road connection behavior. The elevated collision fixture uses controlled road geometry and actual measured portal bounds, not a replay of the player's entire network world. Traffic pathfinding, save/reload, and the player's new connection remain game acceptance checks.

## Local installation and retained evidence

The game was absent before installation. Only BridgeBuilder.dll and BridgeBuilder.pdb were replaced; generated owners and material payloads were untouched. Original binaries were backed up to `E:/unused/burrard-connection-installed-521f2c060e8341178bc4f9786afe4ac1`.

Installed DLL SHA-256: `0ED65D82F2160A5499900066D2BBA415C638A8316F2A1A5A4DC1CBC8DA6254F0`.

Installed PDB SHA-256: `9785995EE7F51356861E8CB5F8B6333C30323BF900E73AA40A0E6EEB356E7A56`.

Captured owner Prefabs, logs, fixture sources, check outputs, and the exact deployment record are retained under `artifacts/burrard-connection-20261121/shared`. Style-specific geometry evidence remains in the [combined-style record](../bridge-styles/ArchedTrussDouble/implementation.md). Existing generated bridges were not silently regenerated or removed.
