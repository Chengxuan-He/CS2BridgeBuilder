# Lightweight logging and failure recovery

## Scope

All Bridge Builder log producers follow this specification, including shared sources used
by this mod, console messages, diagnostic reports and strings constructed before calling
a logger. The same cost rules apply when the sink would discard the message.

## Cost and diagnostic value

- **Silence while idle.** When the mod has no work, emit no messages at any level. A timer,
  frame, unrelated network update or unchanged state is never a reason to log. Do not add
  heartbeats, periodic scans, file polls or background audits for logging. Loading, real
  player operations, outstanding work, recovery and shutdown have concrete lifetimes.
  Stop reporting as soon as the operation ends. Preserve failures that occur during it.
- **Identify the cause.** At the operation boundary record the failed action and stage,
  the relevant request, owner or input identity when available, and the actual exception
  or specific failure reason. Include the fallback or unfinished outcome when relevant.
  Preserve the underlying cause across callbacks. Never replace it with a generic success
  or infer a cause that was not observed. Report a repeated identical condition once per
  affected operation or state transition. Keep distinct failures distinguishable.
- **No independent traversal.** Logging must never initiate a walk of objects, entities,
  assets, files, buffers, dictionaries, UI elements or diagnostic records. Collect necessary
  counts, timings and representative identities inside the same loop body that performs
  functional work. Use existing scalar results at completion. A second pass using LINQ,
  reflection, a join, a worker or a deferred callback is still a separate traversal.
- **No stalls.** Keep logging lightweight. It must never block gameplay or materially
  affect frame times, memory use or throughput. Do not wait on ECS jobs, threads, locks,
  GPU transfers, disk or network operations for a log. Do not read assets, capture frames,
  serialize graphs or retain unbounded histories for reporting. Submit compact records
  through the game logger. Keep optional file output off the game thread with bounded
  pending work. A failed diagnostic must not alter gameplay, asset state, UI success,
  failure classification or file-warning decisions.

Catalogue, geometry replay, preview material, placement, color, texture, mesh and
GPU capture are Debug-only. Compile their request checks, callbacks, data extraction,
output and read-only session override out of Release. Release must ignore even a
valid leftover request. Keep ordinary preview rendering, functional material reads,
asset inspection and deletion active. Debug captures produce a requested artifact
and have a separate lifetime.
They require a concrete request. Their functional work cannot be initiated to populate
a log. Log only necessary outcomes using data already available during that work.
Complete asset sizing and exhaustive investigations belong in offline tools.

```mermaid
flowchart TD
    A[Functional event] --> B{Bridge Builder work active?}
    B -->|No| C[No diagnostic work or output]
    B -->|Yes| D[Use facts from the operation itself]
    D --> E{New actionable failure or required summary?}
    E -->|No| C
    E -->|Yes| F[Submit a compact record without waiting]
    F --> G[Continue the original operation]
```

## Production diagnostics

In one atlas composition, report only the first oversized texture unit. Avoid
formatting subsequent warnings. Preserve the size constraint for every unit.

Do not log successful preview scheduling, per-LOD timing, individual atlas pages,
GPU transfers, cache statistics, serialization timings or material preparation.
Remove their instrumentation from normal execution. Do not format routine pricing,
deck composition or successful asset registration notes. Keep meaningful fallback
and ownership details. Pass exceptions separately from stage and owner text so the
consumer can format them after admission. Keep the build identity,
actionable failure causes, inspection outcomes and deletion evidence.
A dedicated Debug build with BRIDGE_PROFILING may collect bounded stage measurements.
Never enable profiling by a timer or by detecting an installed mod. Keep explicitly
requested replay files separate from routine logging.

## Failure context and slow creation

Carry the selected style, upper and lower network IDs, direction, build action and
assigned UUID across preparation and publication. On failure, include the stage and
the first captured exception with its original stack where available. Never manufacture
a stack for a validation result. Bound input text and keep detailed exception formatting
on the logging worker. Do not retain the request or native objects for formatting.

During creation, sample the monotonic clock at existing phase boundaries. Report only
the longest phase taking at least two seconds, once at completion. This is a diagnostic
threshold, never a timeout. Wall time may include asynchronous work and native waiting.
Do not time individual assets, frames, vertices or callbacks. Fold slow-phase evidence
into a failure record when possible. Routine success remains silent.

On a ZIP failure, include the stage, selected count, and source owner when known.
Use the owner already in the active loop. Do not rescan the selection or list other
owners. A shared destination failure or a cancelled batch may have no single culprit.
Preserve the original exception type and player-facing error classification.

## Game startup rotation

On the first Bridge Builder load in each game process, rotate the following five
files under the game user data Logs directory. The game manages the first three
writers. The mod owns the last two. Leave Player.log and other channels alone.

| Current | Previous |
| --- | --- |
| BridgeBuilder.log | BridgeBuilder-prev.log |
| BridgeBuilder.SelfCheck.log | BridgeBuilder.SelfCheck-prev.log |
| BridgeBuilder.Deletion.log | BridgeBuilder.Deletion-prev.log |
| BridgeBuilder.Deletion.Shutdown.log | BridgeBuilder.Deletion.Shutdown-prev.log |
| BridgeBuilder.LoggingFallback.log | BridgeBuilder.LoggingFallback-prev.log |

Replace the previous file by renaming the current one before the first write.
If the current file is absent, leave any previous file untouched. Create current
files only on demand. Never rotate on city changes, mod reloads, shutdown or
file size. Neither file has a capacity limit. Memory queue limits still apply.

Schedule this fixed set of renames once off the game thread. Do not enumerate
the directory, read log contents, poll, copy or truncate files for rotation.
Hold normal dispatch until startup rotation finishes. A failed rename is local
to its channel. Never delete the previous file before replacement, recursively
report a rotation error or let it prevent gameplay. A direct emergency sink
cannot claim a successful write while its file is still being rotated.

## Delivery and overload

The mod's normal log channels share a bounded queue and a single on-demand consumer.
Submit an immutable message with its cause when available. Never hand a live prefab,
entity lookup, GPU buffer or UI object to the consumer. Release the worker when empty.
There is no idle flush timer. Each load starts a separate session. On unload, retire
the session without waiting for disk writes. Undelivered records may be lost. Late
callbacks must never show a dialog in a subsequent session.

Admission depends on the total pending count. Admit information up to 64 records,
warnings up to 192 and errors up to 256. This leaves space for faults during a burst.
Fold the number omitted into the next delivered record. Never wait for a free slot
or produce a second stream of overflow warnings. These ceilings do not authorize
per-frame or per-item logging. Suppress repeated conditions at the producer.

Keep native severity filtering. For mod errors write the error stream on the worker
and dispatch eligible player messages separately to the game thread. Never invoke
native editor error collectors or crash-report callbacks from the worker. Failure to
format a cause or schedule a dialog must not discard the underlying error message.
A failing sink must not recursively log its own failure.

The optional last-export report contains counters and bounded examples collected
as each outcome occurs. Keep up to four distinct warnings and four failure examples,
preserving the first failed operation and first file error even after saturation.
Write an immutable snapshot on demand, with only the latest replacement pending.
Replace the destination after closing its temporary file. A report failure may
generate a warning but must never become a creation failure or a file dialog.

## Native logging boundary

While Bridge Builder is enabled, protect the shared Colossal UnityLogger stream-write boundary,
including SceneFlow and other logger categories. This is a narrowly scoped runtime patch, not a
replacement logger or a change to game assemblies on disk. Install before Bridge Builder startup
work and remove only this patch on disposal. Native successful logging remains unchanged.

## Missing writer fallback

If Internal_WriteStream throws NullReferenceException and its stream writer is absent, preserve
the original category, level, message, supplied exception and the logging failure in a timestamped
fallback record. Use Unity's default DebugLogHandler directly, never Debug.Log, Mod.Log or the
custom handler. If that sink fails, append to Logs/BridgeBuilder.LoggingFallback.log under the
game-provided persistent root. Do not suppress the original failure unless a sink accepted the
record. Do not intercept unrelated exceptions or failures with a non-null writer. A thread-local
recursion guard prevents fallback from calling itself indefinitely.

The native Open implementation can hide the initial file-open failure. Recovery must not invent
its cause or claim the ordinary category file was written. It does not modify prefab handling,
asset recovery, severity policy or player saves. Protecting this failure is not proof that a
reported game crash has been fixed. Missing or incompatible native signatures leave the native
implementation intact and emit a direct fallback diagnostic.

This emergency recovery also serves native callers outside the mod. Its last-resort
append is synchronous when both the native writer and Unity's default handler fail.
It is never a delivery path for routine gameplay reports. Changing that boundary
requires preserving the original exception when neither sink can accept the record.

## Final shutdown records

After normal gameplay and native logging have ended, use the [deletion contract](../contracts/deletion-contract.md)
for the final local journal. Open it lazily, at most once per callback, only when
there is deletion work or a shutdown fault. Record each outcome inside the existing
cleanup loop. Do not wait for background logging, revisit owners, or create an empty
log at quit. A journal failure cannot change durable deletion intent.

## Ordinary play and explicit observation

Ordinary play must not schedule periodic diagnostic queries over notification icons,
network edges, lanes or placed objects. Do not synchronize unrelated ECS jobs to collect
evidence. Measure road widths using the native selection and the dependencies of the
lookups being read. Build detailed section and piece descriptions only for a caller
requesting a breakdown. Keep them out of the regular log and out of long-lived caches.
A failed measurement must not publish partial breakdowns.

Preserve the functional rail-seam adapter for native and Node Controller geometry batches,
including late provider loading and native failure fallback. Affected edges still need
topology selection. Do not run a separate post-lane audit or construct diagnostic strings
for rejected edges. For each geometry provider, warn once on entry into a failing stage,
keep attempting functional recovery, and rearm that warning when the stage succeeds.
Real operation failures, startup inspection, and deletion records
remain available independently of development captures.

```mermaid
flowchart TD
    A[Explicit request or lifecycle notification] --> B{New or active request?}
    B -->|Absent or finished| C[Skip diagnostic queries and capture]
    B -->|Invalid| D[Report failure and avoid per-frame retry]
    B -->|Catalogue| E[Claim once and export width details]
    E -->|Claim blocked| F[Retry on the next explicit refresh]
    B -->|Placement| G[Capture matching temporary placement for the requested pair]
    B -->|Source colors| H[Observe the named prefab independently of the camera]
    B -->|Resources only| I[Read owner resources without camera or GPU requests]
    B -->|Render| J[Attach camera for the requested capture]
    J --> K{Submission finished or cancelled?}
    K -->|No| J
    K -->|Yes| L[Detach handlers and drain submitted readbacks]
```

In Debug, read request files once on load after settling or on an explicit refresh, including
opening the management panel. A startup inspection can also claim a catalogue request.
Reopening the panel allows a new request or a cancellation to be observed. No timer,
directory watcher or change to an unrelated node should trigger a file check.

## Render diagnostic isolation

An explicit active render request is required before requesting camera buffers, reading
back pixels or saving images. Never enumerate materials for a binding log. Record requested
binding evidence only while collecting the corresponding artifact. An independent
source-color request does not arm a camera.

Optional camera and native mesh observations must contain managed failures in camera hooks,
readback submission, callbacks, resource release, diagnostic output and warning delivery.
The capture owns each requested buffer until submission fails or the callback finishes. Release
and account for it once even when the callback runs synchronously, recording fails, disposal
throws or another callback arrives. Changing worlds or replacing an unfinished request detaches
the camera and ends submission. Previously submitted callbacks retain their own request identity
and resource lifetime.

For a request UUID, `submitted.json` records the end of GPU submission only. Publish
`complete.json` only after successful observations and all associated cleanup, once no callbacks
remain. A reported unavailable optional channel is an observation. An actual readback error,
output error, cancellation before submission ends or resource release failure precludes success.
Report a failed request with `failed.json` when the destination permits. Publish terminal markers
by renaming a closed temporary file within the destination directory. Missing markers never
establish success. Resource-only observations obey the same terminal marker rules without GPU
requests. These diagnostic files do not control player saves or asset recovery.

## Verification

The [production logging review](../guides/development-release-procedures.md#production-logging-review)
is mandatory for every code release. Repeat it after correcting a violation.

Check a loaded idle world and a closed panel with unrelated network changes. Require zero
mod log records and zero diagnostic scans. Exercise success, failure, repeated failure,
cancellation and a later independent request. Verify that each real fault is attributable
and that unavailable logging cannot change the outcome. Compare actual work, allocations
and frame times separately from log bytes. A quiet file cannot establish low overhead.

Exercise [queue delivery](../../tools/QueuedLogCheck/Program.cs) with slow and failing
sinks, mixed severities, concurrent producers, rejected UI dispatch, broken exception
formatting and session replacement. Verify bounded retention and no idle worker.
Exercise the actual patch with the [managed logging fixture](../../tools/LoggingFallbackCheck/Program.cs).
Cover successful writes, absent writer,
non-null-writer null reference, unrelated exceptions, message braces and Unicode, supplied exception,
default-sink failure, both sinks failing, recursive fallback, concurrent callers and unpatching.
Check the installed native method/field shape independently. Fixture execution is not evidence of
GDK binary equivalence or in-game crash reproduction.

Exercise synchronous and asynchronous completion, repeated callbacks, cancellation, failed
submission, failed output and disposal, unavailable logging and terminal marker write or rename
failure with `tools/RenderReadbackCheck`. Test actual device callbacks separately.
