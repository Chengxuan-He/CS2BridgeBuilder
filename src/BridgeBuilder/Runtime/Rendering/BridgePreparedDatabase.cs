using System;
using System.Linq;
using System.Threading.Tasks;
using Colossal.IO.AssetDatabase;

namespace BridgeBuilder.Runtime;

// Owned on the main thread. Native registration notifies subscribers after
// insertion, so even a failed task may leave a globally reachable database.
internal sealed class BridgePreparedDatabase
{
    private ILocalAssetDatabase? _active, _pending;
    private Task? _registration;
    private Task<bool>? _removal;
    private bool _busy;

    internal ILocalAssetDatabase Open(Func<ILocalAssetDatabase> create)
    {
        if (_active != null) return _active;
        if (_busy) throw new InvalidOperationException("Reentrant prepared database operation.");
        _busy = true;
        try
        {
            if (_pending != null && _registration == null) Detach(false);
            if (_pending == null)
            {
                var registry = AssetDatabase.global;
                _pending = create();
                try { _registration = registry.RegisterDatabase(_pending); }
                catch (Exception failure) { Rollback(failure); throw; }
            }

            // The only native await is its registry lock. Never block generation
            // or dispatch Unity work to a worker while the lock is occupied.
            if (!_registration!.IsCompleted) throw Pending("registration");
            try { FinishRegistration(); }
            catch (Exception failure) { Rollback(failure); throw; }
            _active = _pending;
            _pending = null;
            return _active!;
        }
        finally { _busy = false; }
    }

    private void FinishRegistration()
    {
        var task = _registration!;
        _registration = null;
        task.GetAwaiter().GetResult();
    }

    private void Rollback(Exception failure)
    {
        try { Detach(false); }
        catch (Exception cleanup) { throw new AggregateException(failure, cleanup); }
    }

    // Only called on mod disposal, when no later request can be assumed.
    // Finish outstanding native calls here, as in AssetDatabase.Dispose.
    internal void Close()
    {
        if (_busy) throw new InvalidOperationException("Reentrant prepared database operation.");
        if (_active == null && _pending == null) return;
        _busy = true;
        try
        {
            _pending ??= _active;
            _active = null;
            if (_registration != null)
            {
                if (!_registration.IsCompleted) Mod.Log.Warn("Native prepared database registration still pending at shutdown.");
                try { FinishRegistration(); }
                catch (Exception failure)
                {
                    try { Detach(true); }
                    catch (Exception cleanup) { throw new AggregateException(failure, cleanup); }
                    throw;
                }
            }
            Detach(true);
        }
        finally { _busy = false; }
    }

    private void Detach(bool shutdown)
    {
        var database = _pending!;
        // Global disposal also disposes its registered databases. Do not
        // recreate the singleton or dispose a registered handle twice.
        if (!AssetDatabase.exists)
        {
            _pending = null;
            _removal = null;
            return;
        }
        var registry = AssetDatabase.global;
        _removal ??= registry.UnregisterDatabase(database);
        if (!_removal.IsCompleted)
        {
            if (!shutdown) throw Pending("removal");
            Mod.Log.Warn("Native prepared database removal still pending at shutdown.");
        }
        var task = _removal;
        _removal = null;
        // Native false means absent. Confirm before disposal if an API
        // implementation declined a removal while keeping the handle.
        if (!task.GetAwaiter().GetResult() && registry.databases.Any(item => ReferenceEquals(item, database)))
            throw new InvalidOperationException("Native prepared database removal was declined.");
        database.Dispose();
        _pending = null;
    }

    private static InvalidOperationException Pending(string phase) =>
        new($"Native prepared database {phase} pending.");
}
