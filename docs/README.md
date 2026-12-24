# Project documentation

Start with the [architecture](architecture.md) for the module layout and the [reading map](contracts/reading-map.md) for the required scope of a change.

| Task | Where to start |
| --- | --- |
| Add a bridge style | [Contributor workflow](guides/adding-bridge-styles-with-coding-agents.md) · [Generator organization](specs/generator-spec.md) · [Style evidence](archive/bridge-styles/README.md) |
| Trace geometry and appearance | [Generation](specs/generation-spec.md) · [Movable bridges](specs/movable-spec.md) · [Materials](specs/material-spec.md) · [Preview](specs/preview-spec.md) |
| Investigate missing assets or save references | [Persistence](specs/persistence-spec.md) · [Startup self-check](specs/self-check-spec.md) · [Deletion](specs/deletion-spec.md) · [Diagnostics](guides/resource-only-diagnostics.md) |
| Change preview geometry or camera behavior | [Assembly workflow](specs/preview-spec.md#preview-3-complete-bridge-assembly) · [Camera animation](specs/preview-spec.md#shared-preview-camera-animation) · [Rendering checks](specs/preview-spec.md#preview-9-verification-and-change-scope) |
| Update the save-load announcement | [Notice and translations](specs/update-notice-spec.md) · [Publishing metadata](specs/metadata-spec.md) |
| Change bridge management | [Native interface](specs/ui-spec.md) · [Runtime reading scope](contracts/reading-map.md#runtime) |
| Verify a build or prepare a release | [Testing](specs/cross-environment-spec.md) · [Build and installation](guides/development-release-procedures.md) · [Publishing records](publishing/README.md) |

## Documentation standards

Read the [documentation standards](documentation-standards.md) before creating, editing or moving documents. They define canonical locations, evidence preservation and navigation checks.

## Constitution

The [project constitution](constitution.md) sets out governance and stable principles.

## Contracts

[Contracts](contracts/README.md) define obligations, ownership, interfaces and lifecycle guarantees.

## Specifications

[Specifications](specs/README.md) define behavior, algorithms, formats and acceptance criteria. Read each with its governing contract. Both are normative and preserve specialist exceptions. The [LOD specification](specs/lod-spec.md) is mandatory for bridge generation.

## Architecture and contributor guidance

The [architecture](architecture.md) describes the implementation. The [guides](guides/README.md) cover contributor and operator procedures. The [publishing index](publishing/README.md) distinguishes preparation material from completed releases.

## Historical evidence

The [archive](archive/README.md) groups [audits](archive/README.md#audits-and-measurements), [incident reports](archive/README.md#incident-investigations) and [implementation records](archive/README.md#implementation-and-acceptance-checkpoints). Results apply to the recorded builds and inputs. See the [local safety checks for build `20993a6c8f92`](archive/implementation/bridge-safety-20993a6c8f92.md) for the offline test scope and outstanding in-game checks.

## Reading scopes

The [reading map](contracts/reading-map.md) lists all destinations for each mandatory scope, including [documentation requirements](contracts/reading-map.md#documentation-index).
