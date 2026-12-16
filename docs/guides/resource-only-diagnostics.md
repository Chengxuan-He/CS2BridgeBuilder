# Resource-only bridge diagnostics

Use a Debug build for this procedure. Release builds ignore capture requests,
including the read-only asset switch. An existing request file does not protect assets
in Release. Remove stale requests before switching back to Debug.

Use this explicit observation mode for an intermittent missing-resource or default-material
report. It does not change resource readiness or repair an asset. A capture from a healthy
session provides a baseline. Diagnose a reported failure from the affected session.

## Identify the running build

Preserve the affected session's `Player.log`, `Logs/FileSystem.log` and `Logs/BridgeBuilder.log`
before restarting. Record whether the session actually displayed the fault. Check the
installed DLL for the `resourcesOnly` request field and `CaptureRequestedResources`
method before arming a request. An older DLL can ignore an unknown JSON field and
perform ordinary GPU capture instead.

Compare the `BridgeBuilder loaded (build …)` entry with the first 12 hexadecimal
characters of the installed DLL's module version ID, without hyphens, as produced by
[BuildStamp](../../src/BridgeBuilder/Mod.cs). The log contains only this prefix.
If the stamp is `unknown` or differs, resolve the loaded installation first.
When checking a local build, verify compiler exit status and fresh assembly metadata.

## Request observations

In the affected running session, prepare the complete JSON in a temporary file before
publishing it as `ModsData/BridgeBuilder/RenderDiagnostics/request.json` beneath the
game's persistent data directory. First check for another active request. Replacing an
unfinished request cancels it. Supply a fresh UUID and the saved bridge's exact owner.

```json
{
  "requestId": "00000000-0000-0000-0000-000000000001",
  "owner": "b00000000-0000-0000-0000-000000000002",
  "captureCount": 2,
  "intervalSeconds": 15,
  "resourcesOnly": true
}
```

Replace both example identifiers. The [request reader](../../src/BridgeBuilder/Systems/BridgeGenerationSystem.MaterialDiagnostics.cs)
accepts 1–8 observations and intervals of 5–120 seconds. Save the request before
loading the city or open Bridge Builder after saving it. If the panel is already
open, close and reopen it. Loading and explicit refreshes check for a changed
timestamp once. No background poll occurs. Check the output directory for evidence.
The reader normalizes the request UUID to the hyphenated form and skips a repeated request ID
or a folder with a completion or failure marker. No camera positioning is required.

## Verify the output

Results appear in `RenderDiagnostics/<requestId>/<number>-resources.txt`, followed by
`complete.json` after all requested observations were written successfully. If a write fails or
the request is cancelled, look for `failed.json` and the associated log warnings. A destination
error can prevent both markers. Keep partial observations separate from successful results and
use a fresh request UUID for a retry. See the [diagnostic completion rules](../specs/logging-spec.md#render-diagnostic-isolation).

Verify that `complete.json` retains `"resourcesOnly": true`. Expect text observations
without GPU images. Read the recorded owner, frame, capture number and counts. The
[observer](../../src/BridgeBuilder/Systems/BridgeGenerationSystem.ResourceDiagnostics.cs)
records at most 256 render prefabs, 1,024 surface slots and 512 matching native batches.
Check for limit markers, `resolution=null` and `resolutionError`. A completed file set
can contain unresolved slots or zero matching batches.

## Interpret the observations

The observations identify saved render/surface references,
resolved providers, existing data/object state, template availability, already-created native
fallback identity, VT reservation/registration identities and current batch material identity.
An unloaded descriptor's template lookup is not attempted. Exact inspected native private fields
are used only to observe existing instances; the fallback getter is deliberately not called
because it can create the resource being diagnosed.

This mode bypasses the ordinary material-property, source-color and GPU-readback diagnostics.
It does not call resource Load/Unload, register resources, retry failed loads, modify material
properties or write bridge/city assets. It does not disable ordinary game saving or authorize
self-check changes. The separate [startup latch](../../src/BridgeBuilder/Runtime/Rendering/BridgeRenderDiagnosticSession.cs)
reads `readOnlyAssets` when the mod loads. If enabled with valid identifiers, it suspends
bridge self-check migration, recovery and deferred deletion until the next mod load
without that request. A live resource observation does not need this setting.

After collecting the evidence, remove only your request file. To cancel an active
request, remove it and reopen the panel to trigger a refresh. A separate source-color
request can continue independently. Use a new request UUID for the next capture.

Do not leave repeating capture jobs armed. Compare the recorded identities before
identifying a native template named `Default` as the fallback material. Interpret active
and pre-reserved VT slots together under the
[surface lease lifecycle](../specs/preview-spec.md#surface-lease-lifecycle).

Follow the [native resource ownership contract](../contracts/preview-contract.md#materials-and-temporary-resource-ownership)
and [player-save isolation](../constitution.md#city-save-isolation). Never replace missing evidence
with guessed colors, timing delays, forced reloads or a claim that diagnosis repaired the bug.
