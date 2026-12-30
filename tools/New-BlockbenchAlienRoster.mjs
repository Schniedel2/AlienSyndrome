// Generates the five original Void Relay alien models. Requires Node 22.2 or newer.
import { createBlockbenchModel, encodeRgbAtlas, tile, width, height } from './BlockbenchCreature.mjs';
import { buildDrone } from './LegacyAlienDrone.mjs';
import { buildSkitter, buildSpitter } from './LegacyAlienHunters.mjs';
import { buildSentinel, buildWarden } from './LegacyAlienBosses.mjs';

const profiles = [
    {
        name: 'Alien_Drone_01', build: buildDrone, seed: 23017,
        colors: [[56,59,53], [49,124,89], [29,52,54], [113,171,122],
            [92,237,101], [184,253,141], [223,216,185], [131,81,69]]
    },
    {
        name: 'Alien_Skitter_01', build: buildSkitter, seed: 34961,
        colors: [[66,44,58], [172,87,46], [54,38,53], [234,153,83],
            [255,170,41], [255,218,87], [223,209,176], [150,53,60]]
    },
    {
        name: 'Alien_DorsalSpitter_01', build: buildSpitter, seed: 18629,
        colors: [[56,37,77], [86,73,137], [42,40,67], [171,114,200],
            [185,95,249], [255,167,235], [231,221,202], [131,51,117]]
    },
    {
        name: 'Alien_Sentinel_01', build: buildSentinel, seed: 7349,
        colors: [[54,47,63], [125,120,105], [45,49,60], [175,165,144],
            [235,233,226], [253,252,239], [227,217,186], [131,75,64]]
    },
    {
        name: 'Alien_Warden_01', build: buildWarden, seed: 13007,
        colors: [[65,48,61], [109,116,124], [37,43,57], [174,169,170],
            [239,235,229], [251,251,244], [217,214,199], [115,55,78]]
    }
];

function skin(colors, seed) {
    const stride = 1 + width * 3;
    const pixels = Buffer.alloc(height * stride);
    for (let y = 0; y < height; y++) {
        for (let x = 0; x < width; x++) {
            const slot = Math.floor(y / tile) * 4 + Math.floor(x / tile);
            const u = (x % tile - 2) / 124 * 2 * Math.PI;
            const v = (y % tile - 2) / 124;
            seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
            const grit = seed / 4294967296 - .5;
            const swell = .57 * Math.cos(3 * u - 6 * v) + .29 * Math.sin(7 * u + 18 * v);
            const grain = Math.sin(14 * u + 8 * v + swell * 2) * Math.sin(73 * v - 4 * u);
            const layers = Math.pow(.5 + .5 * Math.sin(37 * v + 3 * swell + 1.4 * Math.cos(2 * u)), 8);
            let shade = .94 + .13 * swell + .078 * grit + .049 * grain;
            if (slot === 1 || slot === 3)
                shade += .19 * v + .12 * layers;
            else if (slot === 0 || slot === 2 || slot === 7)
                shade -= .16 * layers;
            else if (slot === 4 || slot === 5)
                shade += .05 * layers + .04 * Math.cos(5 * u + v);
            else if (slot === 6)
                shade *= .75 + .27 * v;
            for (let c = 0; c < 3; c++)
                pixels[y * stride + 1 + x * 3 + c] = Math.max(0, Math.min(255, Math.round(colors[slot][c] * shade)));
        }
    }
    return encodeRgbAtlas(pixels);
}

for (const {name, build, seed, colors} of profiles) {
    const model = createBlockbenchModel(name);
    build(model);
    model.write(new URL('../Content/Models/' + name + '.bbmodel', import.meta.url), skin(colors, seed), [5,4,1]);
}

