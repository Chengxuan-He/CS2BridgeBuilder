// Compile the measured open span. Palette samples and the two masks refer to
// the original PNG. Only the stationary pier and pivot are traced at runtime.
module.exports = variant => {
    const [samples, sizes, include, exclude, farRib, nearRib, nearChord, farChord] = variant.lateral;
    const [webEdge, webFace, spanDepth, nearBeam, radius, approachDepth, beamEdge, farBeam] = sizes;
    const [rear, face, cap, edge, slab] = [0, 1, 2, 3, 4];

    // Bind the slab returns directly to the displaced corners of each deck.
    function fascia(deck, color, depth, corners) {
        const lower = corners.slice().reverse();
        const points = [
            ...corners.map((corner, i) => [i ? " " : "M", deck, 0, 0, 0, corner]),
            ...lower.map(corner => [" ", deck, 0, 0, depth, corner])
        ];
        return {color, stroke: 0, close: true, round: false, points};
    }

    function truss(side, rib, chord, paint, beamWidth) {
        // Each rib moves rigidly with its own edge of the turned deck. A
        // nearest-deck lookup would attach some uprights to the approaches.
        const at = (op, x, y) => [op, 1, side, x, y];
        const top = (op, j) => at(op, rib[j], rib[j+1]);
        const foot = (op, j) => at(op, rib[j],
            chord[1] + (chord[3]-chord[1])*(rib[j]-chord[0])/(chord[2]-chord[0]));
        const last = rib.length - 2;
        const web = [top("M", 0)];
        for (let j = 2; j <= last; j += 2) {
            if (j === 2 || j === last) web.push(top("L", j));
            else {
                // Smooth the crown through the measured panel nodes.
                web.push(at("C", rib[j-2]+(rib[j]-rib[j-4])/6, rib[j-1]+(rib[j+1]-rib[j-3])/6),
                    at(" ", rib[j]-(rib[j+2]-rib[j-2])/6, rib[j+1]-(rib[j+3]-rib[j-1])/6),
                    top(" ", j));
            }
        }
        for (let j = 4; j < last; j += 2) {
            if (j < last-2) web.push(top("M", j), foot(" ", j));
            web.push(top("M", j-2), foot(" ", j), foot("M", j-2), top(" ", j));
        }
        const beam = [foot("M", 0), foot(" ", last)];
        const line = (points, color, stroke) => ({color, stroke, close: false, round: false, points});
        return [
            line(web, edge, webEdge), line(web, paint, webFace),
            line(beam, edge, beamEdge), line(beam, paint, beamWidth),
            ...[0, 2].map(j => ({color: cap, radius, points: [at("M", chord[j], chord[j+1])]}))
        ];
    }

    return {
        samples, inset: null, trace: [include, exclude],
        layers: [
            [0, 2].map(deck => fascia(deck, slab, approachDepth, [0, 1, 2])),
            [fascia(1, edge, spanDepth, [0, 1]), ...truss(-1, farRib, farChord, rear, farBeam)],
            truss(1, nearRib, nearChord, face, nearBeam)
        ]
    };
};
