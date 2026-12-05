# Logging failure recovery

## Scope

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

## Verification

Exercise the actual patch with a compatible managed fixture: successful writes, absent writer,
non-null-writer null reference, unrelated exceptions, message braces and Unicode, supplied exception,
default-sink failure, both sinks failing, recursive fallback, concurrent callers and unpatching.
Check the installed native method/field shape independently. Fixture execution is not evidence of
GDK binary equivalence or in-game crash reproduction.
