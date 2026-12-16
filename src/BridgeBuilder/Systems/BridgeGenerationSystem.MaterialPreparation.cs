using System;
using System.Threading;
using System.Threading.Tasks;
using BridgeBuilder.Runtime;
using CS2Mods.Shared.Infrastructure;

namespace BridgeBuilder.Systems;

public partial class BridgeGenerationSystem
{
    private Task<BridgeMaterialFileSnapshot>? _materialRead;
    private CancellationTokenSource? _materialCancellation;
    private Action? _materialReady;
    private Action<Exception>? _materialFailed;
    private Action? _materialCancelled;
    private int? _materialPreviewRevision;

    private void PrepareMaterialFiles(string style, Action ready, Action<Exception> failed, int? revision = null,
        Action? cancelled = null)
    {
        if (_materialRead != null)
        {
            NotifyMaterialFailure(failed, new InvalidOperationException("Material preparation is already pending."), revision);
            return;
        }
        try
        {
            if(!BridgePreparedMaterials.TrySourceRoot(style,out var root,out var cause)){NotifyMaterialFailure(failed,new InvalidOperationException(cause),revision);return;}
            var cancellation = new CancellationTokenSource();
            _materialCancellation = cancellation;
            _materialReady = ready;
            _materialFailed = failed;
            _materialCancelled = cancelled;
            _materialPreviewRevision = revision;
            // Only strings and a cancellation token enter the worker.
            _materialRead = Task.Run(() => BridgeMaterialFileSnapshot.Read(root, style, cancellation.Token));
        }
        catch (Exception exception)
        {
            CancelMaterialPreparation();
            NotifyMaterialFailure(failed, exception, revision);
        }
    }

    private bool UpdateMaterialPreparation()
    {
        if (_materialRead == null) return false;
        if (_materialPreviewRevision.HasValue && _materialPreviewRevision != BridgePreviewState.Revision)
        {
            CancelMaterialPreparation();
            return false;
        }
        if (!_materialRead.IsCompleted) return true;
        var task = _materialRead;
        var ready = _materialReady!;
        var failed = _materialFailed!;
        var revision = _materialPreviewRevision;
        _materialRead = null; _materialReady = null; _materialFailed = null; _materialCancelled = null; _materialPreviewRevision = null;
        var cancellation = _materialCancellation;
        _materialCancellation = null;
        BridgeMaterialFileSnapshot? snapshot = null;
        try
        {
            BridgePreviewCleanup.Dispose(cancellation);
            // IsCompleted above is mandatory: this retrieval never waits on the game thread.
            snapshot = task.GetAwaiter().GetResult();
            if(snapshot.Error!=null){NotifyMaterialFailure(failed,snapshot.ReadFailure ?? new System.IO.InvalidDataException(snapshot.Error),revision);return true;}
            BridgePreparedMaterials.RequestFiles = snapshot;
            try { ready(); }
            finally { BridgePreparedMaterials.RequestFiles = null; }
        }
        catch (Exception exception) { NotifyMaterialFailure(failed, exception, revision); }
        // A queued publication or a delivered failure already owns the terminal result.
        // Read-only lease cleanup must not invoke a second failure callback.
        finally { BridgePreviewCleanup.Dispose(snapshot); }
        return true;
    }

    private void NotifyMaterialFailure(Action<Exception> failed, Exception failure, int? revision)
    {
        try { failed(failure); }
        catch (Exception callbackException)
        {
            Mod.Log.Warn(failure, "Material preparation failed before its failure callback completed.");
            Mod.Log.Warn(callbackException, "Material preparation failure callback failed; publishing terminal failure.");
            if (revision.HasValue) FailPreview(revision.Value, "PreviewFailed");
            else BridgeRuntimeRequests.Complete(string.Empty);
        }
    }

    private void CancelMaterialPreparation()
    {
        var task = _materialRead;
        var cancellation = _materialCancellation;
        var cancelled = _materialCancelled;
        _materialRead = null; _materialCancellation = null;
        _materialReady = null; _materialFailed = null; _materialCancelled = null; _materialPreviewRevision = null;
        if (cancelled != null) BridgePreviewCleanup.Run(cancelled, "Could not release cancelled bridge creation.");
        if (cancellation != null)
            BridgePreviewCleanup.Run(cancellation.Cancel, "Material preparation cancellation failed.");
        if (task == null) { BridgePreviewCleanup.Dispose(cancellation); return; }
        // Observe failures and close leases even if the world/system has already been destroyed.
        // This continuation has no reference to the system or any engine-owned object.
        void Release(Task<BridgeMaterialFileSnapshot> completed)
        {
            try
            {
                if (completed.Status == TaskStatus.RanToCompletion) completed.GetAwaiter().GetResult().Dispose();
                else _ = completed.Exception;
            }
            catch (Exception error) { BridgePreviewCleanup.Warn(error, "Cancelled material preparation cleanup failed."); }
            finally { BridgePreviewCleanup.Dispose(cancellation); }
        }
        try { _ = task.ContinueWith(Release, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default); }
        catch (Exception error)
        {
            BridgePreviewCleanup.Warn(error, "Could not schedule cancelled material preparation cleanup.");
            if (task.IsCompleted) Release(task);
            else BridgePreviewCleanup.Dispose(cancellation);
        }
    }

    private void FailCreation(ExportReport report, string stage, Exception exception)
    {
        report.Failed(stage, exception);
        // No bridge was published. A second state read could mask the material failure.
        try { Finish(report, null, "Create runtime bridge", showMessage: false); }
        finally { BridgeRuntimeRequests.Complete(string.Empty); }
    }
}
