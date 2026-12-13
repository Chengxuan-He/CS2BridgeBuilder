// Offline checks for the generated truss masks and their packed coefficients.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const read = path => readFileSync(new URL('../' + path, import.meta.url));
const tables = [
    ['TrussArch01', 'SectionData.g'],
    ['TrussArch01', 'PierData.g'],
    ['TrussArch02', 'GeometryData.g'],
    ['TrussArch03', 'SectionData.g'],
    ['TrussArch03', 'BaseGeometry']
];

let maps = 0, vertices = 0;
for (const [style, suffix] of tables) {
    const file = style + suffix + '.cs';
    const source = read('src/BridgeBuilder/Bridges/Types/' + style + '/' + file).toString();
    const numberKey = 'Types_' + style + '_' + file.replaceAll('.', '_');
    const numbers = read('assets/HardcodedNumbers/' + style + '/' + numberKey + '.bin');
    const records = [...source.matchAll(/\["([^"]+)"\]\s*=\s*new [\w.]+Map\(([^)]+)\)/g)];
    const names = new Set(records.map(([, name]) => name));
    const roots = [...names].filter(name => !name.includes('_LOD'));
    assert.equal(roots.length, style === 'TrussArch02' ? 3 : 1, file);
    assert.equal(records.length, 3 * roots.length, file);
    for (const root of roots) {
        for (const level of [1, 2])
            assert(names.has(root.replace(' Mesh', '_LOD' + level + ' Mesh')), root);
    }
    for (const [, name, args] of records) {
        const integers = [...args.matchAll(/Numeric_(\w+)\.Values\.I32\[(\d+)\]/g)].map(([, key, i]) => {
            assert.equal(key, numberKey, name);
            assert(+i < numbers.readInt32LE(0), name);
            return numbers.readInt32LE(24 + 4 * Number(i));
        });
        const base = suffix === 'BaseGeometry';
        assert.equal(integers.length, base ? 2 : 1, name);
        const [count, baseCount] = integers;
        const masks = [...args.matchAll(/"([^"]*)"/g)].map(([, encoded]) => {
            const data = Buffer.from(encoded, 'base64');
            assert.equal(data.toString('base64'), encoded, name);
            return data;
        });
        const coefficients = base ? null : masks.pop();
        assert.equal(masks.length, style === 'TrussArch02' ? 3 : 1, name);
        for (const mask of masks) {
            assert.equal(mask.length, Math.ceil(count / 8), name);
            if (count % 8) assert.equal(mask.at(-1) >> (count % 8), 0, name);
        }
        const stretching = masks[style === 'TrussArch02' ? 1 : 0];
        let marked = 0;
        for (let bits of stretching) {
            while (bits) {
                marked++;
                bits &= bits - 1;
            }
        }
        if (base) assert.equal(baseCount, marked, name);
        else assert.equal(coefficients.length, marked * 4, name);
        maps++;
        vertices += count;
    }
}
console.log('PASS truss maps', maps, 'recorded vertices', vertices);
