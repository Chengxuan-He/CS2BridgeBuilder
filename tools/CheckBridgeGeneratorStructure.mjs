import { readGenerationSource } from './ReadGenerationSource.mjs';
// Source-architecture checks only. Does not create, render or simulate bridge geometry.
import assert from 'node:assert/strict';
import { readFileSync, readdirSync, existsSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import { resolve, dirname } from 'node:path';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const bridges = 'src/BridgeBuilder/Bridges';
const read = p => readFileSync(resolve(root, p), 'utf8');
const definitions = read(`${bridges}/BridgeStyleDefinitions.cs`);
const admitted = definitions.match(/ImplementedStyles = new\(StringComparer.Ordinal\)\s*\{([^}]+)\}/)[1];
// Routed movable implementations are incremental, not declarations of visual
// acceptance. Other registered movable styles must still fail via the router.
const movableRoutes = ['ClarkStreet', 'Draw01', 'Draw02', 'Draw03', 'Lift01', 'Lift02', 'Lift03',
  'Lift04', 'Lift05', 'PedestrianDraw01', 'PedestrianDraw02', 'SwingBridge'];
const movable = definitions.match(/bool IsMovable\(string\? id\) => id is ([^;]+);/)[1];
assert.deepEqual([...movable.matchAll(/"([^"]+)"/g)].map(x => x[1]).sort(), movableRoutes,
  'Movable classification must match the independent mechanism inventory');
const ids = [...admitted.matchAll(/"([^"]+)"/g)].map(x => x[1]).concat(movableRoutes).sort();
const router = read(`${bridges}/BridgeGeneratorRouter.cs`);
const routes = [...router.matchAll(/\["([^"]+)"\] = \(report, towers\) => new (\w+)\(report, towers\)/g)];
assert.deepEqual(routes.map(x => x[1]).sort(), ids, 'Every supported style needs exactly one explicit route');
assert.equal(new Set(routes.map(x => x[2])).size, ids.length, 'Each style has its own implementation');
assert(router.includes('StringComparer.Ordinal'), 'Route by stable exact IDs');
assert(router.includes('return null;'), 'Unknown styles must be refused');
for (const [, id, type] of routes) {
  const implementation = read(`${bridges}/Types/${id}/${type}.cs`);
  assert(implementation.includes(`class ${type} : ${movableRoutes.includes(id) ? 'MovableBridgeGeneratorBase<' : 'BridgeGeneratorBase'}`));
  assert(implementation.includes(`StyleId => "${id}"`));
}
const generation = readGenerationSource();
const movableBase = read(`${bridges}/Common/Movable/MovableBridgeGeneratorBase.cs`);
assert(movableBase.includes(': BridgeGeneratorBase'));
assert(movableBase.includes('ResolveOriginal<AggregateNetPrefab>(NativeAggregateName)'));
assert(movableBase.includes('ui.m_Icon = NativeIcon'));
assert(!generation.includes('clone.m_AggregateType = variant.Donor.m_AggregateType'));
assert(generation.includes('if (!BridgeStyleDefinitions.IsMovable(style.Id))'));
assert(generation.includes('BridgeGeneratorRouter.Create(style.Id, report, towers)'));
assert(generation.includes('if (composer == null) return false;'));
assert(generation.includes('composer.StructureFollowsUpperAuxiliary ? upper : main'));
assert(!generation.includes('new BridgeComposer('));
assert(!read(`${bridges}/Common/BridgeGeneratorBase.cs`).includes('string.Equals(style.Id, StyleId, StringComparison.Ordinal)'), 'Trust the route-selected style without a repeated runtime identity gate');
for (const part of ['Sources', 'Recorded', 'NetworkMaterials'])
  assert(existsSync(resolve(root, `${bridges}/Common/Geometry/TowerFactory.${part}.cs`)));
assert(existsSync(resolve(root, `${bridges}/Common/Geometry/TowerFactory.Sources.cs`)));
const widening = readdirSync(resolve(root, `${bridges}/Common/Geometry`)).filter(x => /^TowerWidening.*\.cs$/.test(x));
assert.deepEqual(widening.sort(), ['TowerWidening.cs', 'TowerWidening.OpenTruss.cs', 'TowerWidening.Parts.cs',
  'TowerWidening.Profile.cs', 'TowerWidening.Topology.cs'].sort(), 'Keep the five runtime widening sources separate');
assert(read('tests/TowerWidening.Spokes.cs').includes('partial class TowerWidening'));
assert(read('tools/Test.ps1').includes('tests\\TowerWidening.Spokes.cs'), 'The spoke fixture must run only in tower tests');
for (const obsolete of ['BridgeComposer.cs', 'TowerFactory.cs', 'TowerWidening.cs', 'DoubleDeckComposer.cs'])
  assert(!existsSync(resolve(root, bridges, obsolete)), `Old monolith remains: ${obsolete}`);
console.log(`PASS ${ids.length} exact style routes, independent inherited implementations, shared generation pipeline and split geometry sources`);

