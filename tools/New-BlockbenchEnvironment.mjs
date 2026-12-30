// Rebuild the Void Relay environment prop family with Node.js. See Content/Textures/Environment/README.md.
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
import { deflateSync } from 'node:zlib';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const modelDir = join(root, 'Content', 'Models');
const textureDir = join(root, 'Content', 'Textures', 'Environment');
const replace = process.argv.includes('--replace');
const preview = process.argv.includes('--preview');
const wallsOnly = process.argv.includes('--walls');
const barriersOnly = process.argv.includes('--barriers');
const atlasSize = 512;
const tile = atlasSize / 4;
const tau = 2 * Math.PI;
const tiles = {
    body: 0, steel: 1, paint: 2, rubber: 3, warning: 4, screen: 5, cyan: 6, grille: 7,
    copper: 8, hot: 9, ceramic: 10, plate: 11, insulation: 12, coolant: 13, arrows: 14, cast: 15
};
const defaultPalette = [
    [61, 76, 86], [124, 144, 153], [45, 98, 113], [26, 34, 40],
    [181, 132, 51], [21, 65, 77], [61, 206, 232], [40, 54, 60],
    [132, 84, 62], [232, 150, 73], [150, 161, 150], [56, 76, 87],
    [69, 60, 55], [54, 103, 132], [54, 81, 89], [45, 55, 60]
];

function uuid(name) {
    const hash = createHash('sha256').update('void-relay/environment/' + name).digest('hex');
    return [hash.slice(0, 8), hash.slice(8, 12), '4' + hash.slice(13, 16),
        '8' + hash.slice(17, 20), hash.slice(20, 32)].join('-');
}

function rng(seed) {
    let state = seed;
    return () => {
        state = (Math.imul(state, 1664525) + 1013904223) >>> 0;
        return state / 4294967296;
    };
}

function raster(width, height) {
    const pixels = Buffer.alloc(width * height * 4);
    const pixel = (x, y, color, opacity = 1) => {
        x = Math.round(x); y = Math.round(y);
        if (x < 0 || y < 0 || x >= width || y >= height) return;
        const index = (x + y * width) * 4;
        for (let channel = 0; channel < 3; channel++)
            pixels[index + channel] = Math.max(0, Math.min(255,
                Math.round(pixels[index + channel] * (1 - opacity) + color[channel] * opacity)));
        pixels[index + 3] = 255;
    };
    const rect = (x, y, w, h, color, opacity) => {
        for (let row = y; row < y + h; row++)
            for (let column = x; column < x + w; column++)
                pixel(column, row, color, opacity);
    };
    const line = (x1, y1, x2, y2, color, opacity = 1) => {
        const count = Math.ceil(Math.max(Math.abs(x2 - x1), Math.abs(y2 - y1)));
        for (let step = 0; step <= count; step++) {
            const t = count ? step / count : 0;
            pixel(x1 + (x2 - x1) * t, y1 + (y2 - y1) * t, color, opacity);
        }
    };
    return { pixels, width, height, pixel, rect, line };
}

function png({ pixels, width, height }) {
    const header = Buffer.alloc(13);
    header.writeUInt32BE(width); header.writeUInt32BE(height, 4);
    header[8] = 8; header[9] = 6;
    const stride = width * 4;
    const rows = Buffer.alloc((stride + 1) * height);
    for (let y = 0; y < height; y++) pixels.copy(rows, y * (stride + 1) + 1, y * stride, (y + 1) * stride);
    function chunk(type, data) {
        const body = Buffer.concat([Buffer.from(type), data]);
        let crc = 0xffffffff;
        for (const byte of body) {
            crc ^= byte;
            for (let bit = 0; bit < 8; bit++) crc = (crc >>> 1) ^ ((crc & 1) ? 0xedb88320 : 0);
        }
        const size = Buffer.alloc(4), checksum = Buffer.alloc(4);
        size.writeUInt32BE(data.length); checksum.writeUInt32BE((crc ^ 0xffffffff) >>> 0);
        return Buffer.concat([size, body, checksum]);
    }
    return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', header),
        chunk('IDAT', deflateSync(rows)), chunk('IEND', Buffer.alloc(0))]);
}

function texture(index, paint, light) {
    const atlas = raster(atlasSize, atlasSize);
    const random = rng(9619 + index * 37591);
    for (const [material, id] of Object.entries(tiles)) {
        const ox = id % 4 * tile, oy = Math.floor(id / 4) * tile;
        const put = (x, y, color, opacity) => atlas.pixel(ox + x, oy + y, color, opacity);
        const fill = (x, y, w, h, color, opacity) => atlas.rect(ox + x, oy + y, w, h, color, opacity);
        const stroke = (x1, y1, x2, y2, color, opacity) => atlas.line(ox + x1, oy + y1, ox + x2, oy + y2, color, opacity);
        const base = material === 'paint' ? paint : material === 'hot' ? light : defaultPalette[id];
        const black = [5, 12, 17], white = [222, 234, 237], steel = [149, 163, 165];
        for (let y = 0; y < tile; y++) {
            const brushing = (random() - .5) * 12 + Math.sin(y * .27) * 4;
            for (let x = 0; x < tile; x++) {
                const noise = (random() - .5) * 15 + Math.sin((x + y) * .052) * 3;
                let tone = base;
                if (material === 'warning' && Math.floor((x - y + tile) / 17) % 2 === 0)
                    tone = [44, 44, 40];
                if (material === 'grille' && y % 13 > 2 && y % 13 < 9) tone = [15, 23, 28];
                if (material === 'insulation' && x % 9 < 3) tone = [47, 42, 38];
                if (material === 'cyan' || material === 'hot')
                    tone = base.map(value => value + Math.max(0, 28 * (1 - Math.abs(y - 64) / 64)));
                put(x, y, tone.map(value => value + noise + brushing));
            }
        }
        if (['screen', 'cyan', 'hot', 'grille', 'coolant'].includes(material)) {
            for (let y = 12; y < 118; y += 6) stroke(7, y, 120, y, black, .18);
        } else {
            for (let n = 0; n < 78; n++) {
                const x = 6 + Math.floor(random() * 105), y = 6 + Math.floor(random() * 115);
                const width = Math.min(121 - x, 2 + Math.floor(random() * (n % 8 === 0 ? 34 : 9)));
                stroke(x, y, x + width, y + (n % 9 === 0 ? 2 : 0), n % 3 === 0 ? black : white, .09 + random() * .24);
            }
        }
        if (['body', 'paint', 'plate', 'ceramic', 'warning', 'arrows'].includes(material)) {
            fill(5, 5, 118, 2, white, .28); fill(5, 7, 2, 114, white, .2);
            fill(6, 120, 116, 3, black, .55); fill(120, 6, 3, 114, black, .55);
            for (const [x, y] of [[12, 12], [114, 12], [12, 114], [114, 114]]) {
                fill(x - 3, y - 3, 7, 7, black, .65);
                fill(x - 2, y - 2, 5, 5, steel, .84);
                stroke(x - 1, y, x + 1, y, black, .85);
            }
        }
        if (material === 'plate') {
            fill(20, 22, 88, 42, black, .7);
            fill(22, 24, 84, 38, paint);
            fill(22, 24, 84, 2, white, .45);
            for (let bar = 0; bar < 18; bar++) {
                const height = 11 + ((bar * 7 + index * 3) % 13);
                fill(29 + bar * 4, 33, bar % 3 + 1, height, white, .82);
            }
            fill(24, 81, 80, 3, black, .8);
            fill(24, 86, 47, 3, white, .24);
            fill(24, 93, 73, 2, white, .18);
            fill(24, 100, 26, 2, white, .29);
        } else if (material === 'screen') {
            fill(9, 10, 110, 108, black, .85);
            fill(12, 13, 104, 3, [67, 201, 219], .82);
            for (let i = 0; i < 5; i++) {
                fill(18, 30 + i * 8, 35, 3, [37, 173, 197], .85);
                fill(18, 30 + i * 8, 4 + (i * 13 + index * 9) % 30, 3, [159, 241, 238], .94);
            }
            for (let x = 0; x < 42; x++) {
                const a = Math.sin(x * .5 + index) * 12 + Math.sin(x * .17) * 7;
                const b = Math.sin((x + 1) * .5 + index) * 12 + Math.sin((x + 1) * .17) * 7;
                stroke(67 + x, 54 + a, 68 + x, 54 + b, [104, 237, 232], .95);
            }
            for (let i = 0; i < 9; i++) {
                fill(18 + i * 10, 85, 7, 7, i % 4 === 0 ? light : [41, 143, 175], .9);
                fill(18 + i * 10, 99, 7, 2, white, .4);
            }
        } else if (material === 'arrows') {
            for (const offset of [0, 24, 48])
                for (let i = 0; i < 5; i++) {
                    stroke(26 + offset + i, 43, 42 + offset + i, 64, white, .75);
                    stroke(42 + offset + i, 64, 26 + offset + i, 85, white, .75);
                }
        }
    }
    return atlas;
}

const sub = (a, b) => a.map((value, i) => value - b[i]);
const dot = (a, b) => a.reduce((sum, value, i) => sum + value * b[i], 0);
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const mean = points => points[0].map((_, i) => points.reduce((sum, point) => sum + point[i], 0) / points.length);
const round = value => Math.round(value * 100000) / 100000;
const uvBounds = material => [(tiles[material] % 4) * tile + 4, Math.floor(tiles[material] / 4) * tile + 4, tile - 8];
function uvAt(material, u, v) {
    const [x, y, span] = uvBounds(material);
    return [round(x + span * u), round(y + span * v)];
}

class Mesh {
    constructor(model, name, bone, material, emissive, span) {
        this.model = model;
        this.name = name;
        this.bone = bone;
        this.material = material;
        this.emissive = emissive;
        this.span = span;
        this.shading = 'flat';
        this.vertices = {};
        this.vertexIds = new Map();
        this.faces = {};
    }

    face(points, uvs, interior) {
        if (points.length !== 3 && points.length !== 4)
            throw Error(`${this.name} has an invalid polygon with ${points.length} corners`);
        const normal = cross(sub(points[1], points[0]), sub(points[2], points[0]));
        if (dot(normal, normal) < 1e-14)
            throw Error(`${this.name} has a degenerate polygon`);
        if (dot(normal, sub(mean(points), interior)) < 0) {
            points = [...points].reverse();
            uvs = [...uvs].reverse();
        }
        const ids = points.map(point => {
            if (Math.abs(point[0]) > this.span / 2 + .00001 || Math.abs(point[2]) > .50001 ||
                point[1] < -.00001 || point[1] > 1.00001)
                throw Error(`${this.model}/${this.name} exceeds bounds: ${point}`);
            const clean = point.map(round);
            const key = clean.join(',');
            if (!this.vertexIds.has(key)) {
                const id = 'v' + this.vertexIds.size;
                this.vertexIds.set(key, id);
                this.vertices[id] = clean;
            }
            return this.vertexIds.get(key);
        });
        if (new Set(ids).size !== ids.length) throw Error(`${this.name} has repeated vertices in a face`);
        const faceKey = 'f' + Object.keys(this.faces).length;
        this.faces[faceKey] = { vertices: ids, uv: Object.fromEntries(ids.map((id, i) => [id, uvs[i]])), texture: 0 };
    }

    element() {
        return {
            name: this.name, type: 'mesh', uuid: uuid(`${this.model}/mesh/${this.name}`),
            origin: [0, 0, 0], rotation: [0, 0, 0], color: this.emissive,
            ...(this.shading === 'smooth' ? { shading: this.shading } : {}),
            vertices: this.vertices, faces: this.faces, render_order: 'default',
            locked: false, visibility: true, export: true, autouv: 0
        };
    }
}

class Prop {
    constructor(name, span) {
        this.name = name;
        this.span = span;
        this.parts = [];
        this.bones = { root: [0, 0, 0] };
    }

    mesh(name, material, bone = 'root') {
        const color = material === 'cyan' || material === 'screen' ? 4 : material === 'hot' ? 5 : 0;
        const mesh = new Mesh(this.name, name, bone, material, color, this.span);
        this.parts.push(mesh);
        return mesh;
    }

    locator(name, x, y, z) {
        this.bones[name] = [x, y, z];
    }
}

function chamferedOutline(x, z, width, depth, cut) {
    const left = x - width / 2, right = x + width / 2;
    const bottom = z - depth / 2, top = z + depth / 2;
    cut = Math.min(cut, width * .23, depth * .23);
    return [[left + cut, bottom], [right - cut, bottom], [right, bottom + cut], [right, top - cut],
        [right - cut, top], [left + cut, top], [left, top - cut], [left, bottom + cut]];
}

function loft(mesh, rings, topMaterial = mesh.material, capStyle = 'projected') {
    const sides = rings[0].length;
    const interior = mean(rings.flat());
    for (let ring = 0; ring < rings.length - 1; ring++) {
        const narrow = rings.length === 4 && ring !== 1;
        const material = narrow && capStyle === 'beveled' ? 'steel' : mesh.material;
        for (let i = 0; i < sides; i++) {
            const next = (i + 1) % sides;
            const u0 = sides === 8 ? 0 : i / sides, u1 = sides === 8 ? 1 : (i + 1) / sides;
            mesh.face([rings[ring][i], rings[ring + 1][i], rings[ring + 1][next], rings[ring][next]],
                [uvAt(material, u0, 1), uvAt(material, u0, 0), uvAt(material, u1, 0), uvAt(material, u1, 1)], interior);
        }
    }
    for (const ring of [rings[0], rings.at(-1)]) {
        const center = mean(ring);
        const axes = [0, 1, 2].filter(axis => ring.some(point => Math.abs(point[axis] - center[axis]) > 1e-7));
        if (axes.length !== 2) throw Error(`Unexpected cap orientation: ${mesh.name}`);
        const bounds = axes.map(axis => [Math.min(...ring.map(point => point[axis])), Math.max(...ring.map(point => point[axis]))]);
        for (let side = 0; side < sides; side++) {
            const points = [center, ring[side], ring[(side + 1) % sides]];
            mesh.face(points, points.map(point => uvAt(topMaterial,
                (point[axes[0]] - bounds[0][0]) / (bounds[0][1] - bounds[0][0]),
                1 - (point[axes[1]] - bounds[1][0]) / (bounds[1][1] - bounds[1][0]))), interior);
        }
    }
}

function box(mesh, x, z, w, d, y0, y1, bevel = .025, top = mesh.material) {
    const inset = Math.min(bevel, w * .13, d * .13, (y1 - y0) * .23);
    const rings = [[y0, inset], [y0 + inset, 0], [y1 - inset, 0], [y1, inset]]
        .map(([y, edge]) => chamferedOutline(x, z, w - edge * 2, d - edge * 2, bevel)
            .map(([px, pz]) => [px, y, pz]));
    loft(mesh, rings, top, mesh.emissive ? 'projected' : 'beveled');
}

function roundTube(mesh, axis, x, y, z, profile, segments = 16, cap = true) {
    const rings = profile.map(([along, radius]) => Array.from({ length: segments }, (_, i) => {
        const angle = tau * i / segments;
        const a = radius * Math.cos(angle), b = radius * Math.sin(angle);
        if (axis === 'x') return [x + along, y + a, z + b];
        if (axis === 'z') return [x + a, y + b, z + along];
        return [x + a, y + along, z + b];
    }));
    if (cap) {
        loft(mesh, rings);
        return;
    }
    for (let row = 0; row < rings.length - 1; row++) {
        for (let i = 0; i < segments; i++) {
            const next = (i + 1) % segments;
            const points = [rings[row][i], rings[row + 1][i], rings[row + 1][next], rings[row][next]];
            const u0 = i / segments, u1 = (i + 1) / segments;
            const v0 = row / (rings.length - 1), v1 = (row + 1) / (rings.length - 1);
            const center = mean(points);
            const axisIndex = ['x', 'y', 'z'].indexOf(axis);
            const axisDelta = profile[row + 1][0] - profile[row][0];
            const radiusDelta = profile[row + 1][1] - profile[row][1];
            const inside = center.map((value, coordinate) => coordinate === axisIndex
                ? -radiusDelta : (value - [x, y, z][coordinate]) * axisDelta);
            mesh.face(points, [uvAt(mesh.material, u0, v0), uvAt(mesh.material, u0, v1),
                uvAt(mesh.material, u1, v1), uvAt(mesh.material, u1, v0)], sub(center, inside));
        }
    }
}

function prism(mesh, outline, y0, y1) {
    const interior = mean(outline.flatMap(([x, z]) => [[x, y0, z], [x, y1, z]]));
    const [minX, minZ] = [Math.min(...outline.map(point => point[0])), Math.min(...outline.map(point => point[1]))];
    const [maxX, maxZ] = [Math.max(...outline.map(point => point[0])), Math.max(...outline.map(point => point[1]))];
    for (const y of [y0, y1]) {
        const points = outline.map(([x, z]) => [x, y, z]);
        mesh.face(points, points.map(([x, , z]) => uvAt(mesh.material,
            (x - minX) / (maxX - minX), (z - minZ) / (maxZ - minZ))), interior);
    }
    for (let i = 0; i < outline.length; i++) {
        const [x1, z1] = outline[i], [x2, z2] = outline[(i + 1) % outline.length];
        mesh.face([[x1, y0, z1], [x2, y0, z2], [x2, y1, z2], [x1, y1, z1]],
            [uvAt(mesh.material, 0, 1), uvAt(mesh.material, 1, 1), uvAt(mesh.material, 1, 0),
                uvAt(mesh.material, 0, 0)], interior);
    }
}

function skid(prop, w = .96, d = .91) {
    box(prop.mesh('cast_floor_plinth', 'cast'), 0, 0, w, d, 0, .13);
    box(prop.mesh('recessed_gasket', 'rubber'), 0, 0, w * .87, d * .87, .12, .19);
    const pads = prop.mesh('four_machined_floor_mounts', 'steel');
    for (const x of [-w * .4, w * .4])
        for (const z of [-d * .39, d * .39]) box(pads, x, z, .13, .14, .06, .16, .014);
}

function pipe(mesh, axis, x, y, z, radius, length) {
    const end = length / 2;
    const bevel = Math.min(.022, end * .32);
    roundTube(mesh, axis, x, y, z,
        [[-end, radius * .77], [-end + bevel, radius], [end - bevel, radius], [end, radius * .77]], 12);
}

function generator(prop) {
    skid(prop);
    box(prop.mesh('armoured_generator_shell', 'paint'), -.06, 0, .79, .78, .17, .74, .065, 'plate');
    box(prop.mesh('removable_service_hatch', 'steel'), -.1, .02, .48, .54, .71, .8, .03);
    box(prop.mesh('serial_and_inspection_plate', 'plate'), -.13, .04, .35, .39, .79, .818, .013);
    box(prop.mesh('side_air_intake', 'grille'), .03, -.385, .64, .102, .29, .62);
    const clamps = prop.mesh('structural_ribs', 'cast');
    for (const x of [-.32, .2]) {
        box(clamps, x, .26, .13, .28, .15, .84);
        box(clamps, x, -.25, .13, .27, .15, .84);
    }
    pipe(prop.mesh('alternator_drive_canister', 'steel'), 'z', .32, .56, 0, .145, .84);
    const bands = prop.mesh('copper_winding_bands', 'copper');
    for (const z of [-.24, 0, .24]) pipe(bands, 'z', .315, .565, z, .166, .068);
    const pipes = prop.mesh('twin_coolant_returns', 'coolant');
    for (const x of [-.28, .07]) pipe(pipes, 'z', x, .89, -.015, .048, .63);
    const lugs = prop.mesh('pipe_flange_nuts', 'steel');
    for (const x of [-.28, .07]) for (const z of [-.29, .28]) pipe(lugs, 'z', x, .89, z, .063, .055);
    box(prop.mesh('pilot_light_spine', 'hot'), -.094, .286, .3, .046, .82, .848, .006);
    prop.locator('fx_exhaust', .32, .57, -.42);
    prop.locator('fx_glow', -.094, .85, .286);
    prop.locator('mount_service_module', -.1, .82, .04);
}

function consoleDesk(prop) {
    skid(prop, .85, .82);
    box(prop.mesh('offset_pedestal', 'cast'), 0, .1, .44, .45, .16, .66, .065);
    box(prop.mesh('maintenance_access', 'plate'), 0, .325, .34, .15, .25, .56);
    box(prop.mesh('operator_worktop', 'steel'), 0, .024, .97, .87, .59, .75, .07);
    box(prop.mesh('recessed_control_deck', 'rubber'), 0, .24, .69, .31, .737, .775);
    const keys = prop.mesh('mechanical_keyboard', 'ceramic');
    for (let row = 0; row < 2; row++)
        for (let column = 0; column < 6; column++)
            box(keys, -.295 + column * .082, .17 + row * .087, .054, .055, .766, .8, .006);
    box(prop.mesh('emergency_stop_plate', 'warning'), .243, .23, .153, .15, .765, .804, .01);
    pipe(prop.mesh('emergency_stop_mushroom', 'hot'), 'y', .245, .823, .232, .045, .05);
    box(prop.mesh('armoured_display_slab', 'paint'), -.075, -.175, .69, .43, .73, .943, .05);
    box(prop.mesh('telemetry_display', 'screen'), -.075, -.177, .57, .327, .929, .97, .017);
    box(prop.mesh('right_control_bank', 'grille'), .33, -.15, .115, .31, .72, .896, .017);
    prop.locator('mount_display', -.075, .948, -.177);
    prop.locator('fx_control_active', -.07, .979, -.18);
    prop.locator('fx_glow', -.075, .975, -.177);
}

function fan(prop) {
    prop.bones.rotor = [0, .81, 0];
    skid(prop);
    box(prop.mesh('square_ventilation_housing', 'paint'), 0, 0, .94, .94, .15, .66, .08);
    const well = prop.mesh('recessed_intake_well', 'rubber');
    roundTube(well, 'y', 0, 0, 0, [[.64, .382], [.69, .388], [.75, .37]], 24);
    const flange = prop.mesh('rolled_intake_flange', 'steel');
    roundTube(flange, 'y', 0, 0, 0,
        [[.64, .375], [.74, .47], [.88, .47], [.95, .445], [.95, .389], [.9, .374], [.69, .37]], 24, false);
    const motor = prop.mesh('rotating_motor_hub', 'cast', 'rotor');
    roundTube(motor, 'y', 0, 0, 0, [[.752, .092], [.78, .118], [.893, .106], [.926, .081]], 16);
    const blades = prop.mesh('seven_swept_impeller_blades', 'ceramic', 'rotor');
    const tips = prop.mesh('inspection_paint_on_rotor_tips', 'hot', 'rotor');
    for (let i = 0; i < 7; i++) {
        const angle = tau * i / 7;
        const rotate = ([x, z]) => [x * Math.cos(angle) - z * Math.sin(angle), x * Math.sin(angle) + z * Math.cos(angle)];
        prism(blades, [[.067, -.026], [.206, -.069], [.348, .025], [.114, .064]].map(rotate), .775, .824);
        prism(tips, [[.249, -.032], [.344, .024], [.296, .032], [.22, -.016]].map(rotate), .824, .833);
    }
    const bolts = prop.mesh('intake_flange_bolts', 'cast');
    for (let i = 0; i < 8; i++) {
        const angle = tau * i / 8;
        pipe(bolts, 'y', Math.cos(angle) * .414, .959, Math.sin(angle) * .414, .021, .04);
    }
    prop.locator('fx_airflow', 0, 1, 0);
    prop.locator('mount_service_hose', .42, .48, -.35);
}

function thruster(prop) {
    skid(prop, .94, .92);
    const carrier = prop.mesh('engine_cradle_braces', 'steel');
    for (const z of [-.24, .22])
        box(carrier, 0, z, .84, .19, .145, .52, .058);
    const body = prop.mesh('armoured_combustion_chamber', 'paint');
    body.shading = 'smooth';
    roundTube(body, 'z', 0, .54, 0, [[-.42, .17], [-.36, .26], [-.18, .3], [.2, .28], [.25, .23]], 20);
    const nozzle = prop.mesh('open_nozzle_bell_and_ablator_lip', 'cast');
    nozzle.shading = 'smooth';
    roundTube(nozzle, 'z', 0, .54, 0,
        [[.12, .211], [.27, .252], [.405, .39], [.475, .39], [.49, .359], [.435, .326], [.28, .193], [.12, .159]], 24, false);
    const ring = prop.mesh('machined_exhaust_rim', 'steel');
    ring.shading = 'smooth';
    roundTube(ring, 'z', 0, .54, 0, [[.401, .374], [.429, .403], [.476, .403], [.485, .379], [.43, .372]], 24, false);
    const glow = prop.mesh('igniter_collar', 'hot');
    roundTube(glow, 'z', 0, .54, 0, [[.219, .168], [.221, .197], [.249, .198], [.252, .178], [.22, .165]], 20, false);
    const feed = prop.mesh('twin_external_fuel_lines', 'copper');
    feed.shading = 'smooth';
    for (const x of [-.337, .337]) pipe(feed, 'z', x, .65, -.126, .056, .597);
    const vanes = prop.mesh('radiative_service_fins', 'ceramic');
    for (let i = 0; i < 5; i++)
        box(vanes, 0, -.33 + i * .093, .52, .054, .775, .93, .013);
    prop.locator('fx_exhaust', 0, .54, .49);
    prop.locator('fx_glow', 0, .58, .424);
    prop.locator('mount_ignition', 0, .54, -.42);
}

function wall(prop) {
    skid(prop, .99, .98);
    box(prop.mesh('layered_bulkhead_core', 'cast'), 0, 0, .96, .64, .13, .83, .052);
    const panels = prop.mesh('recessed_bulkhead_plate_set', 'paint');
    const seams = prop.mesh('perimeter_compression_beams', 'steel');
    for (const x of [-.3, 0, .3]) {
        box(panels, x, 0, .261, .82, .21, .805, .04, 'plate');
        box(seams, x, 0, .091, .94, .14, .89, .023);
    }
    box(prop.mesh('crown_bar', 'steel'), 0, 0, .93, .48, .81, .975, .03);
    const rails = prop.mesh('painted_edge_guards', 'warning');
    for (const z of [-.358, .358]) box(rails, 0, z, .78, .14, .19, .26, .018);
    const lights = prop.mesh('bulkhead_post_indicators', 'cyan');
    for (const x of [-.295, .295]) box(lights, x, .112, .073, .045, .967, .998, .006);
    prop.locator('mount_wall_service', 0, .51, .41);
}

function baseWall(prop, fortified) {
    const feet = prop.mesh('continuous_anchored_sill', 'cast');
    const frame = prop.mesh('load_bearing_posts', 'steel');
    const panels = prop.mesh('removable_armour_cassettes', 'paint');
    const ribs = prop.mesh('raised_steel_struts', 'body');
    const access = prop.mesh('recessed_inspection_panels', 'plate');
    const vents = prop.mesh('recessed_intake_panels', 'grille');
    const caps = prop.mesh('segmented_cable_trunk', 'cast');
    const warning = prop.mesh('hazard_stripes', 'warning');
    const indicators = prop.mesh('status_strips', fortified ? 'hot' : 'cyan');
    for (let bay = 0; bay < prop.span; bay++) {
        const x = bay - (prop.span - 1) / 2;
        const serviceBay = bay === 1;
        // Map each bay to its own atlas region, maintaining texel density along the full wall.
        box(feet, x, 0, 1, 1, 0, .13, .025);
        box(panels, x, 0, .941, fortified ? .84 : .69, .125, fortified ? .91 : .81, .041);
        box(caps, x, 0, 1, fortified ? .43 : .37, .82, .98, .023);
        for (const z of [-1, 1]) {
            const face = fortified ? .429 : .355;
            box(serviceBay ? vents : access, x + .08, z * face, .55, .077, .37, .68, .017);
            box(ribs, x - .3, z * (face - .016), fortified ? .15 : .095, .126, .18, .77, .025);
            box(warning, x + .065, z * face, .48, .091, .215, .28, .01);
        }
        box(indicators, x + .16, .084, serviceBay ? .35 : .18, .097, .972, .999, .004);
    }

    for (let post = 0; post <= prop.span; post++) {
        const inset = post === 0 ? .057 : post === prop.span ? -.057 : 0;
        const x = post - prop.span / 2 + inset;
        box(frame, x, 0, .114, .978, .11, 1, .022);
    }
    prop.locator('mount_wall_service', 1 - (prop.span - 1) / 2 + .08, .53, fortified ? .47 : .394);
    prop.locator('mount_wall_left', -prop.span / 2, 0, 0);
    prop.locator('mount_wall_right', prop.span / 2, 0, 0);
}

function airlock(prop) {
    prop.bones.door_left = [-.175, 0, 0];
    prop.bones.door_right = [.175, 0, 0];
    const jambs = prop.mesh('retracting_door_jambs', 'cast');
    const bases = prop.mesh('reinforced_jamb_bases', 'steel');
    const vents = prop.mesh('counterweight_vent_covers', 'grille');
    const warning = prop.mesh('yellow_threshold_edges', 'warning');
    const sensors = prop.mesh('header_sensor_lights', 'cyan');
    const header = prop.mesh('jamb_actuator_covers', 'paint');
    const markers = prop.mesh('jamb_direction_markers', 'arrows');
    for (const x of [-.425, .425]) {
        box(jambs, x, 0, .149, .93, .025, .879, .018);
        box(bases, x, 0, .15, 1, 0, .11, .016);
        box(vents, x, 0, .122, .67, .39, .83, .012);
        box(warning, x, .393, .128, .15, .83, .959, .013);
        box(header, x, -.07, .15, .55, .845, .98, .015, 'plate');
        box(markers, x, -.073, .105, .172, .965, .995, .006);
        box(sensors, x, .16, .076, .075, .944, .998, .006);
    }
    box(prop.mesh('floor_track', 'rubber'), 0, 0, .72, .38, 0, .018, .006);
    for (const sign of [-1, 1]) {
        const bone = sign < 0 ? 'door_left' : 'door_right';
        box(prop.mesh(bone + '_main_armour', 'paint', bone), sign * .174, 0, .348, .46, .025, .84, .025);
        box(prop.mesh(bone + '_compressed_seal', 'rubber', bone), sign * .024, 0, .039, .483, .03, .835, .008);
        for (const z of [-.217, .217])
            box(prop.mesh(bone + (z > 0 ? '_front_laminate' : '_rear_laminate'), 'plate', bone),
                sign * .173, z, .249, .088, .243, .67, .018);
        box(prop.mesh(bone + '_lock_indicator', 'hot', bone), sign * .064, .092, .04, .126, .824, .859, .005);
    }
    prop.locator('fx_door_sensor', -.425, .999, .16);
    prop.locator('mount_door_actuator', -.425, .95, -.26);
}

function reactor(prop) {
    skid(prop, .99, .98);
    const pressure = prop.mesh('pressure_vessel', 'paint');
    roundTube(pressure, 'y', 0, 0, 0, [[.14, .309], [.21, .401], [.33, .409], [.63, .393], [.77, .295]], 20);
    const collar = prop.mesh('ceramic_containment_collar', 'ceramic');
    roundTube(collar, 'y', 0, 0, 0, [[.18, .356], [.21, .421], [.25, .425], [.28, .408]], 20, false);
    roundTube(collar, 'y', 0, 0, 0, [[.6, .375], [.63, .426], [.7, .424], [.74, .347]], 20, false);
    const coils = prop.mesh('external_induction_coils', 'copper');
    const braces = prop.mesh('coolant_line_attachments', 'steel');
    for (let i = 0; i < 8; i++) {
        const angle = tau * i / 8;
        const x = Math.cos(angle) * .325, z = Math.sin(angle) * .325;
        pipe(coils, 'y', x, .474, z, .091, .443);
        pipe(braces, 'y', x, .683, z, .105, .083);
    }
    const head = prop.mesh('central_pressure_head', 'steel');
    roundTube(head, 'y', 0, 0, 0, [[.72, .19], [.75, .276], [.85, .276], [.925, .218]], 20);
    const lamp = prop.mesh('containment_status_ring', 'cyan');
    roundTube(lamp, 'y', 0, 0, 0, [[.86, .255], [.906, .243], [.932, .222], [.912, .209]], 20, false);
    pipe(prop.mesh('central_retaining_bolt', 'cast'), 'y', 0, .951, 0, .119, .056);
    prop.locator('fx_steam', .33, .725, 0);
    prop.locator('fx_glow', 0, .9, 0);
    prop.locator('mount_reactor_cap', 0, .98, 0);
}

function core(prop) {
    skid(prop, .93, .93);
    const base = prop.mesh('containment_floor_ring', 'cast');
    roundTube(base, 'y', 0, 0, 0, [[.14, .27], [.2, .397], [.28, .411], [.36, .269]], 20);
    const emitter = prop.mesh('glowing_plasma_cartridge', 'hot');
    roundTube(emitter, 'y', 0, 0, 0, [[.28, .104], [.39, .169], [.69, .177], [.81, .105]], 12);
    const rings = prop.mesh('two_levitation_collars', 'steel');
    for (const y of [.365, .69])
        roundTube(rings, 'y', 0, y, 0, [[-.036, .239], [.032, .239], [.068, .216], [.05, .193], [-.036, .192]], 20, false);
    const field = prop.mesh('counter_phase_field_emitters', 'cyan');
    for (const y of [.43, .625])
        roundTube(field, 'y', 0, y, 0, [[-.015, .201], [.018, .22], [.035, .207], [.02, .183], [-.015, .181]], 20, false);
    const towers = prop.mesh('four_field_supports', 'paint');
    const electrodes = prop.mesh('electrode_tips', 'ceramic');
    for (const x of [-.27, .27])
        for (const z of [-.27, .27]) {
            box(towers, x, z, .172, .172, .158, .883, .024);
            pipe(electrodes, 'y', x, .889, z, .081, .085);
        }
    const lid = prop.mesh('polygonal_upper_magnetic_collar', 'cast');
    roundTube(lid, 'y', 0, 0, 0, [[.776, .22], [.816, .329], [.879, .314], [.971, .247],
        [.973, .186], [.88, .166], [.8, .166]], 16, false);
    prop.locator('fx_core_overload', 0, .84, 0);
    prop.locator('fx_glow', 0, .81, 0);
    prop.locator('mount_containment_lid', 0, .975, 0);
}

function server(prop) {
    skid(prop);
    const rack = prop.mesh('rack_frame', 'cast');
    const side = prop.mesh('steel_bus_panels', 'paint');
    const vents = prop.mesh('server_bays', 'grille');
    const telemetry = prop.mesh('rack_activity_displays', 'screen');
    const status = prop.mesh('status_led_strips', 'cyan');
    const handles = prop.mesh('pull_handles', 'steel');
    for (const x of [-.249, .249]) {
        box(rack, x, 0, .474, .85, .13, .838, .052);
        box(side, x, -.05, .439, .68, .68, .96, .036, 'plate');
        box(vents, x, .309, .348, .25, .18, .771, .028);
        box(telemetry, x, .26, .284, .213, .782, .9, .015);
        for (let i = 0; i < 5; i++) {
            const y = .255 + i * .09;
            box(handles, x, .427, .165, .093, y, y + .031, .006);
            box(status, x + .126, .423, .053, .064, y, y + .028, .006);
        }
    }
    prop.locator('mount_network_port', 0, .59, -.427);
}

function exchanger(prop) {
    skid(prop);
    box(prop.mesh('cast_exchanger_body', 'cast'), 0, 0, .85, .82, .145, .66, .06);
    const headers = prop.mesh('paired_coolant_manifolds', 'coolant');
    for (const z of [-.349, .349]) pipe(headers, 'x', 0, .475, z, .127, .95);
    const fins = prop.mesh('eight_copper_heat_dissipation_fins', 'copper');
    for (let i = 0; i < 8; i++)
        box(fins, -.299 + i * .0855, 0, .051, .579, .3, .799, .011);
    const pipes = prop.mesh('paired_overhead_flow_lines', 'steel');
    for (const x of [-.27, .27]) pipe(pipes, 'z', x, .836, 0, .055, .798);
    const ends = prop.mesh('coolant_union_fittings', 'ceramic');
    for (const x of [-.27, .27]) for (const z of [-.362, .362])
        pipe(ends, 'z', x, .838, z, .078, .125);
    const light = prop.mesh('flow_indicator_glass', 'cyan');
    box(light, 0, .038, .164, .171, .807, .877, .012);
    box(prop.mesh('flow_direction_plate', 'arrows'), 0, -.207, .236, .195, .799, .842, .01);
    prop.locator('fx_coolant_discharge', .27, .836, .425);
    prop.locator('mount_monitor', 0, .877, .038);
}

function barrier(prop, variant) {
    const lifting = variant !== 'breach';
    const bone = lifting ? 'lift_panel' : 'root';
    if (lifting) prop.locator(bone, 0, 0, 0);

    // The panel slides through the gap between the two stationary rails.
    const rails = prop.mesh('recessed_guide_rails', 'steel');
    const fasteners = prop.mesh('rail_fasteners', 'cast');
    for (const z of [-.445, .445]) {
        box(rails, 0, z, .99, .107, 0, .055, .013, 'warning');
        for (const x of [-.40, .40])
            box(fasteners, x, z, .045, .043, .048, .068, .004);
    }

    box(prop.mesh('beveled_panel_core', 'paint', bone), 0, 0, .978, .80, 0, .94, .036, 'plate');
    box(prop.mesh('reinforced_crown', 'steel', bone), 0, 0, .99, .84, .89, 1, .028,
        variant === 'low' ? 'plate' : 'warning');
    const armor = prop.mesh('segmented_face_plates', variant === 'breach' ? 'warning' : 'plate', bone);
    const ribs = prop.mesh('vertical_reinforcements', 'steel', bone);
    const signal = prop.mesh('status_strips', variant === 'low' ? 'cyan' : 'hot', bone);
    for (const sign of [-1, 1]) {
        for (const x of [-.29, 0, .29])
            box(armor, x, sign * .406, .252, .063, .13, .80, .022);
        for (const x of [-.445, .445])
            box(ribs, x, sign * .415, .072, .077, .035, .88, .019);
        box(signal, 0, sign * .454, .36, .035, .72, .79, .009);
    }
}

const designs = [
    ['Generator', [54, 103, 116], [232, 166, 72], generator, 'Exposed alternator, bus lines and removable top access.'],
    ['Console', [44, 99, 114], [242, 125, 68], consoleDesk, 'Readable telemetry glass, keys and an emergency stop.'],
    ['Fan', [54, 91, 104], [236, 178, 83], fan, 'Recessed seven-blade axial impeller with separate rotor bone.'],
    ['Thruster', [60, 92, 116], [244, 137, 65], thruster, 'Open bell, ignition ring, fuel supply lines and ceramic ribs.'],
    ['Wall', [74, 101, 109], [231, 173, 82], wall, 'Layered bulkhead plating with a reinforced crown and floor rails.'],
    ['Airlock', [57, 98, 113], [239, 133, 60], airlock, 'Recessed track and two independently sliding panels.'],
    ['Reactor', [62, 105, 121], [234, 151, 70], reactor, 'Steel pressure vessel, copper windings and containment lights.'],
    ['Core', [66, 94, 120], [226, 95, 220], core, 'Violet energy cartridge framed by four separate field supports.'],
    ['Server', [51, 105, 112], [231, 159, 78], server, 'Twin computer racks with removable bays and status displays.'],
    ['HeatExchanger', [60, 94, 104], [232, 156, 80], exchanger, 'Copper cooling fins, separate manifolds and flow indicators.'],
    ['BaseWall', [49, 88, 106], [236, 166, 78], prop => baseWall(prop, false),
        'Three-bay station bulkhead with inspection hatches and blue status strips.', 3],
    ['FortifiedWall', [70, 82, 91], [243, 145, 59], prop => baseWall(prop, true),
        'Four-bay armour wall with deep plating, hazard guards and amber status strips.', 4],
    ['LiftWall', [59, 83, 96], [241, 150, 43], prop => barrier(prop, 'high'),
        'Full-height hydraulic barrier with a hazard-striped crown and recessed rails.'],
    ['LiftCover', [45, 93, 110], [71, 214, 233], prop => barrier(prop, 'low'),
        'Low hydraulic cover with a steel crown and cool status lights.'],
    ['BreakawayWall', [111, 77, 50], [235, 113, 56], prop => barrier(prop, 'breach'),
        'Destructible barrier with amber sacrificial plates and a reinforced frame.']
];
const barrierNames = new Set(['LiftWall', 'LiftCover', 'BreakawayWall']);

function model(prop, textureName, data, description) {
    const outline = Object.keys(prop.bones).map(name => ({
        uuid: uuid(`${prop.name}/group/${name}`),
        children: prop.parts.filter(part => part.bone === name).map(part => part.element().uuid)
    }));
    outline[0].children.push(...outline.slice(1));
    const groups = Object.entries(prop.bones).map(([name, origin], index) => ({
        uuid: outline[index].uuid, name, origin, rotation: [0, 0, 0], color: 0,
        children: outline[index].children.map(child => typeof child === 'string' ? child : child.uuid),
        export: true, isOpen: true, visibility: true, locked: false, shade: true, autouv: 0
    }));
    const animations = [];
    if (prop.bones.rotor) {
        const rotor = groups.find(group => group.name === 'rotor');
        const keyframes = [0, 90, 180, 270, 360].map((angle, i) => ({
            channel: 'rotation', data_points: [{ x: '0', y: String(angle), z: '0' }],
            uuid: uuid(`${prop.name}/key/${i}`), time: i * .25, color: -1, interpolation: 'linear'
        }));
        animations.push({
            uuid: uuid(`${prop.name}/spin`), name: 'rotor_spin', loop: 'loop', length: 1, snapping: 24,
            override: false, animators: { [rotor.uuid]: { name: 'rotor', type: 'bone', keyframes } }
        });
    }
    if (prop.bones.lift_panel) {
        const panel = groups.find(group => group.name === 'lift_panel');
        const keyframes = [[0, -1], [1, -1], [1.32, -.76], [1.68, -.24], [2, 0],
            [5, 0], [5.32, -.24], [5.68, -.76], [6, -1]].map(([time, y], i) => ({
            channel: 'position', data_points: [{ x: '0', y: String(y), z: '0' }],
            uuid: uuid(`${prop.name}/lift/key/${i}`), time, color: -1, interpolation: 'linear'
        }));
        animations.push({
            uuid: uuid(`${prop.name}/lift`), name: 'lift_cycle', loop: 'loop', length: 6, snapping: 24,
            override: false, animators: { [panel.uuid]: { name: 'lift_panel', type: 'bone', keyframes } }
        });
    }
    return {
        meta: { format_version: '5.0', model_format: 'free', box_uv: false },
        name: prop.name, model_identifier: 'voidrelay:' + prop.name.toLowerCase(), description,
        visible_box: [Math.max(3, prop.span + 1), 3, 3], resolution: { width: atlasSize, height: atlasSize },
        elements: prop.parts.map(part => part.element()), groups, outliner: [outline[0]], textures: [{
            id: '0', uuid: uuid(`${prop.name}/texture`), name: textureName, internal: true, saved: true,
            width: atlasSize, height: atlasSize, uv_width: atlasSize, uv_height: atlasSize,
            render_mode: 'default', render_sides: 'auto', wrap_mode: 'clamp', visible: true,
            source: 'data:image/png;base64,' + data.toString('base64')
        }], animations
    };
}

const products = designs.flatMap(([name, paint, light, build, description, span = 1], index) => {
    if (barriersOnly && !barrierNames.has(name)) return [];
    if (wallsOnly && span === 1) return [];
    const prop = new Prop('Env_' + name, span);
    build(prop);
    const atlas = texture(index, paint, light);
    const image = png(atlas);
    const filename = prop.name + '.png';
    const source = model(prop, filename, image, description);
    return [{ prop, model: source, atlas, image, filename }];
});

function previewSheet() {
    const cellWidth = 246, cellHeight = 235;
    const columns = Math.min(5, products.length);
    const sheet = raster(cellWidth * columns, cellHeight * Math.ceil(products.length / columns));
    sheet.rect(0, 0, sheet.width, sheet.height, [13, 23, 33]);
    const view = [0.46, 0.76, 0.46];
    const right = [.707, 0, -.707];
    const up = cross(view, right);
    const light = [-.34, .86, .38];
    for (let i = 0; i < products.length; i++) {
        const { prop, atlas } = products[i];
        const originX = (i % columns) * cellWidth, originY = Math.floor(i / columns) * cellHeight;
        sheet.rect(originX + 5, originY + 5, cellWidth - 10, cellHeight - 10, [19, 34, 45]);
        const cx = originX + cellWidth / 2, cy = originY + cellHeight * .5;
        const depth = new Float32Array(cellWidth * cellHeight).fill(-Infinity);
        const vertical = prop.parts.flatMap(mesh => Object.values(mesh.vertices).map(point => dot(point, up)));
        const low = Math.min(...vertical), high = Math.max(...vertical);
        const scale = Math.min(124, (cellWidth - 28) / ((prop.span + 1) * right[0]),
            (cellHeight - 28) / (high - low));
        const shift = (high + low) / 2;
        const project = point => [cx + dot(point, right) * scale, cy - (dot(point, up) - shift) * scale, dot(point, view)];
        for (let y = -25; y <= 25; y++)
            for (let x = -76; x <= 76; x++) {
                const distance = Math.sqrt((x / 76) ** 2 + (y / 25) ** 2);
                if (distance < 1)
                    sheet.pixel(Math.round(cx + x), Math.round(cy + y + 20), [5, 12, 16], (1 - distance) * .8);
            }
        for (const mesh of prop.parts) {
            for (const face of Object.values(mesh.faces)) {
                const points = face.vertices.map(id => mesh.vertices[id]);
                const normal = cross(sub(points[1], points[0]), sub(points[2], points[0]));
                if (dot(normal, view) <= 0) continue;
                const shade = mesh.emissive ? 1.08 : .54 + .46 * Math.max(0, dot(normal, light) / Math.hypot(...normal));
                const screen = points.map(project);
                const [a, ...remaining] = screen;
                const uva = face.uv[face.vertices[0]];
                for (let j = 0; j < remaining.length - 1; j++) {
                    const [b, c] = remaining.slice(j, j + 2);
                    const uvb = face.uv[face.vertices[j + 1]], uvc = face.uv[face.vertices[j + 2]];
                    const divisor = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1]);
                    for (let y = Math.floor(Math.min(a[1], b[1], c[1])); y <= Math.ceil(Math.max(a[1], b[1], c[1])); y++)
                        for (let x = Math.floor(Math.min(a[0], b[0], c[0])); x <= Math.ceil(Math.max(a[0], b[0], c[0])); x++) {
                            const t = ((b[1] - c[1]) * (x - c[0]) + (c[0] - b[0]) * (y - c[1])) / divisor;
                            const u = ((c[1] - a[1]) * (x - c[0]) + (a[0] - c[0]) * (y - c[1])) / divisor;
                            const v = 1 - t - u;
                            if (t < 0 || u < 0 || v < 0) continue;
                            const z = a[2] * t + b[2] * u + c[2] * v;
                            const position = x - originX + (y - originY) * cellWidth;
                            if (z <= depth[position]) continue;
                            depth[position] = z;
                            const tx = Math.floor(uva[0] * t + uvb[0] * u + uvc[0] * v);
                            const ty = Math.floor(uva[1] * t + uvb[1] * u + uvc[1] * v);
                            const offset = (ty * atlas.width + tx) * 4;
                            sheet.pixel(x, y, Array.from(atlas.pixels.subarray(offset, offset + 3), channel => channel * shade));
                        }
                }
            }
        }
    }
    const location = join(root, 'artifacts', barriersOnly ? 'barrier-preview.png' :
        wallsOnly ? 'base-wall-preview.png' : 'environment-asset-preview.png');
    mkdirSync(dirname(location), { recursive: true });
    writeFileSync(location, png(sheet));
    console.log(location);
}

if (preview)
    previewSheet();
else {
    const outputs = products.flatMap(product => [
        [join(modelDir, product.prop.name + '.bbmodel'), JSON.stringify(product.model) + '\n'],
        [join(textureDir, product.filename), product.image]
    ]);
    const conflicts = outputs.filter(([path]) => existsSync(path));
    if (conflicts.length && !replace)
        throw Error(`Existing assets found. Use --replace to overwrite ${conflicts.length} existing outputs.`);
    mkdirSync(textureDir, { recursive: true });
    for (const [path, content] of outputs) writeFileSync(path, content);
}
for (const { prop } of products) {
    const faces = prop.parts.flatMap(part => Object.values(part.faces));
    console.log(`${prop.name}: ${prop.parts.length} elements, ${faces.reduce((sum, face) => sum + face.vertices.length - 2, 0)} triangles`);
}
