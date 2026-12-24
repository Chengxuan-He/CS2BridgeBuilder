import { readGenerationSource } from './ReadGenerationSource.mjs';
// Source-policy regression check only; never creates or tests bridge geometry.
import assert from "node:assert/strict";
import { readFileSync, readdirSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const root = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const read = path => readFileSync(resolve(root, path), "utf8");
const runtime = "src/BridgeBuilder/Runtime";
const captureFiles = [
    ...['Collision', 'Color', 'Material', 'NativeBatch', 'Placement', 'Resource']
        .map(name => 'Systems/BridgeGenerationSystem.' + name + 'Diagnostics.cs'),
    'Runtime/Preview/BridgePreviewMaterialCapture.cs', 'Runtime/Catalog/BridgeCatalogCapture.cs',
    'Runtime/Rendering/BridgeRenderReadbacks.cs', 'Runtime/Rendering/BridgeRenderDiagnosticSession.cs',
    'Bridges/Common/Movable/MovableRoadReplayCapture.cs'
];
for (const file of captureFiles) {
    const source = read('src/BridgeBuilder/' + file).trim();
    assert(source.split('\n')[0].trim() === '#if DEBUG' && source.endsWith('#endif'), file);
}
assert(read('src/BridgeBuilder/Bridges/Common/Movable/MovableSurfaceAtlas.cs')
    .includes('if (fitted && !reportedOversize)'), 'Report only the first oversized chart per atlas');

for (const file of readdirSync(resolve(root, `${runtime}/Preview`)).filter(x => /^BridgePreview.*\.cs$/.test(x))) {
    const source = read(`${runtime}/Preview/${file}`);
    if (file === 'BridgePreviewState.cs')
        assert(source.includes('Mod.Log.Warn(') && !source.includes('Mod.Log.Error('), 'Preview failures only warn');
    else
        assert(!/Log\.(?:Error)\(/.test(source), `Only preview result publication logs panel errors: ${file}`);
    if (!['BridgePreviewState.cs', 'BridgePreviewRenderer.cs', 'BridgePreviewMaterialCapture.cs', 'BridgePreviewCleanup.cs'].includes(file))
        assert(!/Log\.Warn\(/.test(source), `Unexpected preview warning: ${file}`);
    assert(!/FailureException|_failureException/.test(source), `Unused exception propagation remains: ${file}`);
}
for (const path of [...readdirSync(resolve(root, "src/BridgeBuilder/Bridges/Common/Geometry")).filter(x => /^TowerFactory.*\.cs$/.test(x)).map(x => `Bridges/Common/Geometry/${x}`)])
    assert(!/Log\.(?:Error|Warn)\(/.test(read(`src/BridgeBuilder/${path}`)), path);
const generation = readGenerationSource();
const systems = "src/BridgeBuilder/Systems";
const width = read(`${systems}/BridgeRoadWidthSystem.cs`);
assert(!/Log\.Info\(|_lastDiagnostics|diagnostic\.Add\(/.test(width),
    'Do not format, retain or log every road measurement');
assert(width.includes('breakdown == null ? null : new List<string>()') && width.includes('details?.Add(') && width.includes('observeSelectedPiece?.Invoke(') && width.includes('lowerHeight?.Invoke('),
    'Preserve selected road details and the native height callback');
const capture = read(`${runtime}/Catalog/BridgeCatalogCapture.cs`);
assert(capture.includes('widthSystem.Read(deck.Prefab, detail') && capture.includes('Row(widths, deck.Id, line)'));
assert(!/InspectPlacedMotion|InspectPlacedLift03|InspectBridgeCollision|Bridge collision observation:/.test(generation),
    'No passive motion or collision probes in a loaded world');
assert(generation.includes('if (!_settling) CaptureRequestedPlacement(requested);') &&
    generation.includes('if (!requested && _placementRequest == null) return;') && generation.includes('CaptureCollisionEntity(text, entity,'),
    'Keep one-shot placement diagnostics');
assert(!read('src/BridgeBuilder/Mod.cs').includes('BridgeRailSeamAuditSystem') &&
    !read(`${runtime}/Integration/BridgeRailSeamPatch.cs`).includes('BridgeRailSeamAuditSystem'),
    'No recurring post-lane audit on the UI thread');
const bindings = read(`${systems}/BridgeGenerationSystem.MaterialDiagnostics.cs`);
const observe = bindings.slice(bindings.indexOf('private void InspectPlacedRoadMaterials(bool requested)'));
const request = observe.indexOf('if (_renderCaptureRequest is not { resourcesOnly: false } || _roadDiagnosticCamera != null) return;');
assert(observe.includes('if (!requested && _renderCaptureRequest == null && _sourceColorRequest == null) return;') &&
    /if \(requested\)\s*\{\s*ReadRenderCaptureRequest\(\);\s*ReadSourceColorRequest\(\);/.test(observe) &&
    request > observe.indexOf('CaptureRequestedSourceColors();') && observe.includes('CaptureRequestedSourceColors();') &&
    observe.indexOf('Camera.main') > request && observe.includes('CaptureRequestedResources(resources);'),
    'Admit files on request events and access the camera only for an explicit render request');
const diagnosticSources = readdirSync(resolve(root, systems)).filter(x => /Diagnostics\.cs$/.test(x))
    .map(x => read(systems + '/' + x)).join('\n');
assert(!/CompleteAllTrackedJobs\(|Dependency\.Complete\(|FindObjectsOfTypeAll<Material>|_placedMaterialBindings|\?\? 6/.test(diagnosticSources),
    'No diagnostic fences, global material scans or implicit captures');
assert(!/BridgePrototypeMaterialAudit|owned prefab graph:|DescribeResult\(/.test(generation),
    'Never traverse a source or result for a report');
assert(!width.includes('CompleteAllTrackedJobs()') && width.includes('CompleteDependencyBeforeRO<NetPieceData>()'),
    'Road catalogue measurements must not stall unrelated jobs');
const bridges = 'src/BridgeBuilder/Bridges';
const moving = bridges + '/Common/Movable';
for (const file of ['MovableSurfaceAtlas','MovableRoadGpu','MovableRoadGpu.Native','MovableRenderAssembly',
    'MovableRoadPreparation','MovableNetworkContext','MovableBridgeGeneratorBase']) {
    const source = read(moving + '/' + file + '.cs');
    assert(!/Mod\.Log\.Info\(|Stopwatch\./.test(source), 'Routine timing work in ' + file);
}
for (const file of ['GenerationWork','GenerationStageCache'])
    assert(!/Stopwatch\.|Mod\.Log\.Info\(/.test(read(bridges + '/' + file + '.cs')), 'Preview profiling in ' + file);
assert(/#if DEBUG && BRIDGE_PROFILING\s+timing = new MovableAssemblyTiming[^;]*;\s+#endif/.test(read(moving + '/MovableRoadAssets.cs')),
    'Only profiling builds should create LOD timers');
assert(!/Prepared material IO:|generation through native publication elapsedMs|prefab serialization count=/.test(generation));
assert(!read('vendor/CS2ModShared/src/Export/PrefabAssetWriter.cs').includes('Log.Info('));
const publication = read('src/BridgeBuilder/Systems/BridgePublicationSystem.cs');
assert(!publication.includes('Log.Error(') && publication.includes('WarnCreationIO(report)'));
assert(generation.includes('report.FileError == null || report.FileWarningShown'));
assert(generation.includes('RuntimeUiText.Get("CreationFileWarning", file.Message)'));
assert(!generation.includes('new System.IO.IOException(') && !generation.includes('CreationNotCommitted') && generation.includes('WarnCreationIO(ExportReport report) => WarnFileOnly(report)'),
    'Only a file failure may raise a creation dialog');
assert.equal((generation.match(/new ExportReport\(logIssues: false\)/g) || []).length, 2,
    "Reports aggregate diagnostics; permanent failures are surfaced once by Finish");
const renderer = read(`${runtime}/Preview/BridgePreviewRenderer.cs`);
assert(renderer.includes('Finish(string.Empty, "RenderFailed", exception)') && renderer.includes('Finish(string.Empty, "RenderFailed", failure)') &&
    renderer.includes('BridgePreviewCleanup.Warn(cause, message)') && renderer.includes('stage={error}') && !renderer.includes('Mod.Log.Info('),
    'Keep technical GPU resolve/render failure diagnostics without error popups');
const deletion = generation.slice(generation.indexOf('private void FailDeletion('), generation.indexOf('private HashSet<string> LoadedExportNames'));
assert.equal((deletion.match(/Log\.Error\(/g) || []).length, 2, 'Keep explicit deletion failure diagnostics');
for (const message of ['Bridge preview continuation failed.', 'Cancelled preview cleanup failed.', 'Material preparation failure callback failed;', 'Could not activate runtime bridge',
    'could not save the bridge export state.'])
    assert(generation.includes(message), `Retain actual operation failure reporting: ${message}`);
assert.match(generation, /try\s*\{\s*state\?\.Save\(\);\s*\}\s*catch\s*\(Exception exception\)[\s\S]*?report\.Save\(/,
    'A failed state write must still allow the independent diagnostic report to be saved');
assert(!read('src/BridgeBuilder/Systems/BridgeGenerationSystem.MaterialPreparation.cs').includes('ExportStateStore.Load()'),
    'Material preparation diagnostics must not depend on another export state read');
assert(generation.includes('report.FailureDetails'), 'Error logs must include the original failure reason');
assert(generation.includes("report.FailedRoads != failuresBefore"), "Do not remove publication guards");
assert(generation.includes("_previewReleasePending = true"), "Failed previews must release resources");
assert(generation.includes("BridgePreviewState.Publish(revision, string.Empty, stage)"));
assert(!read("src/BridgeBuilder/Settings/RuntimeUiText.cs").includes('["Refreshed"]'));
const report = read("vendor/CS2ModShared/src/Infrastructure/ExportReport.cs");
assert(report.includes("ExportReport(bool logIssues = true)"), "Other hosts keep default logging");
assert(report.includes("FailedRoads++"), "Silent reports must still count failures");
assert(report.includes('if (!_logIssues) return;') && report.includes('ModHost.Log.Error(entry)') &&
    report.includes('ModHost.Log.Warn(entry)') && report.includes('ThreadPool.UnsafeQueueUserWorkItem') &&
    report.includes('IssueLimit') && !/\.FindAll\(|Observe\(/.test(report.slice(report.indexOf('internal void Save('))),
    'Keep reporting bounded, asynchronous and independent from creation file failures');
const requests = read(`${runtime}/Infrastructure/BridgeRuntimeRequests.cs`);
assert(requests.includes('if (!failure) return;') && requests.includes('CompleteReportedFailure(') && requests.includes('Mod.Log.Error('));
const create = generation.split('private void CreateRuntimeBridge(')[1].split('private bool CompleteRuntimeBridge(')[0];
const activate = generation.split('private bool ActivatePrefab(string prefabName)')[1].split('private void RenameRuntimeBridge')[0];
assert(create.includes('ExportStateStore.Load()') && activate.includes('PrefabCatalog.GetAll'),
    'Locate actual creation and activation operations');
assert(!/BridgeSessionState\.RestartRequired|BridgeRestartRequired/.test(generation + requests),
    'Inspection must not fabricate a restart-required failure during ordinary operations');
for (const key of ['ActivateUnloaded', 'ActivateNotReady', 'ActivateToolFailed', 'ActivateFailed'])
    assert(activate.includes(`"${key}"`), `Missing activation failure classification ${key}`);
assert(generation.includes(': _activationLocked ? "CreatedLocked" : "CreatedManage"') &&
    generation.includes(': _activationLocked ? "ActivateLocked" : _activationFailure') &&
    generation.includes('leaving it in management: {_activationFailure}'),
    'Keep committed bridges available after a tool failure and preserve management diagnostics');
const ui = read('src/BridgeBuilder/UI/BridgeBuilderUISystem.cs');
assert(ui.includes('Mod.Log.Error(exception, "Bridge panel error: stage=') && ui.includes('UiRefreshFailed'));

const panel = read('src/BridgeBuilder/UI/BridgeBuilder.mjs');
assert(panel.includes('trigger("PreviewImageFailed", frame.key, frame.image)'),
    'Browser image failures must report the key and image of the failed frame');
assert(ui.includes('"PreviewImageFailed", BridgePreviewState.ImageFailed'));
console.log("PASS idle diagnostic guards, bounded reports, committed creation warnings, file warning dispatch and publication guards");
