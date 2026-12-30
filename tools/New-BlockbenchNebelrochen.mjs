// Original Void Relay creature. Node 22.2+, no dependencies.
import { createBlockbenchModel, encodeRgbAtlas, tile, width, height } from './BlockbenchCreature.mjs';
import { buildFins } from './NebelrochenFins.mjs';

const name = 'Alien_Nebelrochen_01';
const destination = new URL('../Content/Models/' + name + '.bbmodel', import.meta.url);
const {bone, sweep, write} = createBlockbenchModel(name);
const up = [0,1,0], right = [1,0,0];

function skin() {
    const palette = [
        [72,47,83], [46,104,121], [25,41,61], [109,162,183],
        [204,64,160], [246,180,233], [218,217,201], [174,89,121]
    ];
    const stride = 1 + width * 3;
    const pixels = Buffer.alloc(height * stride);
    let seed = 5524;
    for (let y=0; y<height; y++) for (let x=0; x<width; x++) {
        const slot = Math.floor(y / tile) * 4 + Math.floor(x / tile);
        const u = (x % tile - 2) / 124 * 2 * Math.PI;
        const v = (y % tile - 2) / 124;
        seed = (Math.imul(seed,1664525) + 1013904223) >>> 0;
        const grain = seed / 4294967296 - .5;
        const curl = .46 * Math.sin(3*u + v*12) + .28 * Math.sin(7*u - v*22);
        const flow = Math.cos(9*u + v*16 + curl*4);
        const stipple = Math.sin(31*u + v*91) * Math.sin(14*u - v*74);
        const ribs = Math.pow(.5 + .5*Math.sin(v*50 + curl*3),9);
        let shade = 1 + .19*curl + .072*flow + grain*.09 + stipple*.045;
        if (slot === 3) shade *= .98 - .22*Math.pow(v, 3) + .07*ribs;
        if (slot === 1) shade *= .94 + .23*v + .13*ribs;
        if (slot === 4 || slot === 5) shade = .88 + flow*.07 + curl*.17;
        for (let c=0; c<3; c++) {
            const hue = slot===3 ? (c === 0 ? 34 : c === 2 ? 19 : -12) * ribs * (.5+v*.5) : 0;
            pixels[y*stride+1+x*3+c] = Math.max(0, Math.min(255, Math.round(palette[slot][c]*shade+hue)));
        }
    }
    return encodeRgbAtlas(pixels);
}

bone('root', [0,0,0]);
bone('carapace', [0,8.5,0]);
bone('head', [0,8.4,-7.2], 'carapace');
bone('tail', [0,7.8,8.5], 'carapace');
buildFins({bone,sweep});

// A laterally broad chest and raised dorsal keel read as volume from the floor and from above.
sweep('carapace','ventral_body',0,[
    [0,7.35,-11.2,1.3,2.1], [0,7.25,-8.7,2.45,5.75], [0,7.15,-3.35,3.8,7.65],
    [0,7.2,1.9,3.65,7], [0,7.05,6.65,2.7,4.6], [0,7.65,11.3,1.05,1.85]
], 20);
sweep('carapace','pearlescent_back',1,[
    [0,8.4,-10.65,1.6,3.68], [0,9.12,-6.85,3.55,6.52], [0,9.55,-2.8,4.65,7.45],
    [0,9.35,2.0,4.51,6.95], [0,9.1,6.2,3.0,4.6], [0,8.8,9.85,1.36,2.15]
], 20);
sweep('carapace','raised_dorsal_keel',2,[
    [0,11.9,-6.85,.85,1.28],[0,13.2,-2.4,1.84,2.97],
    [0,13.72,2.1,2.05,3.05],[0,11.88,6.7,1.7,2.16],[0,10.05,9.65,.43,.43]
], 14);
sweep('carapace','dorsal_pinnacle',3,[
    [0,14.18,-3.75,.4,.45],[0,15.2,-.92,1.39,1.03],[0,16.3,1.1,1.46,.65],
    [0,16.2,3.15,1.02,.37],[0,15.42,5.41,.054,.09]
], 10);
sweep('carapace','keel_glow',4,[
    [0,14.92,-3.08,.1,.23],[0,16.12,-1.25,.25,.48],[0,17.42,.84,.21,.36],
    [0,17.2,2.72,.12,.19],[0,16.28,4.19,.05,.11]
], 8);
bone('hit_center',[0,9.8,-1.6],'carapace');
bone('mount_carapace_top',[0,13.95,5.4],'carapace');

sweep('head','cranial_mask',1,[
    [0,8.73,-14.2,1.29,2.9],[0,9.28,-12.5,2.16,4.56],
    [0,9.63,-10,2.57,5.89],[0,9.67,-7.22,2.51,5.72],[0,9,-5.62,1.3,3.6]
], 18);
sweep('head','mouth_cavity',2,[
    [0,6.94,-14.31,.8,2.85],[0,7.24,-12.84,1.28,4.64],[0,7.15,-10.44,1.55,5.44]
], 14);
sweep('head','oral_lure',5,[
    [0,7.15,-14.64,.52,1.22],[0,7.32,-14.2,.72,1.58],[0,7.3,-13.26,.74,2.14]
], 14);
bone('fx_mouth',[0,7.1,-14.42],'head');
bone('fx_attack_primary',[0,7.22,-15],'head');
bone('fx_scan',[0,10.4,-14.14],'head');

// A common stalk branches into two independently hinged ribbons.
sweep('tail','tail_peduncle',2,[
    [0,7.65,8.4,1.43,2.4],[0,8.31,11.55,1.52,2.22],[0,8.37,14.3,.99,1.75],
    [0,8,16.66,.47,.54]
], 12);
for (const sign of [-1,1]) {
    const side = sign < 0 ? 'left' : 'right';
    const tailFin = 'tail_fin_' + side;
    const feeler = 'oral_fin_' + side;
    bone(tailFin,[sign * 1.15,8.25,12.95],'tail');
    bone(feeler,[sign * 3.65,8.25,-11.9],'head');
    function part(parent, key, slot, path, sides=10, smooth=true, hint=up) {
        sweep(parent,key+'_'+side,slot,path.map(([x,...values]) => [sign*x,...values]),sides,smooth,hint);
    }
    part('head','ocular_pit',2,[
        [3.05,10.61,-12,1.02,1.18],[4.18,11.13,-11.65,1.18,1.64],
        [5.26,10.91,-10.25,.78,1.2],[5.49,10.32,-9.6,.24,.31]
    ], 12, true,[0,0,1]);
    part('head','sensor_lens',4,[
        [3.12,11.53,-12.68,.13,.35],[4.11,12.19,-12.12,.64,.98],
        [4.67,12.02,-11.28,.53,.76],[5.14,11.44,-10.54,.12,.31]
    ], 12, true,[0,0,1]);
    part('head','sensor_highlight',5,[
        [3.89,12.69,-12.29,.11,.21],[4.18,12.78,-12.02,.16,.29],[4.48,12.65,-11.67,.11,.18]
    ], 8,true,[0,0,1]);
    part(feeler,'swept_cephalic_lobe',3,[
        [3.74,9.03,-11.35,1.18,1.47],[4.67,8.42,-13.4,1.05,1.34],
        [4.8,8.31,-15.5,.87,1.0],[4.04,8.85,-17.35,.67,.67],
        [2.77,9.75,-18.45,.25,.37],[2.28,10.2,-18.76,.08,.11]
    ], 12);
    part(feeler,'cephalic_spine',6,[
        [4.86,8.25,-14.21,.31,.43],[5.13,8.71,-15.45,.42,.49],
        [4.61,9.32,-16.97,.34,.37],[3.3,10.28,-18.34,.08,.11]
    ]);
    for (let i=0; i<3; i++) {
        const z = i * 2.45 - 4.1;
        part('carapace','gill_pocket_'+i,2,[
            [2.83,13.06,z,.27,.39],[4.48,12.57,z+.78,.77,1.11],
            [6.11,11.25,z+2,.65,.95],[7.38,9.55,z+2.99,.16,.32]
        ], 10, true,[0,0,1]);
        part('carapace','gill_fluorescence_'+i,4,[
            [3.12,13.31,z+.1,.12,.25],[4.72,13.04,z+.81,.38,.63],
            [6.14,11.8,z+2.06,.37,.71],[7.3,10.05,z+2.77,.08,.21]
        ], 10, true,[0,0,1]);
    }
    bone('mount_carapace_'+side,[sign * 5.67,11.87,3.64],'carapace');
    bone('fx_vent_dorsal_'+side,[sign * 4.7,13.37,-.84],'carapace');
    part(tailFin,'tail_spar',1,[
        [1.01,8.28,12.15,.84,1.02],[2.2,8.21,14.9,.85,1.44],
        [3.65,7.9,18.64,.71,1.72],[5.1,8.37,21.44,.55,1.26],
        [6.08,9.62,23.41,.24,.77],[6.62,10.45,24.45,.064,.13]
    ], 14);
    part(tailFin,'tail_vane',3,[
        [2.38,8.48,14.92,.17,.7],[3.21,8.65,17.62,.44,1.56],
        [4.45,8.85,19.94,.39,1.94],[5.97,9.8,22.72,.3,1.07],
        [7.03,10.68,24.45,.06,.12]
    ], 12);
    part(tailFin,'tail_organ',7,[
        [3.46,8.95,16.84,.12,.31],[4.06,9.11,18.48,.46,.91],
        [4.92,9.43,20.39,.33,.79],[5.93,10.07,22.52,.083,.15]
    ]);
    part(tailFin,'tail_lumen',4,[
        [3.89,9.42,18.04,.10,.26],[4.61,9.59,19.62,.21,.49],
        [5.13,9.85,21.08,.19,.33],[5.84,10.32,22.51,.055,.12]
    ]);
    bone('fx_tail_'+side,[sign * 7.03,10.68,24.45],tailFin);
}

write(destination, skin(), [6,4,1]);

