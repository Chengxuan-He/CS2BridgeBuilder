"use strict";

const assert = require("node:assert/strict");

// DrawSpan shows both leaves closed. Keep a single continuous pavement
// between the rear and foreground layers at every selected width.
module.exports = variant => {
    assert.equal(variant.decks.length, 1);
    const { corners, after } = variant.decks[0];
    assert.equal(after, 0);
    const [datum, samples, peaks, rear, front, start, end, ...courses] = variant.lateral;
    const [inset, depth, border, core, drop] = datum;
    assert.equal(peaks.length, 8);
    assert.equal(start.length, 10);
    assert.equal(end.length, 10);

    const layers = [[], []];
    function draw(layer, color, stroke, ...vertices) {
        layers[layer].push({
            color, stroke, close: stroke === 0, round: true,
            points: vertices.map((v, i) => [i ? "L" : "M", 0, ...v])
        });
    }

    // Rigid plinths with a transverse return spanning both deck edges.
    const corner = i => [0, 0, 0, i];
    for (const [i, face] of [start, end].entries()) {
        const foot = j => [1, face[j], face[j + 1]];
        const far = [-1, face[8], face[9]];
        draw(0, 3, 0, foot(0), foot(2), foot(4), foot(6));
        draw(0, 3, 0, foot(2), corner(i), corner(3 - i),
            [...far, 6, 0, -drop], far, foot(4));
    }

    // Register every course to the same roof peak. The third peak belongs
    // to the unobscured tower from which these color boundaries were taken.
    function tower(id) {
        const layer = id < 2 ? 0 : 1;
        const peak = [layer ? 1 : -1, peaks[2 * id], peaks[2 * id + 1], 6];
        for (const [color, ...outline] of courses) {
            assert(outline.length >= 6 && outline.length % 2 === 0);
            const vertices = [];
            for (let i = 0; i < outline.length; i += 2)
                vertices.push([...peak, outline[i] - peaks[4], outline[i + 1] - peaks[5]]);
            draw(layer, color, 0, ...vertices);
        }
    }

    tower(0);
    tower(1);
    // Station coordinates are measured on each original edge separately.
    const nearPoint = (x, h = 0) => [1, x, h, 4];
    const farPoint = (x, h = 0) => [-1, x, h, 5];
    const [a, , b, , c] = corners;
    draw(0, 1, 0, nearPoint(a), nearPoint(b), nearPoint(b, -depth), nearPoint(a, -depth));
    draw(0, 0, 0, nearPoint(b), farPoint(c), farPoint(c, -depth), nearPoint(b, -depth));

    function truss(layer, profile, point, sill) {
        assert(profile.length >= 4 && profile.length % 2 === 0);
        function member(p, q) {
            draw(layer, 0, border, p, q);
            draw(layer, layer + 1, core, p, q);
        }
        member(point(profile[0], sill), point(profile[profile.length - 2], sill));
        for (let i = 0; i < profile.length; i += 2) {
            const x = profile[i], h = profile[i + 1];
            member(point(x, sill), point(x, h));
            if (!i) continue;
            const prev = profile[i - 2], old = profile[i - 1];
            member(point(prev, old), point(x, h));
            if (i % 4 === 0) member(point(prev, sill), point(x, h));
            else member(point(prev, old), point(x, sill));
        }
    }
    truss(0, rear, farPoint, 0);
    truss(1, front, nearPoint, -drop);
    tower(2);
    tower(3);
    return { samples, inset, trace: null, layers };
};
