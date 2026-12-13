import { readGenerationSource } from './ReadGenerationSource.mjs';
// Source-policy regression check only; never creates or tests bridge geometry.
import assert from "node:assert/strict";
import { readFileSync, readdirSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const root = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const read = path => readFileSync(resolve(root, path), "utf8");
const runtime = "src/BridgeBuilder/Runtime";
for (const file of readdirSync(resolve(root, `${runtime}/Preview`)).filter(x => /^BridgePreview.*\.cs$/.test(x))) {
    const source = read(`${runtime}/Preview/${file}`);
    if (file === 'BridgePreviewState.cs')
        assert(source.includes('Mod.Log.Error('), 'Visible preview errors must be error');
    else
        assert(!/Log\.(?:Error)\(/.test(source), `Only preview result publication logs panel errors: ${file}`);
    if (!['BridgePreviewRenderer.cs', 'BridgePreviewMaterialCapture.cs'].includes(file))
        assert(!/Log\.Warn\(/.test(source), `Unexpected preview warning: ${file}`);
    assert(!/FailureException|_failureException/.test(source), `Unused exception propagation remains: ${file}`);
}
for (const path of [...readdirSync(resolve(root, "src/BridgeBuilder/Bridges/Common/Geometry")).filter(x => /^TowerFactory.*\.cs$/.test(x)).map(x => `Bridges/Common/Geometry/${x}`), "Systems/BridgePublicationSystem.cs"])
    assert(!/Log\.(?:Error|Warn)\(/.test(read(`src/BridgeBuilder/${path}`)), path);
const generation = readGenerationSource();
assert.equal((generation.match(/new ExportReport\(logIssues: false\)/g) || []).length, 2,
    "Reports aggregate diagnostics; permanent failures are surfaced once by Finish");
const renderer = read(`${runtime}/Preview/BridgePreviewRenderer.cs`);
assert(renderer.includes('Preview readback failed:') && renderer.includes('else Mod.Log.Warn(message)'),
    'Keep technical readback/render failure diagnostics without error popups');
const deletion = generation.slice(generation.indexOf('private void FailDeletion('), generation.indexOf('private HashSet<string> LoadedExportNames'));
assert.equal((deletion.match(/Log\.Error\(/g) || []).length, 2, 'Keep explicit deletion failure diagnostics');
for (const message of ['Bridge preview continuation failed.', 'Cancelled preview cleanup failed.', 'Material preparation failure callback failed;', 'Could not activate runtime bridge',
    'could not save the bridge export state.', 'could not save operation diagnostics.'])
    assert(generation.includes(message), `Retain actual operation failure reporting: ${message}`);
assert.match(generation, /try\s*\{\s*state\?\.Save\(\);\s*\}\s*catch\s*\(Exception exception\)[\s\S]*?try\s*\{\s*report\.Save\(/,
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
assert.equal((report.match(/if \(_logIssues\) ModHost\.Log\./g) || []).length, 3);
const requests = read(`${runtime}/Infrastructure/BridgeRuntimeRequests.cs`);
assert(requests.includes('if (_status.Text.Length != 0)') && requests.includes('Mod.Log.Error('));
const create = generation.split('private void CreateRuntimeBridge(')[1].split('private bool CompleteRuntimeBridge(')[0];
const activate = generation.split('private bool ActivatePrefab(string prefabName)')[1].split('private void RenameRuntimeBridge')[0];
assert(create.includes('ExportStateStore.Load()') && activate.includes('PrefabCatalog.GetAll'),
    'Locate actual creation and activation operations');
assert(!/BridgeSessionState\.RestartRequired|BridgeRestartRequired/.test(generation + requests),
    'Inspection must not fabricate a restart-required failure during ordinary operations');
for (const key of ['ActivateUnloaded', 'ActivateNotReady', 'ActivateToolFailed', 'ActivateFailed'])
    assert(activate.includes(`"${key}"`), `Missing activation failure classification ${key}`);
assert.equal((generation.match(/: _activationLocked \? "(?:CreatedLocked|ActivateLocked)" : _activationFailure/g) || []).length, 2,
    'Both create-and-build and management build must preserve the failure reason');
const ui = read('src/BridgeBuilder/UI/BridgeBuilderUISystem.cs');
assert(ui.includes('Mod.Log.Error(exception, "Bridge panel error: stage=') && ui.includes('UiRefreshFailed'));

const panel = read('src/BridgeBuilder/UI/BridgeBuilder.mjs');
assert(panel.includes('trigger("PreviewImageFailed", frame.key, frame.image)'),
    'Browser image failures must report the key and image of the failed frame');
assert(ui.includes('"PreviewImageFailed", BridgePreviewState.ImageFailed'));
console.log("PASS error panel errors and retained generation failure guards");
