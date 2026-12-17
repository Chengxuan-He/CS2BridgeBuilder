# Publishing

Use the [publishing information entry](information-entry.md) to prepare listing fields and
the [release procedure](../guides/development-release-procedures.md#repository-release-workflow)
for an authorized release. Historical records below describe individual candidates and releases.

## Publishing description languages

Read the complete [metadata specification](../specs/metadata-spec.md) before preparing or
changing a release or online description. It covers language order, official mod titles,
versioning and incremental edits to the published template.

## Preparation and release records

The [manual pre-release round](../contracts/reading-map.md#cross-environment-testing-contract)
covers all locally testable cases. For unavailable external environments, follow
[local coverage and delivery](../specs/cross-environment-spec.md#local-coverage-and-delivery).

| Preparation material | Purpose |
| --- | --- |
| [Bridge Builder](mod-description.md) | Maintained player-facing description in English, Simplified Chinese and Traditional Chinese |
| [SDK draft](PublishConfiguration.draft.xml) | Listing fields and a copy of the maintained description for staging |
| [Cover](Thumbnail.png) and [image brief](image-brief.md) | Existing thumbnail and plan for screenshots |
| [Local staging script](../../tools/StageRelease.ps1) | Builds a candidate and copies the description, draft and thumbnail beside its content |
| [Package size](paradox-package-size.md) | Reproduce and report the complete SDK ZIP size |

## Recorded Paradox Mods releases

The revision numbers link to local publication records. Check each record for its verification
scope and installation evidence.

| Version | Revision | English changelog |
| --- | --- | --- |
| 26.12.17 | [30](release-26-12-17.md) | [26.12.17 text](Changelog-26.12.17.txt) |
| 26.12.16 | [29](release-26-12-16.md) | [26.12.16 text](Changelog-26.12.16.txt) |
| 26.12.13 | [28](release-26-12-13.md) | [26.12.13 text](Changelog-26.12.13.txt) |
| 26.12.9 | [27](release-26-12-9.md) | [26.12.9 text](Changelog-26.12.9.txt) |
| 26.12.8 | [26](release-26-12-8.md) | [26.12.8 text](Changelog-26.12.8.txt) |
| 26.12.6 | [25](release-26-12-6.md) | [26.12.6 text](Changelog-26.12.6.txt) |
| 26.11.20 | [24](release-26-11-20.md) | [26.11.20 text](Changelog-26.11.20.txt) |
| 26.11.19 | [23](release-26-11-19.md) | [26.11.19 text](Changelog-26.11.19.txt) |
| 26.11.18 | [22](release-26-11-18.md) | [26.11.18 text](Changelog-26.11.18.txt) |
| 26.11.16 | [21](release-26-11-16.md) | [26.11.16 text](Changelog-26.11.16.txt) |
| 26.11.14 | [20](release-26-11-14.md) | [26.11.14 text](Changelog-26.11.14.txt) |
| 26.11.12a | [19](release-26-11-12a.md) | [26.11.12a text](Changelog-26.11.12a.txt) |
| 26.11.12 | [18](release-26-11-12.md) | [26.11.12 text](Changelog-26.11.12.txt) |

[26.11.18a](release-26-11-18a.md) and its [changelog](Changelog-26.11.18a.txt) were prepared
between revisions 22 and 23. The [26.11.19 status](release-26-11-19.md#status) confirms
that 26.11.18a was never published.

## Earlier notes and candidates

These entries include source releases, candidate checks and standalone changelogs. A version
label alone does not establish a Paradox Mods publication.

| Version | Available material |
| --- | --- |
| 26.10.13 | [Notes](release-26-10-13.md) |
| 26.10.8a | [Notes](release-26-10-8a.md) |
| 26.10.8 | [Notes](release-26-10-8.md) |
| 26.10.7b | [Notes](release-26-10-7b.md) |
| 26.10.7a | [Notes](release-26-10-7a.md) |
| 26.10.7 | [Standalone changelog](Changelog-26.10.7.txt) |
| 26.10.6 | [Notes](release-26-10-6.md) and [changelog](Changelog-26.10.6.txt) |
| 26.10.4 | [Notes](release-26-10-4.md) and [changelog](Changelog-26.10.4.txt) |
| 26.10.3 | [Notes](release-26-10-3.md) |
| 26.10.2 | [Notes](release-26-10-2.md) |
| 26.9.30 | [Source release](release-26-9-30.md) |
| 26.9.29 | [Notes](release-26-9-29.md) |
| 26.9.28 | [Notes](release-26-9-28.md) |
| 26.9.25 | [Notes](release-26-9-25.md) |
| 26.9.23 | [Release candidate](release-26-9-23.md) and [historical toolchain readiness](environment-readiness.md) |

