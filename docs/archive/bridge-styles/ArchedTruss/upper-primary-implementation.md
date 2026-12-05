# Arched and hollow truss upper-primary frame evidence

## Scope

Applicability correction: the Pitt/ArchedTruss portion of this record was subsequently withdrawn. ArchedTruss is restored to its original single-deck geometry; Hollow remains upper-primary with lower auxiliary at -10 m. See the separate [combined design](../ArchedTrussDouble/implementation.md). The Pitt values and checks below describe the retired experiment only.

The user's subsequent 2026-11-21 instruction makes the upper roadway the primary native network and the lower roadway its auxiliary network. Both `ArchedTruss` and `ArchedTrussHollow` retain their measured two-deck structures and 10 m reference-plane separation. This record supersedes only the lower-primary coordinate arrangement in the preceding double-deck records; it changes no original color, width mapping or source membership.

## Construction data

The offline producer subtracts exactly binary32 10 m from every recorded origin's Y, after constructing the original topology and frame differentials. X/Z are unchanged. This translates the whole bridge without applying a second structural deformation. Native reference planes become upper Y 0 and lower Y -10. The auxiliary offset is immutable parameter slot 17, now -10. The source-measurement datum in slot 4 remains source evidence, not a runtime translation instruction.

| Style | Recorded geometry minimum Y over all LODs | Maximum Y over all LODs | Auxiliary offset |
| --- | ---: | ---: | ---: |
| ArchedTruss | -11.72021484375 | 34.2109375 | -10 |
| ArchedTrussHollow | -11.000000953674316 | -0.5 | -10 |

Minimum Y is appended at parameter slot 18 and exposed by each style's `MinimumHeight` accessor. The style wrapper passes it to shared `RecordedSteelSpan` through the optional `minimumHeight` argument. Maximum Y remains slot 3. This prevents an invalid `(0,-0.5)` height interval for Hollow and includes below-primary structure in native piece height metadata. Source palette slots 5–16 remain bit-identical, including alpha.

## Verification

[Rebase comparison](upper-primary-rebase-check.json) verifies all three origins per style equal the preceding production origins with exactly one binary32 subtraction, with unchanged X/Z. Each style's other 21 geometry resources is byte-identical: memberships, ordered indices, width coefficients, width Jacobians and vertical Jacobians. The recipe retains its original triangle counts and all six LODs. [Updated geometry checks](upper-primary-offline-check.json) pass at reference and 8/16/32/48 m widths, including frame transport, complete source-face coverage, contacts and hanger/chord datums.

[All-LOD side views](upper-primary-all-lod.png) were inspected with upper-primary reference blue and lower-auxiliary reference orange. These are untextured offline views. The earlier Pitt road-clearance measurements retain their relative geometry because structure and both reference planes receive the same translation; actual selected-network clearances are still separate acceptance work. Native geometry rounding and selected-road composition are not represented as new traffic verification.

Shared integration owns catalogue role selection, auxiliary native connectivity and bridge naming for both networks. This style change emits no new user-visible strings. Numeric packing, build and deployment are coordinated separately. No game was launched or controlled. Actual two-level traffic, native near/far appearance, placement and cold loading remain pending human samples; offline translation equality does not establish those outcomes. Replaced data and producer originals were preserved under `E:/unused`.
