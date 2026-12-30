import { createHash } from 'node:crypto';
import { writeFileSync } from 'node:fs';
import { crc32, deflateSync } from 'node:zlib';

export const tile = 128, width = tile * 4, height = tile * 2;

export function encodeRgbAtlas(rows) {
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

const tau = 2 * Math.PI;
const up = [0,1,0], zero = [0,0,0];
const add = (a,b) => a.map((v,i) => v + b[i]);
const sub = (a,b) => a.map((v,i) => v - b[i]);
const mul = (a,s) => a.map(v => v*s);
const cross = ([x,y,z],[u,v,w]) => [y*w-z*v,z*u-x*w,x*v-y*u];
const unit = a => mul(a, 1 / Math.hypot(...a));
const rounded = a => a.map(v => +v.toFixed(4));

export function createBlockbenchModel(name) {
    function uuid(key) {
        const h = createHash('sha256').update(name + '/' + key).digest('hex');
        return [h.slice(0,8), h.slice(8,12), '4'+h.slice(13,16), '8'+h.slice(17,20), h.slice(20,32)].join('-');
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

    function write(destination, atlas, visibleBox) {
        const model = {meta:{format_version:'5.0',model_format:'free',box_uv:false},name,
            model_identifier:name, resolution:{width,height},visible_box:visibleBox,elements,groups,outliner,animations:[],
            textures:[{name:name+'.png',id:'0',uuid:uuid('skin'),width,height,uv_width:width,uv_height:height,
                render_mode:'default',wrap_mode:'clamp',source:'data:image/png;base64,'+atlas}]};
        writeFileSync(destination, JSON.stringify(model), {flag:process.argv.includes('--replace')?'w':'wx'});
        console.log(name, elements.length, 'meshes', groups.length, 'groups');
    }

    return {bone, sweep, write};
}
