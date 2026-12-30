// Original Void Relay creature. Node 22.2+, no dependencies. See Content/Models/ASSET-STANDARD.md.
import { createBlockbenchModel, encodeRgbAtlas, tile, width, height } from './BlockbenchCreature.mjs';
import { buildLegs } from './RiftweberLegs.mjs';

const name = 'Alien_Riftweber_01';
const destination = new URL('../Content/Models/' + name + '.bbmodel', import.meta.url);
const tau = 2 * Math.PI;
const up = [0,1,0], right = [1,0,0], zero = [0,0,0];
const {bone, sweep, write} = createBlockbenchModel(name);

// Eight continuous wraps, indexed by runtime material slot. Longitudinal
// grain, growth lines and mottling follow the curvature of each shell.
function skin() {
    const base = [
        [74,51,82], [47,81,173], [29,29,53], [113,201,240],
        [143,224,43], [252,255,158], [212,227,233], [172,68,191]
    ];
    const stride = 1 + width*3;
    const rows = Buffer.alloc(height * stride);
    let seed = 9631;
    for (let y=0; y<height; y++) for (let x=0; x<width; x++) {
        const slot = Math.floor(y/tile)*4 + Math.floor(x/tile);
        const u = (x%tile-2)/124 * tau, v = (y%tile-2)/124;
        seed = (Math.imul(seed,1664525) + 1013904223) >>> 0;
        const grain = seed/4294967296 - .5;
        const warp = Math.sin(5*u + v*9) + Math.cos(9*u - v*13)*.45;
        const ridge = v*54 + 2.8*Math.cos(u*2) + warp*.44;
        const pores = Math.sin(18*u+warp)*Math.cos(62*v+warp*3);
        const vein = Math.pow(.5+.5*Math.cos(ridge), 8);
        let shade = .91 + .095*warp + .11*grain + .038*pores - .13*vein;
        if (slot === 1) shade += .18*Math.cos(3*u+v*2) + .28*v;
        if (slot === 6) shade = .64 + v*.5 + .045*warp + .065*grain + .05*Math.sin(16*u);
        if (slot === 4 || slot === 5) shade = .98 + .09*warp + .06*pores;
        for (let c=0; c<3; c++) {
            const edge = slot===1 ? (c===2 ? 54 : c === 0 ? 35 : 17)*vein*v : 0;
            rows[y*stride+1+x*3+c] = Math.min(255, Math.round(base[slot][c]*shade + edge));
        }
    }
    return encodeRgbAtlas(rows);
}

bone('root', zero);
bone('carapace', [0, 7.6, -2.5]);
bone('head', [0, 8.5, -6.4], 'carapace');
bone('abdomen', [0, 6.7, 2.45], 'carapace');
buildLegs({bone, sweep});

// A shallow cephalothorax and a separate, tapered abdomen give the silhouette
// a distinct waist. The abdomen carries the silk outlets.
sweep('carapace', 'cephalothorax', 2, [
    [0,6.9,-8.7,2.4,3.8], [0,7.05,-6.2,3.45,7.15], [0,7.6,-2.5,4.1,7.6],
    [0,7.3,.15,3.21,6.5], [0,6.4,2.6,1.8,2.55]
], 16);
sweep('carapace', 'neck_plate', 1, [
    [0,9.3,-8.5,1.05,3.9], [0,11.3,-6.3,1.95,6.2], [0,11.8,-3.3,1.85,5.75],
    [0,11.2,-.8,1.62,4.3], [0,9.3,1.6,.64,2.2]
], 16);
sweep('carapace', 'waist', 7, [
    [0,6.6,-.3,1.66,2.1], [0,6.65,2.1,1.98,2.17], [0,6.85,4.1,2.3,2.55]
], 12);
sweep('abdomen', 'abdomen_body', 0, [
    [0,7.2,2.55,1.6,1.8], [0,7.5,4.6,3.35,4.1], [0,7.55,7.65,4.65,6.25],
    [0,7.35,11.3,4.2,5.2], [0,6.9,14,2.5,3.3], [0,6.15,15.2,.95,1.15]
], 16);
sweep('abdomen', 'abdomen_spine', 2, [
    [0,10.05,4.4,.42,1.35], [0,11.83,6.8,1.15,2.15], [0,12.4,9.65,1.65,2.4],
    [0,10.78,12.75,1.4,1.65], [0,8.85,14.4,.5,.75]
], 12);
sweep('abdomen', 'spine_signal', 4, [
    [0,10.95,5.0,.07,.28],[0,13.16,7.7,.39,.83],[0,13.9,9.45,.42,.76],
    [0,12.83,10.8,.33,.51],[0,12.2,11.95,.05,.18]
], 8);
sweep('head', 'face', 2, [
    [0,8.7,-12.1,1.58,2.45], [0,9.12,-10.7,2.95,5.68], [0,9.35,-8.6,3.35,5.52],
    [0,8.9,-6.35,2.17,4.75]
], 16);
sweep('head', 'brow', 1, [
    [0,11.8,-11.15,.42,2.7], [0,12.58,-9.6,2.36,5.5],
    [0,12.45,-7.8,2.24,5.8], [0,11.05,-6.1,.94,4.3]
], 16);
sweep('head', 'rostral_crest', 3, [
    [0,10.1,-13.7,.07,.12], [0,12.5,-11.76,.78,1.23], [0,14.54,-8.9,.51,1.52],
    [0,14.7,-7.76,.07,.35]
], 8, false);
bone('fx_mouth', [0,6.7,-12.4], 'head');
bone('fx_attack_primary', [0,8.15,-14.05], 'head');
bone('hit_center', [0,8.4,-3.8], 'carapace');
bone('mount_carapace_top', [0,13.3,-2.4], 'carapace');
bone('mount_abdomen', [0,13.92,9.7], 'abdomen');

for (const sign of [-1,1]) {
    const side = sign < 0 ? 'left' : 'right';
    const jaw = 'jaw_' + side;
    const silk = 'spinneret_' + side;
    bone(jaw, [sign * 3.75,6.85,-10.4], 'head');
    bone(silk, [sign * 2.5,6.65,13.05], 'abdomen');
    function part(parent, key, slot, path, sides=8, smooth=true, hint=up) {
        sweep(parent, key+'_'+side, slot, path.map(([x,...values]) => [sign*x,...values]), sides, smooth, hint);
    }

    // The main eyes are tipped toward the space the top-down camera sees.
    part('head','eye_socket',2,[
        [2.77,10.2,-10.6,1.63],[2.98,10.95,-11.87,2.72],
        [3.04,11.15,-12.24,2.61],[3.04,11.38,-12.65,2.19]
    ], 16, true, right);
    part('head','eye_iris',4,[
        [3.02,11.39,-12.49,2.26],[3.04,11.8,-13.1,2.12],
        [3.04,12.05,-13.53,1.60],[3.04,12.26,-13.82,.91]
    ], 16, true, right);
    part('head','eye_pupil',2,[
        [3.0,12.06,-13.56,.74,1.32],[3.0,12.27,-13.85,.64,1.09],[3,12.4,-13.97,.28,.66]
    ], 12, true, right);
    part('head','eye_glint',5,[
        [2.5,12.56,-13.55,.29],[2.5,12.65,-13.71,.26],[2.5,12.72,-13.82,.11]
    ], 8, true, right);
    for (let i=0;i<3;i++) {
        const x=5.02+i*.78, y=11.8-i*.11, z=-10.64+i*1.35, radius=1.12-i*.2;
        part('head','lateral_eye_'+i, i===1?5:4, [
            [x-.16,y-.92,z+.2,radius*.7], [x,y,z,radius],
            [x+.2,y+.68,z-.13,radius*.66], [x+.25,y+.94,z-.15,.19]
        ], 10, true, right);
    }
    part('head','temple_keel',3,[
        [5.15,10.4,-11.65,.17,.22], [6.45,11.8,-10.65,.83,1.21],
        [6.89,12.15,-8.84,.93,1.25], [6.39,11.7,-6.55,.77,1.12],
        [5.72,10.38,-5.43,.12,.17]
    ], 8, false);
    part(jaw,'jaw_muscle',7,[
        [3.64,6.9,-10.28,1.33],[4.7,6.45,-12.29,1.72,1.62],
        [4.71,6.15,-14.04,1.35],[4.1,6.08,-15.31,.61]
    ]);
    part(jaw,'jaw_shell',1,[
        [4.12,7.02,-10.95,.82,1.18],[5.16,7.18,-12.74,1.26,1.58],
        [5.13,7.29,-14.15,1.02,1.36],[4.39,7.18,-15.65,.46,.61]
    ], 10);
    part(jaw,'fang',6,[
        [4.53,6.77,-14.8,1.03,.82],[4.08,6.57,-16.1,.97,.74],
        [3.24,6.24,-17.07,.71,.56],[1.94,5.45,-17.72,.42,.33],[1.43,4.33,-17.38,.05,.06]
    ], 10);

    // Stacked abdominal plates lean outward so both gaps and edges read from above.
    for (let i=0;i<3;i++) {
        const z=4+i*2.7, widen=i===1?.7:0;
        part('abdomen','abdominal_lamella_'+i,1,[
            [1.32,10.15,z,.55,.88],[2.85,11.23,z+.72,1.55,2.1],
            [4.35+widen,10.34,z+1.52,1.78,1.98],[5.25+widen,8.86,z+2.35,1.05,1.35],
            [5.83+widen,7.14,z+3.33,.12,.17]
        ], 12,true,[0,0,1]);
        part('abdomen','lamella_edge_'+i,i===1?7:3,[
            [2.51,12.75,z+.64,.10,.28],[3.6,12.7,z+1.53,.39,.7],
            [4.97+widen,10.98,z+2.36,.51,.73],[5.56+widen,8.72,z+3.06,.1,.15]
        ], 8, true,[0,0,1]);
    }
    part('carapace','dorsal_slit',4,[
        [1.18,13.16,-5.62,.06,.22],[1.82,13.98,-4.29,.24,.68],
        [2.84,13.6,-2.66,.25,.58],[4.1,11.95,-1.45,.08,.23]
    ], 8);
    part('carapace','shoulder_shield',3,[
        [3.8,10.6,-3.3,.36,.68],[5.65,11.75,-1.45,.83,1.5],
        [6.43,10.83,.4,.77,1.26],[6.58,8.84,1.68,.09,.16]
    ], 8, false);
    bone('mount_carapace_'+side, [sign*5.7,12.33,-1.23], 'carapace');
    bone('fx_vent_dorsal_'+side, [sign*2.21,14.04,-3.67], 'carapace');
    part(silk,'spinneret_base',2,[
        [2.3,6.85,12.2,1.35],[2.64,6.33,14.08,1.84],
        [2.82,6.2,15.2,1.49],[2.73,6.43,15.97,1.13]
    ], 12);
    part(silk,'spinneret_aperture',4,[
        [2.74,6.38,15.79,.96],[2.72,6.47,16.13,.91],
        [2.62,6.62,16.38,.58]
    ], 12);
    part(silk,'spinneret_tip',2,[
        [2.66,6.54,16.23,.56],[2.61,6.62,16.43,.52],[2.59,6.67,16.55,.38]
    ], 10);
    bone('fx_silk_'+side,[sign*2.59,6.67,16.61],silk);
}

write(destination, skin(), [5,4,1]);
