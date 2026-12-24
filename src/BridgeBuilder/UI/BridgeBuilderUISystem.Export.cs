using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using BridgeBuilder.Runtime;
using BridgeBuilder.Bridges;
using BridgeBuilder.Settings;
using Colossal.UI.Binding;
using Game.UI.Editor;
using Game.UI.Widgets;

namespace BridgeBuilder.UI;

public partial class BridgeBuilderUISystem
{
    private ValueBinding<string> _exportSuccessPath = null!;
    private ValueBinding<string> _exportPath = null!;
    private ValueBinding<string> _exportFolder = null!;
    private ValueBinding<bool> _exportBusy = null!;
    private BridgeAssetInfo[]? _exportSelection;
    private bool _batchExport;
    private int _exportContext;
    private WidgetBindings _exportBrowser = null!;
    private ValueBinding<bool> _exportBrowserOpen = null!;
    private object? _activePicker;
    private Task<(string? Path, Exception? Error)>? _exportTask;

    private void BindExport()
    {
        _exportSuccessPath = AddValue("ExportSuccessPath", "", new BridgeStringWriter());
        AddBinding(new TriggerBinding(Group, "DismissExportSuccess", () => _exportSuccessPath.Update("")));
        AddBinding(new TriggerBinding(Group, "OpenExportDirectory", OpenExportDirectory));
        AddUpdateBinding(_exportBrowser = new WidgetBindings("BridgeBuilderExportBrowser", "children"));
        _exportBrowser.AddDefaultBindings();
        _exportBrowser.AddBindings<IItemPicker.Bindings>();
        _exportBrowserOpen = AddValue("ExportBrowserOpen", false, new BridgeBoolWriter());
        AddBinding(new TriggerBinding(Group, "CloseExportBrowser", CloseExportBrowser));
        _exportFolder = AddValue("ExportFolder", "", new BridgeStringWriter());
        _exportPath = AddValue("ExportPath", "", new BridgeStringWriter());
        _exportBusy = AddValue("ExportBusy", false, new BridgeBoolWriter());
        AddBinding(new TriggerBinding<string>(Group, "BrowseExportDirectory", BrowseExportDirectory, new BridgeStringReader()));
        AddBinding(new TriggerBinding<string>(Group, "PrepareExport", PrepareExport, new BridgeStringReader()));
        AddBinding(new TriggerBinding<string>(Group, "PrepareBatchExport", value => PrepareExport(value, true), new BridgeStringReader()));
        AddBinding(new TriggerBinding<string, string>(Group, "ConfirmExport", ConfirmExport, new BridgeStringReader(), new BridgeStringReader()));
        AddBinding(new TriggerBinding(Group, "CancelExport", CancelExport));
    }

    private void PrepareExport(string owner) => PrepareExport(owner, false);

    private void PrepareExport(string owner, bool batch)
    {
        if (_exportContext != BridgeBulkRemoval.Context) PollExport();
        if (_exportTask != null || _exportSelection != null) return;
        try
        {
            var selection = Selection(owner, forExport: true);
            if (!batch && selection.Length != 1) throw new InvalidOperationException("Invalid selection.");
            var directory = Mod.Setting?.DefaultExportDirectory ?? BridgeZipExport.DefaultDirectory;
            string filename = batch ? "Bridges-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture)
                : selection[0].DisplayName;
            string path = Path.Combine(Path.GetFullPath(directory), BridgeZipExport.DefaultFileName(filename));
            _exportContext = BridgeBulkRemoval.Context;
            _batchExport = batch;
            _exportSelection = selection;
            _exportFolder.Update(batch ? "Bridges" : owner);
            _exportPath.Update(path);
        }
        catch (Exception exception) { ExportFailure(exception); }
    }

    private static bool AcceptExportPath(string path)
    {
        if (BridgeZipExport.HasOverlongName(path)) ExportFailure(RuntimeUiText.Get("ExportPathTooLong"));
        else if (!Path.IsPathFullyQualified(path) || string.IsNullOrEmpty(Path.GetFileName(path)))
            ExportFailure(RuntimeUiText.Get("ExportPathNotAbsolute"));
        else return true;
        return false;
    }

    private void BrowseExportDirectory(string destination)
    {
        if (_exportSelection == null || _exportTask != null || _exportContext != BridgeBulkRemoval.Context) return;
        try
        {
            var draft = destination.Trim();
            if (!AcceptExportPath(draft)) return;
            var fullPath = Path.GetFullPath(draft);
            var directory = Path.GetDirectoryName(fullPath)!;
            while (!Directory.Exists(directory) && Path.GetDirectoryName(directory) is string parent)
                directory = parent;
            var picker = new object();
            void ClosePicker() { if (_activePicker == picker) CloseExportBrowser(); }
            var browser = new DirectoryBrowserPanel(directory, null, watchChanges: false, pickFiles: false, selected =>
            {
                if (_activePicker != picker || _exportContext != BridgeBulkRemoval.Context) return;
                try
                {
                    var path = Path.Combine(selected, Path.GetFileName(fullPath));
                    if (AcceptExportPath(path)) _exportPath.Update(path);
                }
                catch (Exception exception) { ExportFailure(exception); }
                finally { ClosePicker(); }
            }, ClosePicker);
            // Publish the actual draft before browsing. Choosing the originally proposed
            // directory must change the binding even if only the player had edited it.
            _exportPath.Update(destination);
            _activePicker = picker;
            _exportBrowser.children = ((IEditorPanel)browser).children;
            _exportBrowserOpen.Update(true);
        }
        catch (Exception exception) { CloseExportBrowser(); ExportFailure(exception); }
    }

    private void CloseExportBrowser()
    {
        _activePicker = null;
        _exportBrowserOpen.Update(false);
        _exportBrowser.children = Array.Empty<IWidget>();
    }

    private void CancelExport()
    {
        _exportSelection = null;
        _exportPath.Update("");
        if (_activePicker != null) CloseExportBrowser();
    }

    private void ConfirmExport(string destination, string folder)
    {
        if (_exportTask != null || _exportSelection == null || _activePicker != null) return;
        if (_exportContext != BridgeBulkRemoval.Context) { CancelExport(); return; }
        if (!BridgeZipExport.IsValidFolderName(folder))
        {
            Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("ExportFolderInvalid"));
            return;
        }
        try
        {
            if (!AcceptExportPath(destination)) return;
            var selection = _exportSelection;
            _exportSelection = null;
            _exportPath.Update("");
            if (!SameSelection(selection, out var changedOwner))
            {
                var error = new IOException(RuntimeUiText.Get("ExportSourceChanged"));
                BridgeZipExport.Describe(error, "confirm", selection.Length, changedOwner);
                throw error;
            }
            var sources = selection.Select(item => Path.Combine(BridgeAssetCatalog.Root, item.PrefabName)).ToArray();
            _exportBusy.Update(true);
            var export = _batchExport ? new BridgeZipExport.Export(sources) : new BridgeZipExport.Export(sources[0]);
            try
            {
                _exportTask = Task.Run<(string? Path, Exception? Error)>(() =>
                {
                    try { return (export.Write(destination, folder), null); }
                    catch (Exception exception) { return (null, exception); }
                    finally { export.Dispose(); }
                });
            }
            catch { export.Dispose(); throw; }
        }
        catch (Exception exception) { _exportBusy.Update(false); ExportFailure(exception); }
    }

    private void PollExport()
    {
        var stale = _exportContext != BridgeBulkRemoval.Context;
        if (stale)
        {
            if (_exportSelection != null) CancelExport();
            if (!string.IsNullOrEmpty(_exportSuccessPath.value)) _exportSuccessPath.Update("");
        }
        if (_exportTask == null || !_exportTask.IsCompleted) return;
        var result = _exportTask.GetAwaiter().GetResult();
        _exportTask = null;
        _exportBusy.Update(false);
        if (stale) return;
        if (result.Error != null) ExportFailure(result.Error);
        else if (result.Path == null) ExportFailure(RuntimeUiText.Get("ExportPathTooLong"));
        else _exportSuccessPath.Update(result.Path);
    }

    private void OpenExportDirectory()
    {
        var exportedPath = _exportSuccessPath.value;
        if (_exportContext != BridgeBulkRemoval.Context || string.IsNullOrEmpty(exportedPath)) return;
        try
        {
            Process.Start(new ProcessStartInfo { FileName = Path.GetDirectoryName(exportedPath)!, UseShellExecute = true });
            _exportSuccessPath.Update("");
        }
        catch (Exception exception)
        {
            Mod.Log.Warn(exception, "Could not open the bridge export directory.");
            Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("OpenExportDirectoryFailed"));
        }
    }

    private static void ExportFailure(Exception exception) => ExportFailure(exception switch
    {
        OperationCanceledException => RuntimeUiText.Get("ExportSourceChanged"),
        PathTooLongException => RuntimeUiText.Get("ExportPathTooLong"),
        BridgeZipExport.InvalidRootCidException => RuntimeUiText.Get("ExportRootCidInvalid"),
        _ => exception.Message
    }, exception);

    private static void ExportFailure(string message, Exception? exception = null)
    {
        if (exception == null) Mod.Log.Warn("Bridge ZIP export failed: " + message);
        else Mod.Log.Warn(exception, $"Bridge ZIP export failed: {BridgeZipExport.FailureContext(exception)}. {message}");
        Mod.ShowMessage(UiStringCatalog.Current.Title, RuntimeUiText.Get("ExportFailed", message));
    }
}
