using BridgeBuilder.Runtime;
using Game.SceneFlow;
using HarmonyLib;
using Unity.Entities;

internal static class SaveNotificationChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var tasks = Colossal.TaskManager.instance;
        var game = GameManager.instance;
        var previous = World.DefaultGameObjectInjectionWorld;
        var serializer = new Game.Serialization.SaveGameSystem();
        World.DefaultGameObjectInjectionWorld = new World { IsCreated = true, Save = serializer };
        Task<bool> Save(string name, Task<bool> operation, bool inlineEnd = false)
            => game.Save(name, new(), null!, new(operation, inlineEnd));
        BridgeDeferredRemoval.Initialize();
        BridgeDeferredRemoval.MappingsReady();
        BridgeDeferredRemoval.Resume();
        try
        {
            check(Harmony.Before != null && Harmony.After != null, "the observer attaches to the actual save signature");
            var unrelated = new TaskCompletionSource<bool>();
            tasks.SaveLoadGame = unrelated.Task;
            var recovery = new TaskCompletionSource<bool>();
            check(ReferenceEquals(Save("SaveRecovery", recovery.Task), recovery.Task),
                "observing a direct recovery save leaves its task unchanged");
            unrelated.SetResult(true);
            BridgeDeferredRemoval.WorldChanging();
            check(BridgeDeferredRemoval.Saving, "an unrelated load or overwrite prompt cannot release an active recovery save");
            game.Saving(false, "SaveRecovery");
            check(BridgeDeferredRemoval.Saving, "end notification cannot release a still-running native finally");
            recovery.SetResult(true);
            check(!BridgeDeferredRemoval.Saving, "direct recovery releases at its own completion");

            var faulted = new TaskCompletionSource<bool>();
            tasks.SaveLoadGame = Task.CompletedTask;
            Save("manual", faulted.Task);
            check(BridgeDeferredRemoval.Saving, "save start blocks changes before serialization");
            serializer.Enabled = true;
            faulted.SetException(new IOException("missing save-end notification"));
            check(faulted.Task.IsFaulted && BridgeDeferredRemoval.Saving, "a fault does not bypass an enabled serializer");
            _ = faulted.Task.Exception;
            serializer.Enabled = false;
            check(!BridgeDeferredRemoval.Saving, "a terminated faulted save needs no subsequent save or end event");

            var first = new TaskCompletionSource<bool>();
            var second = new TaskCompletionSource<bool>();
            Save("same", first.Task);
            Save("same", second.Task);
            game.Saving(false, "same");
            first.SetResult(true);
            check(BridgeDeferredRemoval.Saving, "the first matching name cannot release another save");
            second.SetCanceled();
            check(!BridgeDeferredRemoval.Saving, "a cancelled save without notification releases its own barrier");
            Save("next", Task.FromResult(true), inlineEnd: true);
            check(!BridgeDeferredRemoval.Saving, "a normal save after cancellation does not inherit a stale wait");

            game.Saving(true, "inline");
            Save("inline", Task.FromResult(true), inlineEnd: true);
            check(BridgeDeferredRemoval.Saving, "inline completion cannot bind its returned task to an earlier same-name event");
            game.Saving(false, "inline");
            check(!BridgeDeferredRemoval.Saving, "the earlier notification releases normally");
            var inlineFault = Task.FromException<bool>(new IOException("failed before the first await"));
            Save("early", inlineFault);
            _ = inlineFault.Exception;
            check(!BridgeDeferredRemoval.Saving, "synchronous failure without an end notification does not latch the gate");

            BridgeDeferredRemoval.Stop();
            check(Harmony.Before == null && Harmony.After == null, "disposal detaches the observer");
            Harmony.Refuse = true;
            BridgeDeferredRemoval.Initialize();
            var load = new TaskCompletionSource<bool>();
            tasks.SaveLoadGame = load.Task;
            game.Saving(true, "recovery");
            load.SetResult(true);
            game.Saving(false, "unrelated");
            check(BridgeDeferredRemoval.Saving, "when observation is unavailable, an unrelated queue or end cannot release the wait");
            game.Saving(true, "recovery");
            game.Saving(false, "recovery");
            check(BridgeDeferredRemoval.Saving, "notification-only fallback preserves overlapping saves");
            game.Saving(false, "recovery");
            check(!BridgeDeferredRemoval.Saving, "paired native notifications still work without the observer");
        }
        finally
        {
            Harmony.Refuse = false;
            BridgeDeferredRemoval.Stop();
            World.DefaultGameObjectInjectionWorld = previous;
            tasks.SaveLoadGame = Task.CompletedTask;
        }
    }
}
