// Original standalone one-eyed tentacle creature for Void Relay. Node 22.2+.
import { createBlockbenchModel, encodeRgbAtlas, tile, width, height } from './BlockbenchCreature.mjs';

const name = 'Alien_Oculith_01';
const destination = new URL('../Content/Models/' + name + '.bbmodel', import.meta.url);
const {bone, sweep, write} = createBlockbenchModel(name);
const tau = 2 * Math.PI;
const up = [0,1,0];

function skin() {
    const palette = [
        [48,42,69], [51,110,113], [27,35,54], [122,83,142],
        [192,220,86], [255,208,99], [211,199,170], [175,75,105]
    ];
    const stride = 1 + width * 3;
    const pixels = Buffer.alloc(height * stride);
    let seed = 90713;
    for (let y = 0; y < height; y++) for (let x = 0; x < width; x++) {
        const slot = Math.floor(y / tile) * 4 + Math.floor(x / tile);
        const u = (x % tile - 2) / 124 * tau;
        const v = (y % tile - 2) / 124;
        seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
        const grain = seed / 4294967296 - .5;
        const broad = Math.sin(3*u + v*12) * .55 + Math.cos(5*u - v*9) * .35;
        const ridges = Math.pow(.5 + .5*Math.sin(v*42 + 2.2*Math.sin(u*2)), 8);
        const pores = Math.sin(u*23 + v*31) * Math.sin(u*11 - v*67);
        let shade = .91 + broad*.12 + grain*.09 + pores*.035 - ridges*.1;
        if (slot === 1) shade += .15*Math.sin(v*9 + u*2) + .17*v;
        if (slot === 3) shade += .22*ridges - .08*v;
        if (slot === 4 || slot === 5) shade = .97 + broad*.07 + pores*.035;
        if (slot === 6) shade = .89 + .09*broad + .07*grain;
        for (let c = 0; c < 3; c++) {
            const vein = slot === 1 && c === 1 ? 17*ridges : 0;
            pixels[y*stride + 1 + x*3 + c] = Math.max(0, Math.min(255,
                Math.round(palette[slot][c] * shade + vein)));
        }
    }
    return encodeRgbAtlas(pixels);
}

bone('root', [0,0,0]);
bone('carapace', [0,13,1], 'root');
bone('head', [0,14,-6], 'carapace');

// The creature's bulbous mantle has a soft, pear-shaped profile, lifted above
// eight long radial arms so its single eye reads clearly from the game camera.
sweep('carapace', 'mantle_underbody', 0, [
    [0,12.4,-12.1,.42,.7], [0,11.9,-9.6,3.8,4.35], [0,12.1,-5.4,6.35,6.5],
    [0,13.2,-.4,7.55,7.8], [0,13.4,5.1,6.85,7.35], [0,12.6,9.3,4.7,5.7],
    [0,11.5,11.1,1.25,2.1]
], 20);
sweep('carapace', 'mantle_crown', 1, [
    [0,14.4,-10.2,.35,.55], [0,16.3,-7.2,2.8,3.5], [0,18.3,-2.8,5.2,5.55],
    [0,18.7,1.9,5.8,6.1], [0,16.7,6.1,4.5,5.05], [0,14.1,8.65,1.4,2.0]
], 20);
sweep('carapace', 'dorsal_ridge', 3, [
    [0,19,-4.1,1.3,1.8], [0,22.4,-1.7,3.25,3.25], [0,23.1,2.4,3.0,3.2],
    [0,20.2,5.1,1.3,1.6], [0,18.5,5.9,.12,.2]
], 16);

// One large eye, recessed in an armored socket. Its nested elliptical layers
// are separate editable meshes, with no second eye or auxiliary lens.
sweep('head', 'eye_socket', 2, [
    [0,19.1,-8.2,.08,.08], [0,19.35,-8.2,2.5,2.95], [0,19.85,-8.2,3.35,3.75],
    [0,20.3,-8.2,3.08,3.48], [0,20.46,-8.2,2.65,3.0]
], 18, true, [0,0,1]);
sweep('head', 'eye_sclera', 6, [
    [0,20.3,-8.2,.08,.08], [0,20.46,-8.2,2.1,2.48], [0,20.66,-8.2,2.62,2.97],
    [0,20.85,-8.2,2.49,2.83], [0,20.93,-8.2,2.25,2.56]
], 18, true, [0,0,1]);
sweep('head', 'eye_iris', 4, [
    [0,20.83,-8.2,.08,.08], [0,20.92,-8.2,1.28,1.62], [0,21.08,-8.2,1.82,2.16],
    [0,21.21,-8.2,1.62,1.95], [0,21.28,-8.2,1.4,1.74]
], 18, true, [0,0,1]);
sweep('head', 'eye_pupil', 2, [
    [0,21.2,-8.2,.08,.08], [0,21.28,-8.2,.86,.48], [0,21.4,-8.2,1.12,.62],
    [0,21.49,-8.2,.82,.46], [0,21.53,-8.2,.08,.08]
], 14, true, [0,0,1]);
sweep('head', 'eye_glint', 5, [
    [-.5,21.4,-8.7,.06,.06], [-.5,21.46,-8.7,.23,.2],
    [-.5,21.55,-8.7,.16,.14], [-.5,21.6,-8.7,.025,.025]
], 10, true, [0,0,1]);

// A small, deep mouth sits below the eye rather than competing with it.
sweep('head', 'mouth_rim', 7, [
    [0,12.25,-12.1,.22,.3], [0,12.25,-11.65,.83,1.1],
    [0,12.25,-10.9,.96,1.24], [0,12.25,-10.2,.3,.43]
], 14);
sweep('head', 'mouth_cavity', 2, [
    [0,12.25,-12.05,.1,.1], [0,12.25,-11.91,.51,.73],
    [0,12.25,-11.35,.61,.79], [0,12.25,-10.95,.1,.1]
], 12);
bone('fx_scan', [0,21.5,-8.2], 'head');
bone('fx_mouth', [0,12.14,-12], 'head');
bone('fx_attack_primary', [0,12.1,-12.55], 'head');
bone('hit_center', [0,15.2,-1], 'carapace');
bone('mount_carapace_top', [0,22.4,1], 'carapace');
bone('fx_vent_dorsal_left', [-4.7,17.1,1.1], 'carapace');
bone('fx_vent_dorsal_right', [4.7,17.1,1.1], 'carapace');

// Eight unequal, articulated tentacles make a readable octopus silhouette.
// Each tapered tube is capped and uses smooth normals across shared ring IDs.
// Raised sucker pearls travel along the visible upper surface of every arm.
const armCount = 8;
for (let i = 0; i < armCount; i++) {
    const angle = i * tau / armCount + .06 * Math.sin(i * 2.1);
    const dx = Math.sin(angle), dz = -Math.cos(angle);
    const sx = -dz, sz = dx;
    const reach = 25.7 + 1.1 * Math.sin(i * 1.7);
    const bend = (i % 2 ? -1 : 1) * (3.25 + .55 * Math.cos(i));
    const side = i % 2 ? 'right' : 'left';
    const arm = `tentacle_${String(i+1).padStart(2,'0')}`;
    const start = [dx*5.2, 11.6 + .6*Math.sin(i), dz*5.2];
    bone(arm, start, 'root');
    const stations = [
        [5.0, 11.7, 2.05], [8.4, 9.65, 1.88], [12.5, 6.05, 1.52],
        [17.0, 3.65, 1.18], [21.4, 2.35, .83], [25.2, 1.53, .52],
        [reach, .5, .5]
    ];
    const point = (r,y,index) => {
        const ripple = Math.sin(index * 1.15 + i * .9) * bend * Math.min(1,r/15);
        return [dx*r + sx*ripple, y, dz*r + sz*ripple];
    };
    function surfacePoint(r, index) {
        let next = stations.findIndex(([stationR]) => stationR >= r);
        next = Math.max(1, next);
        const a = stations[next-1], b = stations[next];
        const t = Math.max(0, Math.min(1, (r-a[0])/(b[0]-a[0])));
        const centerY = a[1] + (b[1]-a[1])*t;
        const radius = a[2] + (b[2]-a[2])*t;
        const pa = point(a[0], a[1], next-1), pb = point(b[0], b[1], next);
        const x = pa[0] + (pb[0]-pa[0])*t;
        const z = pa[2] + (pb[2]-pa[2])*t;
        return [x, centerY + radius*.7, z];
    }
    const path = stations.map(([r,y,radius],j) => {
        const [x,py,z] = point(r,y,j);
        return [x,py,z,radius, radius*.92];
    });
    sweep(arm, 'arm_flesh_' + side + '_' + (i+1), i%2 ? 0 : 1, path, 12, true, up);

    // Raised segmented armor is concentrated close to the shoulder, fading
    // into the luminous, soft suction cups toward each tapered tip.
    for (let j = 0; j < 5; j++) {
        const r = 8.7 + j*3.0;
        const index = Math.min(5, Math.round(r/4.2));
        const [x,y,z] = surfacePoint(r, index);
        const widthPearl = .53 - j*.065;
        const localPath = [
            [x,y-.24,z,widthPearl*.55,widthPearl*.65],
            [x,y,z,widthPearl,widthPearl],
            [x,y+.2,z,widthPearl*.5,widthPearl*.55]
        ];
        sweep(arm, `sucker_${String(i+1).padStart(2,'0')}_${j+1}`, j < 2 ? 3 : 4,
            localPath, 8, true, [1,0,0]);
    }

    const [tipX,tipY,tipZ] = point(reach, 1.1 + (i%3)*.22, 6);
    bone(`fx_tentacle_${String(i+1).padStart(2,'0')}`, [tipX,tipY,tipZ], arm);
    bone(`mount_tentacle_${String(i+1).padStart(2,'0')}`,
        [dx*(reach-2.6)+sx*bend, tipY+.3, dz*(reach-2.6)+sz*bend], arm);
}

write(destination, skin(), [8,4,1]);
