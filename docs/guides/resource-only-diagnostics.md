# Resource-only bridge diagnostics

Use this explicit observation mode for an intermittent missing-resource or default-material
report. It does not change resource readiness or repair an asset. A capture from a healthy
session is a baseline, not evidence of the failing session's state.

Create `ModsData/BridgeBuilder/RenderDiagnostics/request.json` beneath the game's persistent
data directory. Supply a fresh UUID and the affected saved bridge's exact owner identifier:

```json
{
  "requestId": "00000000-0000-0000-0000-000000000001",
  "owner": "b00000000-0000-0000-0000-000000000002",
  "captureCount": 2,
  "intervalSeconds": 15,
  "resourcesOnly": true
}
```

Replace both example identifiers. The existing request boundary accepts 1–8 observations
and 5–120 seconds between observations. The diagnostic pump checks requests every 15 seconds,
so an interval shorter than that does not increase its polling frequency. No camera positioning
or GPU capture is required. Each observation records at most 256 owner render prefabs,
1,024 surface slots and 512 matching native batches; a reached limit is explicitly recorded.

Verify the installed implementation before arming a request: the DLL must contain the
`resourcesOnly` request field and `CaptureRequestedResources` method, and its MVID must match
the startup build identity. An older DLL can ignore an unknown JSON field and perform ordinary
GPU capture instead. A successful resources-only run emits `*-resources.txt` and a completion
JSON retaining `resourcesOnly: true`, not GPU images. Use the actual compiler exit status and
new compiled metadata; a pre-existing output file is not evidence of a successful build.

Results appear in `RenderDiagnostics/<requestId>/<number>-resources.txt`, followed by
`complete.json` after the last successful write. They identify saved render/surface references,
resolved providers, existing data/object state, template availability, already-created native
fallback identity, VT reservation/registration identities and current batch material identity.
An unloaded descriptor's template lookup is not attempted. Exact inspected native private fields
are used only to observe existing instances; the fallback getter is deliberately not called
because it can create the resource being diagnosed.

This mode bypasses the ordinary material-property, source-color and GPU-readback diagnostics.
It does not call resource Load/Unload, register resources, retry failed loads, modify material
properties or write bridge/city assets. It does not disable ordinary game saving or authorize
self-check changes. The optional startup `readOnlyAssets` diagnostic latch remains a separate
existing mechanism. Keep the request's UUID distinct from earlier completed requests.

Preserve the failed session's `Player.log`, `Logs/FileSystem.log` and `Logs/BridgeBuilder.log`
before restarting; a later successful load cannot explain an earlier fallback. Record whether
the captured session actually displayed the fault. Remove the request after collection; the
current session retains the completed resource-only selection until a different explicit request
or system reload, and does not resume property inspection merely because the file disappeared.

For an actual failure in an already-running supported session, use a new UUID and the affected
owner rather than restarting or reusing an earlier completed request. Do not leave repeating
capture jobs armed. A native template named `Default` is not automatically the fallback material;
compare the recorded identities. Interpret active and pre-reserved VT slots together under the
[surface lease lifecycle](../specs/preview-spec.md#surface-lease-lifecycle).

Follow the [native resource ownership contract](../contracts/preview-contract.md#materials-and-temporary-resource-ownership)
and [player-save isolation](../constitution.md#city-save-isolation). Never replace missing evidence
with guessed colors, timing delays, forced reloads or a claim that diagnosis repaired the bug.
