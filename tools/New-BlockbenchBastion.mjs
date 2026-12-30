// Original Void Relay creature. Node 22+, no dependencies. See Content/Models/ASSET-STANDARD.md.
import { createHash } from 'node:crypto';
import { writeFileSync } from 'node:fs';
import { crc32, deflateSync } from 'node:zlib';
import { buildLegs } from './BastionLegs.mjs';

const name = 'Alien_Bastion_01';
const destination = new URL('../Content/Models/' + name + '.bbmodel', import.meta.url);
const tau = 2 * Math.PI;
const up = [0,1,0], right = [1,0,0], zero = [0,0,0];
const add = (a,b) => a.map((v,i) => v + b[i]);
const sub = (a,b) => a.map((v,i) => v - b[i]);
const mul = (a,s) => a.map(v => v*s);
const cross = ([x,y,z],[u,v,w]) => [y*w-z*v,z*u-x*w,x*v-y*u];
const unit = a => mul(a, 1 / Math.hypot(...a));
const rounded = a => a.map(v => +v.toFixed(4));
function uuid(key) {
    const h = createHash('sha256').update(name + '/' + key).digest('hex');
    return [h.slice(0,8), h.slice(8,12), '4'+h.slice(13,16), '8'+h.slice(17,20), h.slice(20,32)].join('-');
}

// Eight continuous wraps, indexed by runtime material slot. Longitudinal
// grain, growth lines and mottling follow the curvature of each shell.
const tile = 128, width = tile * 4, height = tile * 2;
function skin() {
    const base = [
        [67,40,52], [50,109,119], [24,30,46], [212,81,35],
        [241,68,9], [255,170,54], [238,209,155], [149,37,35]
    ];
    const stride = 1 + width*3;
    const rows = Buffer.alloc(height * stride);
    let seed = 809;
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
            const edge = slot===1 ? (c===2 ? 40 : 25)*vein*v : 0;
            rows[y*stride+1+x*3+c] = Math.min(255, Math.round(base[slot][c]*shade + edge));
        }
    }
    function chunk(tag,data) {
        const chunk = Buffer.alloc(12+data.length);
        chunk.writeUInt32BE(data.length);
        chunk.write(tag,4);
        data.copy(chunk,8);
        chunk.writeUInt32BE(crc32(chunk.subarray(4,-4)), chunk.length-4);
        return chunk;
    }
    const header = Buffer.alloc(13);
    header.writeUInt32BE(width); header.writeUInt32BE(height,4);
    header[8]=8; header[9]=2;
    return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),
        chunk('IDAT',deflateSync(rows)),chunk('IEND',Buffer.alloc(0))]).toString('base64');
}

const elements = [], groups = [], outliner = [], tree = new Map(), names = new Set();
function bone(key, origin, parent='root') {
    const node = {uuid:uuid(key), children:[], isOpen:key==='root'};
    const group = {...node, name:key, origin, rotation:zero, export:true, visibility:true, children:[]};
    groups.push(group);
    if (key==='root') outliner.push(node);
    else {
        tree.get(parent).node.children.push(node);
        tree.get(parent).group.children.push(node.uuid);
    }
    tree.set(key,{node,group});
}

// Sweep elliptical stations along a transported frame. The first transverse
// axis follows the supplied hint. Both caps share the boundary loop.
function sweep(parent,key,color,path,sides=8,smooth=true,hint=up) {
    if (names.has(key)) throw Error('Duplicate mesh ' + key);
    names.add(key);
    const vertices={}, faces={};
    const mesh={name:key, type:'mesh', uuid:uuid(key), color, origin:zero, rotation:zero,
        shading:smooth?'smooth':'flat', export:true, visibility:true, vertices, faces};
    elements.push(mesh);
    tree.get(parent).node.children.push(mesh.uuid);
    tree.get(parent).group.children.push(mesh.uuid);
    const vertex = (i,j) => 'v'+(i*sides+j%sides);
    const last=path.length-1, centers=path.map(p => p.slice(0,3));
    let count=0;
    function face(corners) {
        const uv={};
        for (const [id,u,v] of corners)
            uv[id]=rounded([(color%4)*tile+2+124*u, Math.floor(color/4)*tile+2+124*v]);
        faces['f'+count++]={vertices:corners.map(c => c[0]), uv, texture:0};
    }
    for (let i=0;i<=last;i++) {
        const tangent=unit(sub(centers[Math.min(last,i+1)],centers[Math.max(0,i-1)]));
        const b=unit(cross(tangent,hint));
        hint=cross(b,tangent);
        const [, , ,ra,rb=ra]=path[i];
        for (let j=0;j<sides;j++) {
            const angle=tau*j/sides;
            const offset=add(mul(hint,Math.cos(angle)*ra),mul(b,Math.sin(angle)*rb));
            const point=rounded(add(centers[i],offset));
            if (!point.every(Number.isFinite) || ra<=0 || rb<=0) throw Error(key+' invalid station '+i);
            vertices[vertex(i,j)]=point;
        }
    }
    const corner=(i,j) => [vertex(i,j), j/sides, i/last];
    for (let i=0;i<last;i++) for (let j=0;j<sides;j++)
        face([corner(i,j),corner(i,j+1),corner(i+1,j+1),corner(i+1,j)]);
    for (const i of [0,last]) {
        const cap=(j) => [vertex(i,j),.5+.45*Math.cos(tau*j/sides),.5+.45*Math.sin(tau*j/sides)];
        vertices['c'+i]=centers[i];
        for (let j=0;j<sides;j++) {
            const pair=[cap(j),cap(j+1)];
            if (!i) pair.reverse();
            face([['c'+i,.5,.5],...pair]);
        }
    }
}

bone('root',zero);
bone('carapace',[0,8,2]);
bone('head',[0,8,-7]);
buildLegs({bone,sweep});


// A deep belly and overlapping abdominal segments support the opening shell.
sweep('carapace','thorax',2,[
    [0,7,-10,2,3],[0,7,-6,4.2,8],[0,8,0,5.4,10.6],
    [0,8,6,5.2,10],[0,8,10,3.8,7.3],[0,7,13,1.3,3]],16);
for (let i=0;i<3;i++) {
    const z=8+i*2.35, w=8-i*1.65, y=8.4-i*.38;
    sweep('carapace','abdominal_scale_'+i,1,[
        [0,y,z-2,3.6,w*.83],[0,y,z,4.7-i*.59,w],[0,y,z+1.4,4-i*.54,w*.85],
        [0,y-.2,z+2.6,2.4,w*.42]],12);
    sweep('carapace','abdominal_suture_'+i,4,[
        [0,y,z+.7,3.5-i*.5,w*.8],[0,y,z+1.36,4.32-i*.54,w*.88],
        [0,y,z+1.82,3.91-i*.54,w*.76],[0,y,z+2.2,2.4-i*.4,w*.54]],12);
}
sweep('carapace','heart_socket',2,[[0,9,1,5],[0,12,1,6.6],[0,13,1,6.15]],16,true,right);
sweep('carapace','magma_sac',4,[[0,12,1,5],[0,13,1,5.6],[0,14.4,1,4.2],[0,15,1,2.5]],16,true,right);
sweep('carapace','ignition_pearl',5,[[0,14,1,2.9],[0,15.2,1,2.5],[0,15.8,1,.95]],12,true,right);
bone('hit_center',[0,12,0],'carapace');
bone('mount_carapace_top',[0,15.85,1],'carapace');

// Snout, hooked upper beak, split lower jaw and a high cluster of eyes.
sweep('head','occiput',2,[
    [0,8,-15,1.8,2.5],[0,8,-12,3.55,5.15],[0,8.5,-9,4.45,6.4],[0,8,-5,3.8,5.9]],12);
sweep('head','brow_shield',1,[
    [0,10.8,-14.5,.4,1.2],[0,11,-12.7,1.45,3.7],[0,11.8,-10,2.25,5.7],
    [0,12.5,-7.2,2.3,5.8],[0,12.4,-5,1.1,3.3]],12);
sweep('head','rostrum',6,[[0,11,-12,1.5,1.3],[0,10,-14,1.52,1.17],
    [0,8.3,-15.65,1.04,.8],[0,6.8,-16,.09,.07]],8,true,right);
sweep('head','crown_keel',3,[[0,11.45,-14,.27,.15],[0,13.2,-11,.8,1.1],
    [0,14,-8,1.23,1.65],[0,14.9,-5.1,.12,.08]],8,false);
bone('fx_mouth',[0,6.7,-15.3],'head');
bone('fx_attack_primary',[0,7,-16.3],'head');
for (const s of [-1,1]) {
    const side=s<0?'left':'right';
    const plate='mantle_'+side, claw='limb_'+side;
    bone(plate,[s*9,10,1]);
    bone(claw,[s*6.8,7.2,-5.9]);
    function part(parent,key,slot,path,n=8,smooth=true,hint=up) {
        sweep(parent,key+'_'+side,slot,path.map(([x,...rest]) => [s*x,...rest]),n,smooth,hint);
    }
    // Each half opens around the outside edge, carrying its own exhaust port.
    part(plate,'elytron',1,[
        [5,11,-7.7,1,2.1],[5.3,12,-5.1,3.35,4.85],[5.55,12.6,-1.7,4.15,5.24],
        [5.66,12.6,2.4,4.25,5.34],[5.5,12,6,3.8,5],[4.4,11.6,9,2.75,3.95],
        [2.4,11.2,12.8,.45,.65]],14);
    part(plate,'hot_inner_lip',4,[
        [2.2,13,-5,.15],[1.15,14.6,-2,.54],[1.15,14.65,2.3,.52],
        [1.32,14.45,5.5,.47],[2.65,13.4,9,.16]]);
    part(plate,'dorsal_carina',3,[
        [5.8,14,-5,.34,.45],[4.8,16,-2,1.05,1.5],[4.15,16.45,2,.92,1.35],
        [3.55,15.6,5.4,.74,1.09],[2.85,13.45,10,.1,.13]],8,false);
    for(let i=0;i<3;i++) {
        const z=-5.4+3.9*i;
        const x=i===0?10.6:i===1?11.2:10.4;
        part(plate,'scute_'+i,1,[
            [6,12,z-2,1.25,2],[8,13.35,z,2.35,3.1],[x,13.67,z+2,1.9,2.45],
            [x+1.15,14.1,z+4,.85,1.31],[x+2.1,14.8,z+5.8,.085,.1]],8);
        part(plate,'scute_mark_'+i,3,[
            [6.9,15.35,z-.35,.15,.31],[8.6,15.61,z+.82,.52,1.1],
            [x,15.4,z+2.3,.38,.84],[x+1.5,14.95,z+4.4,.07,.07]],6,false);
    }
    part(plate,'spiracle',2,[[6.9,13,4,2.68],[7,15.7,5.5,2.9],
        [7,17,6.3,2.48],[7,17.4,6.55,2.2]],12,true,right);
    part(plate,'spiracle_rim',3,[[7,16.9,6.36,2.47],[7,17.4,6.61,2.56],
        [7,17.8,6.81,2.15]],12,true,right);
    part(plate,'vent_tissue',4,[[7,17.4,6.61,1.87],[7,17.94,6.88,1.87]],12,true,right);
    part(plate,'vent_throat',2,[[7,17.8,6.81,1.14],[7,18,6.91,1.27]],12,true,right);
    bone('fx_vent_dorsal_'+side,[s*7,18.05,6.93],plate);
    bone('mount_carapace_'+side,[s*9,15.7,1],plate);

    part('head','cheek_horn',6,[[3.6,10.7,-10,1.55,1.46],[5.48,12.2,-10.25,1.75,1.4],
        [6.7,14.4,-10.1,1.26,1.05],[7.6,16.3,-9.6,.85,.66],
        [s<0?8.23:7.95,s<0?18.5:17.2,s<0?-8:-8.92,s<0?.06:.52]],9,true,[0,0,1]);
    part('head','mandible',6,[[4,7.6,-11,1.61],[4.55,7,-13.6,1.5],
        [4,6.78,-15.46,1.1],[2.8,6.95,-16.95,.76],[1,7.9,-17.8,.06]]);
    part('head','orbital_crest',2,[[1.04,10.2,-14.2,.52,.52],[2.55,11.15,-13.31,1.51,1.51],
        [4.1,11.55,-12,1.25,1.4],[5.48,12,-10.1,.37,.45]]);
    for(let i=0;i<3;i++) {
        const x=2.18+i*1.23,y=11.46+i*.41,z=-14.16+i*.99,r=1.04-i*.21;
        part('head','ocellus_'+i, i===0?5:4,[[x,y-.78,z+.76,r*.7],[x,y,z,r],
            [x,y+.42,z-.45,r*.69],[x,y+.52,z-.55,r*.33]],8,true,right);
    }

    part(claw,'brachium',2,[[5.9,7,-5,2.45],[9,7.1,-7.4,2.64,2.25],
        [12.26,7.7,-9.6,2.14,1.91],[13.2,8.8,-11.8,1.8]]);
    part(claw,'gripping_pad',7,[[11.55,8,-8,1.82],[12.15,8.2,-11,2.4],
        [11.5,8.6,-13,1.45],[9.2,9,-14.5,.22]]);
    part(claw,'great_gauntlet',1,[[9.8,8.3,-7.15,1.46,1.31],[12.7,9,-8.94,3.22,2.98],
        [13.9,9.52,-11,3.65,3.22],[13.8,9.65,-13.5,2.72,2.39],[12.4,9.8,-15,1.27,1.7]],10);
    part(claw,'gauntlet_flare',3,[[10.8,10.06,-8,.6,.7],[12.8,12,-9,1.19,1.64],
        [14,12.65,-11,1.27,1.82],[14,12.12,-13.21,.92,1.09],[12.65,11,-15.35,.04,.05]]);
    part(claw,'sickle',6,[[14.2,9.2,-12,2.56,1.94],[13.7,9.55,-14.41,2.31,1.91],
        [12.2,9.89,-16.44,1.94,1.63],[10,10.4,-17.88,1.41,1.2],
        [7.6,11.5,-18.48,.86,.72],[5.45,13.3,-18.44,.05,.06]],10);
    part(claw,'sickle_tooth',6,[[12.44,9,-14,1.13],[10.7,9.11,-15,.84],[8.4,9.7,-15.77,.05]],7);
    part(claw,'fire_line',4,[[11.4,11.34,-8.9,.13],[12.45,12.53,-10,.54],
        [12.8,12.91,-11.65,.48],[12.67,11.91,-13.6,.11]],6);
}

const model={meta:{format_version:'5.0',model_format:'free',box_uv:false},name,
    model_identifier:name, resolution:{width,height},elements,groups,outliner,animations:[],
    textures:[{name:name+'.png',id:'0',uuid:uuid('skin'),width,height,uv_width:width,uv_height:height,
        render_mode:'default',wrap_mode:'clamp',source:'data:image/png;base64,'+skin()}]};
writeFileSync(destination,JSON.stringify(model),{flag:process.argv.includes('--replace')?'w':'wx'});
console.log(name, elements.length, 'meshes', groups.length,'groups');

