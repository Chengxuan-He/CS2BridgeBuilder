# Required reading by scope

Read every destination in each applicable mandatory scope. Numbers beside links identify separate parts of the same topic. Contracts and specifications are both normative. For documentation changes, also read the [documentation standards](../documentation-standards.md).

- [Project obligations](#project-contract) · [Repository instructions](#repository) · [Runtime instructions](#runtime) · [Geometry metaprogram instructions](#metaprogram)
- [Quasi-bridges](#quasi-bridge-contract) · [Generator organization](#generator-code-contract) · [Non-Network prototypes](#non-network-bridges-contract) · [Cross-environment testing](#cross-environment-testing-contract)
- [Startup self-check and recovery](#bridge-self-check-contract) · [Bridge assets and dependencies](#bridge-asset-persistence) · [Bridge preview](#bridge-preview-specification) · [Deletion and shutdown](#bridge-deletion)
- [Generation and geometry](#bridge-generation-contract) · [Material generation](#material-generation-contract) · [Movable bridges](#movable-bridges-contract) · [Movable bridge runtime invariants](#movable-runtime-invariants)
- [Specialist topics](#former-contract-index) · [Documentation requirements](#documentation-index) · [Movable sections 16–24](#movable-sections-16-24)

<a id="project-contract"></a>

## Project obligations

For publishing metadata, versions, changelogs or descriptions, also read the complete [metadata specification](../specs/metadata-spec.md).

- [Development and release procedures](../guides/development-release-procedures.md)
- [Bridge implementation policy](generation-contract.md#project-bridge-implementation-policy)
- [Affine geometry execution](../specs/generation-spec.md#project-affine-geometry-execution)
- [Optional GitHub publication](development-contract.md#project-optional-github-publication)
- [Contents](development-contract.md#project-contents)
- [Contract routing and scope](development-contract.md#project-contract-routing-and-scope)
- [First rule: fix reported bugs immediately](development-contract.md#project-first-rule-fix-reported-bugs-immediately)
- [Compatibility review](development-contract.md#project-compatibility-review)
- [Bug reports and completion](development-contract.md#project-bug-reports-and-completion)
- [Computer-use prohibition](../constitution.md#project-computer-use-prohibition)
- [Native game UI windows](../specs/ui-spec.md#project-native-game-ui-windows)
- [20. Immutable mod metadata name](../constitution.md#project-20-immutable-mod-metadata-name)
- [All documentation is written in English](../constitution.md#project-all-documentation-is-written-in-english)
- [Default documentation format](../constitution.md#project-default-documentation-format)
- [Costly operations](development-contract.md#project-costly-operations)
- [Implementation requirements](development-contract.md#project-implementation-requirements)

<a id="repository"></a>

## Repository instructions

- [Non-negotiable project rules](../constitution.md#repository-non-negotiable-project-rules)
- [Trusted internal execution](../constitution.md#repository-trusted-internal-execution)
- [Multilingual adaptation is required for every change](development-contract.md#repository-multilingual-adaptation-is-required-for-every-change)
- [Current implementation policy](../specs/generation-spec.md#repository-current-implementation-policy)
- [First rule: fix reported bugs immediately](development-contract.md#repository-first-rule-fix-reported-bugs-immediately)
- [Computer-use tools are prohibited](../constitution.md#repository-computer-use-tools-are-prohibited)
- [Native game UI windows](../specs/ui-spec.md#repository-native-game-ui-windows)
- [Costly operations require advance disclosure](development-contract.md#repository-costly-operations-require-advance-disclosure)
- [Parallel agents for multi-bridge tasks](development-contract.md#repository-parallel-agents-for-multi-bridge-tasks)
- [Game and launcher startup is manual](../constitution.md#repository-game-and-launcher-startup-is-manual)
- [GitHub publication is optional](development-contract.md#repository-github-publication-is-optional)
- [Release workflow](development-contract.md#repository-release-workflow)
- [Elevated-road sidewalks: all bridge generators](../specs/generation-spec.md#repository-elevated-road-sidewalks-all-bridge-generators)
- [Geometry invariants that must remain visible at repository scope](../specs/generation-spec.md#repository-geometry-invariants-that-must-remain-visible-at-repository-scope)
- [Workflow](development-contract.md#repository-workflow)
- [Maintaining these instructions](../constitution.md#repository-maintaining-these-instructions)
- [Source input ownership](persistence-contract.md#repository-source-input-ownership)
- [Documentation location and authority](../constitution.md#repository-documentation-location-and-authority)
- [Documentation language and format](../specs/movable-spec.md#repository-documentation-language-and-format)
- [Movable bridge size](../specs/generation-spec.md#repository-movable-bridge-size)
- [Movable generation requirements](../specs/generation-spec.md#repository-movable-generation-requirements)
- [Offline source-atlas repeat materials](../specs/material-spec.md#repository-offline-source-atlas-repeat-materials)
- [Mod-owned precompiled material programs](../specs/material-spec.md#repository-dynamically-generated-persistent-material-shaders)
- Packaged textures belong to road running surfaces — [Material specification](../specs/material-spec.md#repository-packaged-textures-belong-to-road-running-surfaces) · [Generation contract](generation-contract.md#repository-packaged-textures-belong-to-road-running-surfaces-part-2) · [Constitution](../constitution.md#repository-packaged-textures-belong-to-road-running-surfaces-part-3)
- Post-load self-check — [Self check contract](self-check-contract.md#repository-post-load-self-check) · [Material contract](material-contract.md#repository-post-load-self-check-part-2)
- Performance and deployment — [1. Development contract](development-contract.md#repository-performance-and-deployment) · [2. Generation specification](../specs/generation-spec.md#repository-performance-and-deployment-part-2) · [3. Development contract](development-contract.md#repository-performance-and-deployment-part-3) · [4. Preview specification](../specs/preview-spec.md#repository-performance-and-deployment-part-4)

<a id="runtime"></a>

## Runtime instructions

For generated bridge thumbnails, their display or their persistence, read the complete [bridge SVG icon specification](../specs/bridge-icon-spec.md).

For save-load announcements, see the [update notice specification](../specs/update-notice-spec.md).

- [Generation and execution](generation-contract.md#runtime-generation-and-execution)
- [Materials, ownership and persistence](persistence-contract.md#runtime-materials-ownership-and-persistence)
- [Verification and delivery](development-contract.md#runtime-verification-and-delivery)

<a id="metaprogram"></a>

## Geometry metaprogram instructions

- [Geometry identification procedure](../guides/geometry-identification.md)
- [Scope](metaprogram-contract.md#metaprogram-scope)
- [Identification phase](metaprogram-contract.md#metaprogram-identification-phase)
- [Output contract](metaprogram-contract.md#metaprogram-output-contract)
- [Iteration and deployment](development-contract.md#metaprogram-iteration-and-deployment)
- [English documentation maintenance](../constitution.md#metaprogram-english-documentation-maintenance)

<a id="generator-code-contract"></a>

## Generator organization

- [Bridge generator code organization contract](generator-contract.md#generator-bridge-generator-code-organization-contract)
- [Inheritance and responsibilities](generator-contract.md#generator-inheritance-and-responsibilities)
- [Shared structure coordinate execution](../specs/generator-spec.md#generator-shared-structure-coordinate-execution)
- [Numerical parameter lifetime](generator-contract.md#generator-numerical-parameter-lifetime)
- [Routing and compatibility](generator-contract.md#generator-routing-and-compatibility)
- [Implementation policy](generator-contract.md#generator-implementation-policy)

<a id="quasi-bridge-contract"></a>

## Quasi-bridges

For Quay, Pier or Dam work, read the complete [quasi-bridge contract](quasi-bridge-contract.md)
and [quasi-bridge specification](../specs/quasi-bridge-spec.md) in addition to the
[project obligations](#project-contract), [generation and geometry](#bridge-generation-contract)
and all applicable specialist scopes.

<a id="non-network-bridges-contract"></a>

## Non-Network prototypes

Read the complete [non-Network specification](../specs/non-network-spec.md) and [non-Network contract](non-network-contract.md), together with the complete [general bridge generation scope](#bridge-generation-contract). This includes the full general generation specification and contract and their applicable routed requirements; the topic links below do not narrow that reading obligation.

- [1. Scope and required sequence](non-network-contract.md#non-network-1-scope-and-required-sequence)
- [2. Source evidence and parameter meanings](../specs/non-network-spec.md#non-network-2-source-evidence-and-parameter-meanings)
- [3. Describe the virtual bridge prototype](../specs/non-network-spec.md#non-network-3-describe-the-virtual-bridge-prototype)
- [Select longitudinal behavior from native evidence](../specs/non-network-spec.md#non-network-select-longitudinal-behavior-from-native-evidence)
- [4. Record the recipe and use existing generation](non-network-contract.md#non-network-4-record-the-recipe-and-use-existing-generation)
- [5. Staged verification and acceptance](../specs/non-network-spec.md#non-network-5-staged-verification-and-acceptance)
- [6. Delivery and localization](non-network-contract.md#non-network-6-delivery-and-localization)

<a id="cross-environment-testing-contract"></a>

## Cross-environment testing

- [1. Scope and activation](cross-environment-contract.md#cross-environment-1-scope-and-activation)
- [2. One agent and isolated workspace per environment](cross-environment-contract.md#cross-environment-2-one-agent-and-isolated-workspace-per-environment)
- [3. Required matrix and evidence limits](../specs/cross-environment-spec.md#cross-environment-3-required-matrix-and-evidence-limits)
- [4. Safe permission and mapping fixtures](cross-environment-contract.md#cross-environment-4-safe-permission-and-mapping-fixtures)
- [5. Candidate and end-to-end cases](../specs/cross-environment-spec.md#cross-environment-5-candidate-and-end-to-end-cases)
- [6. Results and release decision](cross-environment-contract.md#cross-environment-6-results-and-release-decision)

<a id="bridge-self-check-contract"></a>

## Startup self-check and recovery

Read the complete [self-check contract](self-check-contract.md) and [self-check specification](../specs/self-check-spec.md) for this scope, including integrated topic details. The section routes below preserve earlier entry points.

- [Self-check implementation mechanisms](self-check-contract.md)
- [1. Scope, authority and implementation status](self-check-contract.md#self-check-1-scope-authority-and-implementation-status)
- [startup permissions and readiness](../specs/self-check-spec.md#self-check-startup-permissions-and-readiness)
- [each confirmed owner](../specs/self-check-spec.md#self-check-each-confirmed-owner)
- [backup and removal](../specs/self-check-spec.md#self-check-backup-and-removal)
- [completion and restart](../specs/self-check-spec.md#self-check-completion-and-restart)
- [Startup filesystem permission prerequisite](self-check-contract.md#self-check-startup-filesystem-permission-prerequisite)
- [Post-load inspection and recovery prerequisites](self-check-contract.md#self-check-post-load-inspection-and-recovery-prerequisites)
- [Post-load self-check requirements](self-check-contract.md#self-check-post-load-self-check-requirements)
- [Owner directory mappings](../specs/self-check-spec.md#owner-directory-mappings)
- [Bounded discovery](../specs/self-check-spec.md#self-check-bounded-discovery)
- [Exact owner snapshot resolution during inspection](../specs/self-check-spec.md#self-check-exact-owner-snapshot-resolution-during-inspection)
- [Inspection cache relationships](../specs/self-check-spec.md#self-check-inspection-cache-relationships)
- [External snapshot supplementation](../specs/self-check-spec.md#self-check-external-snapshot-supplementation)
- [Unavailable optional content](self-check-contract.md#self-check-unavailable-optional-content)
- [3. Additive migration and owner-scoped recovery](self-check-contract.md#self-check-3-additive-migration-and-owner-scoped-recovery)
- [Self-check order: migrate, back up/move, delete](self-check-contract.md#self-check-self-check-order-migrate-back-upmove-delete)
- [Migration failure falls back to removal](self-check-contract.md#self-check-migration-failure-falls-back-to-removal)
- [Field-by-field migration](../specs/self-check-spec.md#self-check-field-by-field-migration)
- [Legacy naming migration exception](../specs/self-check-spec.md#self-check-legacy-naming-migration-exception)
- [Unified file layout and truthful migration notices](../specs/self-check-spec.md#self-check-unified-file-layout-and-truthful-migration-notices)
- [Operational meaning of noexcept](self-check-contract.md#self-check-operational-meaning-of-noexcept)
- [Display-triggered automatic restart](self-check-contract.md#self-check-display-triggered-automatic-restart)
- [Ordinary runtime behavior after inspection](self-check-contract.md#self-check-ordinary-runtime-behavior-after-inspection)
- [Cold-session idempotence and no restart loop](../specs/self-check-spec.md#self-check-cold-session-idempotence-and-no-restart-loop)
- [Self-check result summary](../specs/self-check-spec.md#self-check-self-check-result-summary)
- [6. Acceptance and evidence](../specs/self-check-spec.md#self-check-6-acceptance-and-evidence)

<a id="bridge-asset-persistence"></a>

## Bridge assets and dependencies

Read the complete [persistence contract](persistence-contract.md) and [persistence specification](../specs/persistence-spec.md) for this scope, including integrated topic details. The section routes below preserve earlier entry points.

- [Persistence implementation mechanisms](persistence-contract.md)
- [Safe owned asset filename stems](../specs/persistence-spec.md#persistence-safe-owned-asset-filename-stems)
- [Write completion before reads](persistence-contract.md#persistence-write-completion-before-reads)
- [Contents](persistence-contract.md#persistence-contents)
- [1. Four distinct operations](persistence-contract.md#persistence-1-four-distinct-operations)
- [2. Component and resource decisions](../specs/persistence-spec.md#persistence-2-component-and-resource-decisions)
- [3. Evidence from the existing creation path](../specs/persistence-spec.md#persistence-3-evidence-from-the-existing-creation-path)
- [Owned Prefab graph](../specs/persistence-spec.md#persistence-owned-prefab-graph)
- [Generated geometry with original surfaces](../specs/persistence-spec.md#persistence-generated-geometry-with-original-surfaces)
- [External dependency snapshots](../specs/persistence-spec.md#persistence-external-dependency-snapshots)
- [Self-check routing](persistence-contract.md#persistence-self-check-routing)
- [Native presentation and startup registration](persistence-contract.md#persistence-native-presentation-and-startup-registration)
- [4. Application to movable-road conversion](../specs/persistence-spec.md#persistence-4-application-to-movable-road-conversion)
- [Native material resources](persistence-contract.md#persistence-native-material-resources)
- [Resource decision procedure](../specs/persistence-spec.md#persistence-resource-decision-procedure)
- [5. Review and acceptance](../specs/persistence-spec.md#persistence-5-review-and-acceptance)
- [Movable bridge size acceptance](../specs/persistence-spec.md#persistence-movable-bridge-size-acceptance)
- [6. Approved owner-directory layout](../specs/persistence-spec.md#persistence-6-approved-owner-directory-layout)
- [Filename and identity rules](../specs/persistence-spec.md#persistence-filename-and-identity-rules)
- [Empty directories and ownership](persistence-contract.md#persistence-empty-directories-and-ownership)
- [VT and packaging boundary](persistence-contract.md#persistence-vt-and-packaging-boundary)
- [7. Legacy-to-owner-directory migration](../specs/persistence-spec.md#persistence-7-legacy-to-owner-directory-migration)
- [Transaction and collision rules](persistence-contract.md#persistence-transaction-and-collision-rules)
- [Required implementation review and acceptance](persistence-contract.md#persistence-required-implementation-review-and-acceptance)
- [Shared implementation responsibilities](persistence-contract.md#persistence-shared-implementation-responsibilities)
- [Filename mapping examples](../specs/persistence-spec.md#persistence-filename-mapping-examples)
- [Bridge ZIP export](../specs/persistence-spec.md#persistence-bridge-zip-export)

<a id="bridge-preview-specification"></a>

## Bridge preview

- [Runtime UI verification procedure](../guides/runtime-ui-verification.md)
- [Contents](../specs/preview-spec.md#preview-contents)
- [1. Scope and authority](preview-contract.md#preview-1-scope-and-authority)
- [2. Preview identity and entry points](../specs/preview-spec.md#preview-2-preview-identity-and-entry-points)
- [3. Complete bridge assembly](../specs/preview-spec.md#preview-3-complete-bridge-assembly)
- [4. Movable bridges](../specs/preview-spec.md#preview-4-movable-bridges)
- [5. Geometry and appearance fidelity](../specs/preview-spec.md#preview-5-geometry-and-appearance-fidelity)
- [6. Materials and temporary resource ownership](preview-contract.md#preview-6-materials-and-temporary-resource-ownership)
- [Existing material selection](preview-contract.md#preview-existing-material-selection)
- [7. Rendering, framing and performance](../specs/preview-spec.md#preview-7-rendering-framing-and-performance)
- [Continuous background generation and asynchronous native dispatch](preview-contract.md#preview-continuous-background-generation-and-asynchronous-native-dispatch)
- [Ready-work budget and detached background computation](../specs/preview-spec.md#preview-ready-work-budget-and-detached-background-computation)
- [Viewport-sized capture](../specs/preview-spec.md#preview-viewport-sized-capture)
- [Posed camera bounds](../specs/preview-spec.md#preview-posed-camera-bounds)
- [8. UI and errors](../specs/preview-spec.md#preview-8-ui-and-errors)
- [9. Verification and change scope](../specs/preview-spec.md#preview-9-verification-and-change-scope)
- [10. Supporting records](../specs/preview-spec.md#preview-10-supporting-records)

<a id="bridge-deletion"></a>

## Deletion and shutdown

- [Bridge deletion](deletion-contract.md#deletion-bridge-deletion)
- [Confirmation and durable intent](../specs/deletion-spec.md#deletion-confirmation-and-durable-intent)
- [Map removal and native visibility](deletion-contract.md#deletion-map-removal-and-native-visibility)
- [Tool-reference release and native visibility](../specs/deletion-spec.md#tool-reference-release)
- [Startup and interrupted operations](deletion-contract.md#deletion-startup-and-interrupted-operations)
- [Normal-shutdown physical cleanup](deletion-contract.md#deletion-normal-shutdown-physical-cleanup)
- [Completion, errors and verification](../specs/deletion-spec.md#deletion-completion-errors-and-verification)
- [All bridges](../specs/deletion-spec.md#deletion-all-bridges)

<a id="bridge-generation-contract"></a>

## Generation and geometry

For bridge icon generation and style-specific icon data, also read the [bridge SVG icon specification](../specs/bridge-icon-spec.md).

For Quay, Pier or Dam work, also read the [quasi-bridge scope](#quasi-bridge-contract).

Read the complete [generation contract](generation-contract.md), [generation specification](../specs/generation-spec.md) and [LOD specification](../specs/lod-spec.md) for this scope, including integrated topic details. The section routes below preserve earlier entry points.

- [Generation implementation methods](../specs/movable-spec.md)
- [Bridge generation contract](../specs/generation-spec.md#generation-bridge-generation-contract)
- [Packaged textures belong to road running surfaces](../specs/generation-spec.md#generation-packaged-textures-belong-to-road-running-surfaces)
- [Movable bridges: no special road-width adaptation](../specs/generation-spec.md#generation-movable-bridges-no-special-road-width-adaptation)
- [Contents](generation-contract.md#generation-contents)
- [Contract routing](generation-contract.md#generation-contract-routing)
- [Select one road-level branch before generation](../specs/generation-spec.md#generation-select-one-road-level-branch-before-generation)
- [Preserve original UV projection and mapping mode](../specs/generation-spec.md#generation-preserve-original-uv-projection-and-mapping-mode)
- [Wheel-track placement follows actual selected lanes](../specs/generation-spec.md#generation-wheel-track-placement-follows-actual-selected-lanes)
- [Offline source-atlas repeat materials](../specs/generation-spec.md#generation-offline-source-atlas-repeat-materials)
- [Current implementation policy](generation-contract.md#generation-current-implementation-policy)
- [Hardcoding and source independence are retained](generation-contract.md#generation-hardcoding-and-source-independence-are-retained)
- [Incremental implementation](development-contract.md#generation-incremental-implementation)
- [1. Every generated bridge follows its archetype](../specs/generation-spec.md#generation-1-every-generated-bridge-follows-its-archetype)
- [2. The archetype is hardcoded, never copied](../specs/generation-spec.md#generation-2-the-archetype-is-hardcoded-never-copied)
- [Numeric storage in embedded typed arrays](../specs/generation-spec.md#generation-numeric-storage-in-embedded-typed-arrays)
- [CPU affine geometry execution](../specs/generation-spec.md#generation-cpu-affine-geometry-execution)
- [No Boolean operations with prototype geometry](../specs/generation-spec.md#generation-no-boolean-operations-with-prototype-geometry)
- [3. A generated bridge differs from its archetype in geometry and road structure alone](../specs/generation-spec.md#generation-3-a-generated-bridge-differs-from-its-archetype-in-geometry-and-road-structure-alone)
- [4. The tower and the cables are derived geometry, never referenced geometry](../specs/generation-spec.md#generation-4-the-tower-and-the-cables-are-derived-geometry-never-referenced-geometry)
- [Prototype-referenced mesh complexity](../specs/generation-spec.md#generation-prototype-referenced-mesh-complexity)
- [5. A generated tower differs from its archetype in width alone](../specs/generation-spec.md#generation-5-a-generated-tower-differs-from-its-archetype-in-width-alone)
- [General width-only transformation rules](../specs/generation-spec.md#generation-general-width-only-transformation-rules)
- [Approved movable LOD representation exception](../specs/generation-spec.md#generation-approved-movable-lod-representation-exception)
- [High-detail-derived movable LODs permitted](../specs/generation-spec.md#generation-high-detail-derived-movable-lods-permitted)
- [Measured exceptions to tower width mapping](../specs/generation-spec.md#generation-measured-exceptions-to-tower-width-mapping)
- [Native materials and prepared resources](../specs/generation-spec.md#generation-native-materials-and-prepared-resources)
- [Moving-road marking representation](../specs/generation-spec.md#generation-moving-road-marking-representation)
- [Approved native marking approximation](../specs/generation-spec.md#generation-approved-native-marking-approximation)
- [6. Nothing is claimed as fixed until it has been seen working](development-contract.md#generation-6-nothing-is-claimed-as-fixed-until-it-has-been-seen-working)
- [7. A fault is found by dumping both and diffing, not by reasoning about it](development-contract.md#generation-7-a-fault-is-found-by-dumping-both-and-diffing-not-by-reasoning-about-it)
- [Dump both, normalise, diff](development-contract.md#generation-dump-both-normalise-diff)
- [Read the game's IL to learn what a field does](development-contract.md#generation-read-the-games-il-to-learn-what-a-field-does)
- [A component that reads as cosmetic may be structural](development-contract.md#generation-a-component-that-reads-as-cosmetic-may-be-structural)
- [Ruling a suspect out counts, and a shared code path is the cheapest way](development-contract.md#generation-ruling-a-suspect-out-counts-and-a-shared-code-path-is-the-cheapest-way)
- [Check that the instrument can see the thing before trusting its silence](development-contract.md#generation-check-that-the-instrument-can-see-the-thing-before-trusting-its-silence)
- [A check that reports is an instrument, and is wrong until it has met its cases](development-contract.md#generation-a-check-that-reports-is-an-instrument-and-is-wrong-until-it-has-met-its-cases)
- [Say plainly when a fix is not the reported fault](development-contract.md#generation-say-plainly-when-a-fix-is-not-the-reported-fault)
- [When a fault survives several rounds, change category](development-contract.md#generation-when-a-fault-survives-several-rounds-change-category)
- [Two archetypes of different sizes are a test oracle](development-contract.md#generation-two-archetypes-of-different-sizes-are-a-test-oracle)
- [A field that describes the result is computed, not carried across](development-contract.md#generation-a-field-that-describes-the-result-is-computed-not-carried-across)
- [A default-constructed value is an assertion, not a blank](development-contract.md#generation-a-default-constructed-value-is-an-assertion-not-a-blank)
- [Read the flags the callee is passed](development-contract.md#generation-read-the-flags-the-callee-is-passed)
- [Worked example: the cables, end to end](development-contract.md#generation-worked-example-the-cables-end-to-end)
- [8. Stretch or translate is decided by one thing: does the part cross the bridge's centre](../specs/generation-spec.md#generation-8-stretch-or-translate-is-decided-by-one-thing-does-the-part-cross-the-bridges-centre)
- [Pedestrian movable truss assemblies](../specs/generation-spec.md#generation-pedestrian-movable-truss-assemblies)
- [Lift01 and Lift02 complete central truss assemblies](../specs/generation-spec.md#generation-lift01-and-lift02-complete-central-truss-assemblies)
- [Members with a fixed transverse section](../specs/generation-spec.md#generation-members-with-a-fixed-transverse-section)
- [Longitudinal member distribution](../specs/generation-spec.md#generation-longitudinal-member-distribution)
- [User-approved central railing post exception](../specs/generation-spec.md#generation-user-approved-central-railing-post-exception)
- [General classification outside the explicit exceptions](../specs/generation-spec.md#generation-general-classification-outside-the-explicit-exceptions)
- [Default classification and explicit measured exceptions](../specs/generation-spec.md#generation-default-classification-and-explicit-measured-exceptions)
- [Runtime contains no coordinate heuristics](generation-contract.md#generation-runtime-contains-no-coordinate-heuristics)
- [Runtime error boundaries](generation-contract.md#generation-runtime-error-boundaries)
- [Authored-part measurement](../specs/generation-spec.md#generation-authored-part-measurement)
- [Coordinate mappings](../specs/generation-spec.md#generation-coordinate-mappings)
- [Deck-adjacent base definition and transformation](../specs/generation-spec.md#generation-deck-adjacent-base-definition-and-transformation)
- [Crossing, side and centre-touching parts](../specs/generation-spec.md#generation-crossing-side-and-centre-touching-parts)
- [9. The suspension family is the reference; every other family is held to the same list](../specs/generation-spec.md#generation-9-the-suspension-family-is-the-reference-every-other-family-is-held-to-the-same-list)
- [Player-controlled generation without structural rejection gates](generation-contract.md#generation-player-controlled-generation-without-structural-rejection-gates)
- [10. Unsupported inputs are reported; movable families are in scope](generation-contract.md#generation-10-unsupported-inputs-are-reported-movable-families-are-in-scope)
- [11. A double deck bridge is built from a double deck archetype, or not at all](../specs/generation-spec.md#generation-11-a-double-deck-bridge-is-built-from-a-double-deck-archetype-or-not-at-all)
- [12. Branches organize work without blocking integration](development-contract.md#generation-12-branches-organize-work-without-blocking-integration)
- [13. Deploy coherent increments and preserve healthy assets](development-contract.md#generation-13-deploy-coherent-increments-and-preserve-healthy-assets)
- [14. Preserve each archetype's width allowance](../specs/generation-spec.md#generation-14-preserve-each-archetypes-width-allowance)
- [15. Bridge lighting is copied from the archetype as behavior](../specs/generation-spec.md#generation-15-bridge-lighting-is-copied-from-the-archetype-as-behavior)
- [16. Preserve native construction and upkeep pricing](../specs/generation-spec.md#generation-16-preserve-native-construction-and-upkeep-pricing)
- [17. Persist external dependencies as identical-CID copies owned by each bridge](persistence-contract.md#generation-17-persist-external-dependencies-as-identical-cid-copies-owned-by-each-bridge)
- [Persistence scope: generated data, references and dependency snapshots](persistence-contract.md#generation-persistence-scope-generated-data-references-and-dependency-snapshots)
- [Copy the serialized dependency graph without changing asset identity](persistence-contract.md#generation-copy-the-serialized-dependency-graph-without-changing-asset-identity)
- [Deduplicate within a bridge, never across bridges](persistence-contract.md#generation-deduplicate-within-a-bridge-never-across-bridges)
- [Ownership, self-check and acceptance](persistence-contract.md#generation-ownership-self-check-and-acceptance)
- [18. Bridge asset file ownership is determined only by b{uuid} text](persistence-contract.md#generation-18-bridge-asset-file-ownership-is-determined-only-by-buuid-text)
- [UUID reservation and mapped directories](persistence-contract.md#generation-uuid-reservation-and-mapped-directories)
- [Source input and independent output ownership](persistence-contract.md#generation-source-input-and-independent-output-ownership)
- [19. Independent native persistence and additive legacy conversion](persistence-contract.md#generation-19-independent-native-persistence-and-additive-legacy-conversion)
- [Native lifecycle and additive conversion](persistence-contract.md#generation-native-lifecycle-and-additive-conversion)
- [Creation picker ordering and categories](../specs/ui-spec.md#generation-creation-picker-ordering-and-categories)
- [Full published source mod names](../specs/ui-spec.md#generation-full-published-source-mod-names)
- [Permanent creation identity](persistence-contract.md#generation-permanent-creation-identity)
- [21. Movable bridges use generated selected-road surfaces and native mechanisms](generation-contract.md#generation-21-movable-bridges-use-generated-selected-road-surfaces-and-native-mechanisms)
- [22. New bridge styles require immediate UI synchronization, generator routing and multilingual names](../specs/generation-spec.md#generation-22-new-bridge-styles-require-immediate-ui-synchronization-generator-routing-and-multilingual-names)
- [Registered-style behavior parity for testing](../specs/ui-spec.md#generation-registered-style-behavior-parity-for-testing)
- [23. Performance follows measured bottlenecks](../specs/generation-spec.md#generation-23-performance-follows-measured-bottlenecks)
- [Generation-only double-precision GPU road construction](../specs/generation-spec.md#generation-generation-only-double-precision-gpu-road-construction)
- [Reuse identical selected-road computation across LODs](../specs/generation-spec.md#generation-reuse-identical-selected-road-computation-across-lods)
- [Generation input coordinate stage](../specs/generation-spec.md#generation-generation-input-coordinate-stage)
- [Preview background execution and timing boundaries](../specs/generation-spec.md#generation-preview-background-execution-and-timing-boundaries)
- [24. Movable bridge asset size](../specs/generation-spec.md#generation-24-movable-bridge-asset-size)
- [25. Adapt sidewalk-dependent components to the actual elevated road](../specs/generation-spec.md#generation-25-adapt-sidewalk-dependent-components-to-the-actual-elevated-road)
- [Current repository checklist](development-contract.md#generation-current-repository-checklist)

<a id="material-generation-contract"></a>

## Material generation

Read the complete [native bridge instance-color requirements](../specs/material-spec.md#native-bridge-instance-colors)
when changing source palettes, placed-instance appearance, native customization UI, batch color
properties, or their persistence. The existing material and program reading scope below also applies.

Read the complete [custom shader specification](../specs/custom-shader-spec.md) for material/shader work, including its two classes, reuse order, program table and lifecycle requirements.

Read the complete [material contract](material-contract.md) and [material specification](../specs/material-spec.md) for this scope, including integrated topic details. The section routes below preserve earlier entry points.

- [Material Generation Contract](material-contract.md#material-material-generation-contract)
- [Packaged textures belong to road running surfaces](../specs/material-spec.md#material-packaged-textures-belong-to-road-running-surfaces)
- Scope and authority — [Material contract](material-contract.md#material-scope-and-authority) · [Material specification](../specs/material-spec.md#material-scope-and-authority-part-2)
- [Physical prototype-part correspondence](../specs/material-spec.md#material-physical-prototype-part-correspondence)
- [Complete material coverage of a replaced component](../specs/material-spec.md#material-complete-material-coverage-of-a-replaced-component)
- Complete material processing without propagated exceptions — [1. Material contract](material-contract.md#material-complete-material-processing-without-propagated-exceptions) · [2. Material specification](../specs/material-spec.md#material-complete-material-processing-without-propagated-exceptions-part-2) · [3. Material contract](material-contract.md#material-complete-material-processing-without-propagated-exceptions-part-3)
- [Total material routing by part and actual source](../specs/material-spec.md#material-total-material-routing-by-part-and-actual-source)
- [Source-preserving selected-road decals](../specs/material-spec.md#material-source-preserving-selected-road-decals)
- [1. Full reuse of original materials must create no new materials](../specs/material-spec.md#material-1-full-reuse-of-original-materials-must-create-no-new-materials)
- [Non-road materials and road composition are separate](../specs/material-spec.md#material-non-road-materials-and-road-composition-are-separate)
- [Identity and independent ownership](persistence-contract.md#material-identity-and-independent-ownership)
- [Lane-aligned wheel-track appearance](../specs/material-spec.md#material-lane-aligned-wheel-track-appearance)
- [2. Preserve source resolution and pattern scale](../specs/material-spec.md#material-2-preserve-source-resolution-and-pattern-scale)
- [Conversion preserves each sampled coordinate field](../specs/material-spec.md#material-conversion-preserves-each-sampled-coordinate-field)
- [3. Tile repeatable materials at their original density](../specs/material-spec.md#material-3-tile-repeatable-materials-at-their-original-density)
- [Reuse source mapping before producing pixels](../specs/material-spec.md#material-reuse-source-mapping-before-producing-pixels)
- [Prototype-supported road surfaces must tile](../specs/material-spec.md#material-prototype-supported-road-surfaces-must-tile)
- [Remove embedded road markings at every LOD](../specs/material-spec.md#material-remove-embedded-road-markings-at-every-lod)
- [Integer-grid mip resampling and bounded two-period storage](../specs/material-spec.md#material-integer-grid-mip-resampling-and-bounded-two-period-storage)
- [Offline source-atlas repeat materials](../specs/material-spec.md#material-offline-source-atlas-repeat-materials)
- [No full-road pattern expansion](../specs/material-spec.md#material-no-full-road-pattern-expansion)
- [Independent material-layer sampling](../specs/material-spec.md#material-independent-material-layer-sampling)
- [Period-detection error tolerance](../specs/material-spec.md#material-period-detection-error-tolerance)
- [4. Persist constant reusable materials before runtime](../specs/material-spec.md#material-4-persist-constant-reusable-materials-before-runtime)
- [Meaning of precomposition](material-contract.md#material-meaning-of-precomposition)
- [Corresponding native road materials for movable objects](../specs/material-spec.md#material-corresponding-native-road-materials-for-movable-objects)
- [Independent persisted rendering without runtime synchronization](material-contract.md#material-independent-persisted-rendering-without-runtime-synchronization)
- [Current multilayer compatibility limit](../specs/material-spec.md#material-current-multilayer-compatibility-limit)
- Mod-owned precompiled material programs — [1. Material contract](material-contract.md#material-dynamically-generated-and-independently-persisted-material-shaders) · [2. Material specification](../specs/material-spec.md#material-dynamically-generated-and-independently-persisted-material-shaders-part-2) · [3. Material contract](material-contract.md#material-dynamically-generated-and-independently-persisted-material-shaders-part-3) · [4. Material specification](../specs/material-spec.md#material-dynamically-generated-and-independently-persisted-material-shaders-part-4)
- [Prototype appearance composition](../specs/material-spec.md#material-prototype-appearance-composition)
- [Texture content and sampling parameters must be separate](../specs/material-spec.md#material-texture-content-and-sampling-parameters-must-be-separate)
- [Native resource implementation](../specs/material-spec.md#material-native-resource-implementation)
- 5. Per-bridge material directory and mod packaging — [Material contract](material-contract.md#material-5-per-bridge-material-directory-and-mod-packaging) · [Material specification](../specs/material-spec.md#material-5-per-bridge-material-directory-and-mod-packaging-part-2)
- [Shared immutable MidMips source cache](../specs/material-spec.md#material-shared-immutable-midmips-source-cache)
- Packaging and source resolution — [1. Material contract](material-contract.md#material-packaging-and-source-resolution) · [2. Persistence contract](persistence-contract.md#material-packaging-and-source-resolution-part-2) · [3. Material contract](material-contract.md#material-packaging-and-source-resolution-part-3)
- [6. Verification](material-contract.md#material-6-verification)
- [Prototype-owned mechanism wear, including fixed ends](../specs/material-spec.md#material-prototype-owned-mechanism-wear-including-fixed-ends)
- [Stable projected coverage and preview precision](../specs/material-spec.md#material-stable-projected-coverage-and-preview-precision)
- [Projected chart coverage across mips](../specs/material-spec.md#material-projected-chart-coverage-across-mips)
- [Prepared material discovery boundary](material-contract.md#material-prepared-material-discovery-boundary)
- [Missing optional content and virtual textures](material-contract.md#material-missing-optional-content-and-virtual-textures)

<a id="movable-bridges-contract"></a>

## Movable bridges

Read the complete [movable contract](movable-contract.md) and [movable specification](../specs/movable-spec.md) for this scope, including integrated topic details. The section routes below preserve earlier entry points.

- [Movable bridge generation contract](movable-contract.md#movable-movable-bridge-generation-contract)
- [Packaged textures belong to road running surfaces](../specs/movable-spec.md#movable-packaged-textures-belong-to-road-running-surfaces)
- [No special road-width adaptation](../specs/movable-spec.md#movable-no-special-road-width-adaptation)
- [Contents](movable-contract.md#movable-contents)
- 1. Authority, scope and implementation status — [Movable contract](movable-contract.md#movable-1-authority-scope-and-implementation-status) · [Movable specification](../specs/movable-spec.md#movable-1-authority-scope-and-implementation-status-part-2)
- [Implementation status and evidence](movable-contract.md#movable-implementation-status-and-evidence)
- [2. Required architecture](movable-contract.md#movable-2-required-architecture)
- [General generation flow](../specs/movable-spec.md#movable-general-generation-flow)
- Non-moving parts follow the general bridge generation contract — [Movable contract](movable-contract.md#movable-non-moving-parts-follow-the-general-bridge-generation-contract) · [Movable specification](../specs/movable-spec.md#movable-non-moving-parts-follow-the-general-bridge-generation-contract-part-2)
- 3. Archetype evidence and immutable mechanism data — [1. Movable specification](../specs/movable-spec.md#movable-3-archetype-evidence-and-immutable-mechanism-data) · [2. Movable contract](movable-contract.md#movable-3-archetype-evidence-and-immutable-mechanism-data-part-2) · [3. Movable specification](../specs/movable-spec.md#movable-3-archetype-evidence-and-immutable-mechanism-data-part-3)
- [Source-face coverage and prevention of missing structure](../specs/movable-spec.md#movable-source-face-coverage-and-prevention-of-missing-structure)
- [4. Resolve the selected road before mapping](../specs/movable-spec.md#movable-4-resolve-the-selected-road-before-mapping)
- [5. Per-archetype mapping and the six-lane example](../specs/movable-spec.md#movable-5-per-archetype-mapping-and-the-six-lane-example)
- [Six-lane reference case](../specs/movable-spec.md#movable-six-lane-reference-case)
- [6. Network conversion and placement](../specs/movable-spec.md#movable-6-network-conversion-and-placement)
- [Mechanism placement and ordinary supports](../specs/movable-spec.md#movable-mechanism-placement-and-ordinary-supports)
- [7. Convert the closed-pose road into persistent object geometry](../specs/movable-spec.md#movable-7-convert-the-closed-pose-road-into-persistent-object-geometry)
- [Integrated paint and receiver geometry](../specs/movable-spec.md#movable-integrated-paint-and-receiver-geometry)
- [Selected-road sidewalk composition](../specs/movable-spec.md#movable-selected-road-sidewalk-composition)
- [Material selection, projection and render batches](../specs/movable-spec.md#movable-material-selection-projection-and-render-batches)
- [8. Skeletons, animation and attachments](../specs/movable-spec.md#movable-8-skeletons-animation-and-attachments)
- [Attachment anchors in measured gaps](../specs/movable-spec.md#movable-attachment-anchors-in-measured-gaps)
- [9. Waterway and traffic compatibility](../specs/movable-spec.md#movable-9-waterway-and-traffic-compatibility)
- [10. Lift, rail, pedestrian and double-deck variants](../specs/movable-spec.md#movable-10-lift-rail-pedestrian-and-double-deck-variants)
- [11. Persistence, failures and compatibility](persistence-contract.md#movable-11-persistence-failures-and-compatibility)
- [Minimal native Prefab graph and unlocks](../specs/movable-spec.md#movable-minimal-native-prefab-graph-and-unlocks)
- Native serialization and reader compatibility — [1. Persistence specification](../specs/persistence-spec.md#movable-native-serialization-and-reader-compatibility) · [2. Movable contract](movable-contract.md#movable-native-serialization-and-reader-compatibility-part-2) · [3. Persistence specification](../specs/persistence-spec.md#movable-native-serialization-and-reader-compatibility-part-3)
- Failure handling and compatibility — [Movable contract](movable-contract.md#movable-failure-handling-and-compatibility) · [Movable specification](../specs/movable-spec.md#movable-failure-handling-and-compatibility-part-2)
- [Total asset footprint](../specs/movable-spec.md#movable-total-asset-footprint)
- [12. Integration and update scope](movable-contract.md#movable-12-integration-and-update-scope)
- [Preview and performance](../specs/preview-spec.md#movable-preview-and-performance)
- Stage timing and parallel execution — [Movable contract](movable-contract.md#movable-stage-timing-and-parallel-execution) · [Movable specification](../specs/movable-spec.md#movable-stage-timing-and-parallel-execution-part-2)
- 13. Acceptance and completion criteria — [Movable specification](../specs/movable-spec.md#movable-13-acceptance-and-completion-criteria) · [Movable contract](movable-contract.md#movable-13-acceptance-and-completion-criteria-part-2)
- 14. Evidence references and maintenance — [1. Movable contract](movable-contract.md#movable-14-evidence-references-and-maintenance) · [2. Movable specification](../specs/movable-spec.md#movable-14-evidence-references-and-maintenance-part-2) · [3. Movable contract](movable-contract.md#movable-14-evidence-references-and-maintenance-part-3)
- 15. Observed failures and mandatory prevention — [Movable specification](../specs/movable-spec.md#movable-15-observed-failures-and-mandatory-prevention) · [Movable contract](movable-contract.md#movable-15-observed-failures-and-mandatory-prevention-part-2)
- [16. Generation pipeline and source map](../specs/movable-spec.md#movable-16-generation-pipeline-and-source-map)
- [17. Material families, UV density and texture ownership](../specs/movable-spec.md#movable-17-material-families-uv-density-and-texture-ownership)
- [Noexcept material routing and separate deck/head branches](../specs/movable-spec.md#movable-noexcept-material-routing-and-separate-deckhead-branches)
- [Non-road reuse and road composition](../specs/movable-spec.md#movable-non-road-reuse-and-road-composition)
- [Preserve original UV projection and mapping mode](../specs/movable-spec.md#movable-preserve-original-uv-projection-and-mapping-mode)
- [Native network context and independent sampling axes](../specs/movable-spec.md#movable-native-network-context-and-independent-sampling-axes)
- [Offline repeat materials instead of period seams](../specs/movable-spec.md#movable-offline-repeat-materials-instead-of-period-seams)
- [18. Marking layout, mesh and native material](../specs/movable-spec.md#movable-18-marking-layout-mesh-and-native-material)
- [19. Common motion, stacking, visibility and underside](../specs/movable-spec.md#movable-19-common-motion-stacking-visibility-and-underside)
- [20. LOD, topology and prototype-specific extension](../specs/movable-spec.md#movable-20-lod-topology-and-prototype-specific-extension)
- [21. Preview, native persistence and failures](movable-contract.md#movable-21-preview-native-persistence-and-failures)
- 22. Performance and diagnostic requirements — [1. Movable specification](../specs/movable-spec.md#movable-22-performance-and-diagnostic-requirements) · [2. Movable contract](movable-contract.md#movable-22-performance-and-diagnostic-requirements-part-2) · [3. Movable specification](../specs/movable-spec.md#movable-22-performance-and-diagnostic-requirements-part-3) · [4. Movable contract](movable-contract.md#movable-22-performance-and-diagnostic-requirements-part-4)
- [23. Acceptance and contributor checklist](movable-contract.md#movable-23-acceptance-and-contributor-checklist)
- [Preserve partitioned road triangles](../specs/movable-spec.md#movable-preserve-partitioned-road-triangles)
- [Native persistence layout](../specs/persistence-spec.md#movable-native-persistence-layout)
- [24. Track geometry, overhead supply and material selection](../specs/movable-spec.md#movable-24-track-geometry-overhead-supply-and-material-selection)
- [24.1 Track geometry and ownership](../specs/movable-spec.md#movable-241-track-geometry-and-ownership)
- [24.2 Overhead supply and support placement](../specs/movable-spec.md#movable-242-overhead-supply-and-support-placement)
- [24.3 Material selection order](../specs/movable-spec.md#movable-243-material-selection-order)
- [Native track material conversion](../specs/movable-spec.md#movable-native-track-material-conversion)
- [24.4 Acceptance coverage](movable-contract.md#movable-244-acceptance-coverage)
- [24.5 Surface-material implementation](../specs/movable-spec.md#movable-245-surface-material-implementation)
- [24.6 Native texel density on every movable component](../specs/movable-spec.md#movable-246-native-texel-density-on-every-movable-component)
- [Prototype-owned mechanism wear, including fixed ends](../specs/movable-spec.md#movable-prototype-owned-mechanism-wear-including-fixed-ends)

<a id="movable-runtime-invariants"></a>

## Movable bridge runtime invariants

- [Movable runtime invariants](movable-contract.md#movable-runtime-movable-runtime-invariants)
- Runtime invariants — [1. Movable contract](movable-contract.md#movable-runtime-runtime-invariants) · [2. Movable specification](../specs/movable-spec.md#movable-runtime-runtime-invariants-part-2) · [3. Movable contract](movable-contract.md#movable-runtime-runtime-invariants-part-3) · [4. Movable specification](../specs/movable-spec.md#movable-runtime-runtime-invariants-part-4) · [5. Movable contract](movable-contract.md#movable-runtime-runtime-invariants-part-5) · [6. Movable specification](../specs/movable-spec.md#movable-runtime-runtime-invariants-part-6) · [7. Movable contract](movable-contract.md#movable-runtime-runtime-invariants-part-7) · [8. Movable specification](../specs/movable-spec.md#movable-runtime-runtime-invariants-part-8) · [9. Movable contract](movable-contract.md#movable-runtime-runtime-invariants-part-9) · [10. Persistence contract](persistence-contract.md#movable-runtime-runtime-invariants-part-10) · [11. Movable contract](movable-contract.md#movable-runtime-runtime-invariants-part-11)

<a id="former-contract-index"></a>

## Specialist topics

- [Contract documents](documentation-contract.md#contract-index-contract-documents)
- [Contents](documentation-contract.md#contract-index-contents)
- [Current material capability boundary](material-contract.md#contract-index-current-material-capability-boundary)
- [Shared sidewalk requirements](../specs/generation-spec.md#contract-index-shared-sidewalk-requirements)
- Specialist contracts — [1. Documentation contract](documentation-contract.md#contract-index-specialist-contracts) · [2. Material specification](../specs/material-spec.md#contract-index-specialist-contracts-part-2) · [3. Documentation contract](documentation-contract.md#contract-index-specialist-contracts-part-3) · [4. Generation specification](../specs/generation-spec.md#contract-index-specialist-contracts-part-4) · [5. Documentation contract](documentation-contract.md#contract-index-specialist-contracts-part-5)
- [Measured fixed-bridge rules](documentation-contract.md#contract-index-measured-fixed-bridge-rules)
- [Style registration and UI](../specs/ui-spec.md#contract-index-style-registration-and-ui)
- [Implementation records](documentation-contract.md#contract-index-implementation-records)
- Documentation language and evidence labels — [Constitution](../constitution.md#contract-index-documentation-language-and-evidence-labels) · [Documentation contract](documentation-contract.md#contract-index-documentation-language-and-evidence-labels-part-2) · [Persistence specification](../specs/persistence-spec.md#contract-index-documentation-language-and-evidence-labels-part-3) · [Material contract](material-contract.md#contract-index-documentation-language-and-evidence-labels-part-4)

<a id="documentation-index"></a>

## Documentation requirements

- [Project documentation](documentation-contract.md#documentation-index-project-documentation)
- [Directory](documentation-contract.md#documentation-index-directory)
- Current requirements — [Documentation contract](documentation-contract.md#documentation-index-current-requirements) · [Material specification](../specs/material-spec.md#documentation-index-current-requirements-part-2) · [Material evidence](../archive/audits/documentation-material-evidence.md#documentation-index-current-requirements-part-3)
- [Workflow design](documentation-contract.md#documentation-index-workflow-design)
- [Research and implementation evidence](documentation-contract.md#documentation-index-research-and-implementation-evidence)
- [Reading a single-style report](documentation-contract.md#documentation-index-reading-a-single-style-report)

<a id="movable-sections-16-24"></a>

## Movable sections 16–24

Read each of these relocated sections, including all their linked companion fragments.

- [16. Generation pipeline and source map](../specs/movable-spec.md#movable-16-generation-pipeline-and-source-map)
- [17. Material families, UV density and texture ownership](../specs/movable-spec.md#movable-17-material-families-uv-density-and-texture-ownership)
- [Noexcept material routing and separate deck/head branches](../specs/movable-spec.md#movable-noexcept-material-routing-and-separate-deckhead-branches)
- [Non-road reuse and road composition](../specs/movable-spec.md#movable-non-road-reuse-and-road-composition)
- [Preserve original UV projection and mapping mode](../specs/movable-spec.md#movable-preserve-original-uv-projection-and-mapping-mode)
- [Native network context and independent sampling axes](../specs/movable-spec.md#movable-native-network-context-and-independent-sampling-axes)
- [Offline repeat materials instead of period seams](../specs/movable-spec.md#movable-offline-repeat-materials-instead-of-period-seams)
- [18. Marking layout, mesh and native material](../specs/movable-spec.md#movable-18-marking-layout-mesh-and-native-material)
- [19. Common motion, stacking, visibility and underside](../specs/movable-spec.md#movable-19-common-motion-stacking-visibility-and-underside)
- [20. LOD, topology and prototype-specific extension](../specs/movable-spec.md#movable-20-lod-topology-and-prototype-specific-extension)
- [21. Preview, native persistence and failures](movable-contract.md#movable-21-preview-native-persistence-and-failures)
- 22. Performance and diagnostic requirements — [1. Movable specification](../specs/movable-spec.md#movable-22-performance-and-diagnostic-requirements) · [2. Movable contract](movable-contract.md#movable-22-performance-and-diagnostic-requirements-part-2) · [3. Movable specification](../specs/movable-spec.md#movable-22-performance-and-diagnostic-requirements-part-3) · [4. Movable contract](movable-contract.md#movable-22-performance-and-diagnostic-requirements-part-4)
- [23. Acceptance and contributor checklist](movable-contract.md#movable-23-acceptance-and-contributor-checklist)
- [Preserve partitioned road triangles](../specs/movable-spec.md#movable-preserve-partitioned-road-triangles)
- [Native persistence layout](../specs/persistence-spec.md#movable-native-persistence-layout)
- [24. Track geometry, overhead supply and material selection](../specs/movable-spec.md#movable-24-track-geometry-overhead-supply-and-material-selection)
- [24.1 Track geometry and ownership](../specs/movable-spec.md#movable-241-track-geometry-and-ownership)
- [24.2 Overhead supply and support placement](../specs/movable-spec.md#movable-242-overhead-supply-and-support-placement)
- [24.3 Material selection order](../specs/movable-spec.md#movable-243-material-selection-order)
- [Native track material conversion](../specs/movable-spec.md#movable-native-track-material-conversion)
- [24.4 Acceptance coverage](movable-contract.md#movable-244-acceptance-coverage)
- [24.5 Surface-material implementation](../specs/movable-spec.md#movable-245-surface-material-implementation)
- [24.6 Native texel density on every movable component](../specs/movable-spec.md#movable-246-native-texel-density-on-every-movable-component)
- [Prototype-owned mechanism wear, including fixed ends](../specs/movable-spec.md#movable-prototype-owned-mechanism-wear-including-fixed-ends)

The repository documentation-language requirement continues in [English documentation](../constitution.md#repository-documentation-language-and-format-part-2).
