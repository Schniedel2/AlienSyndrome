// Each fin is one closed volume with raised supports following the curved skin.
// The station fields are span, height, leading edge, trailing edge and thickness radius.
const stations = [
    [4.1, 8.45, -8.65, 8.05, 2.45],
    [6.1, 8.7, -10.35, 8.72, 2.66],
    [8.4, 8.55, -11.12, 8.19, 2.34],
    [11.15, 8.05, -10.95, 7.24, 1.91],
    [13.7, 7.88, -9.27, 6.01, 1.44],
    [16, 8.4, -7.43, 6.08, 1.19],
    [18.4, 9.0, -5.15, 7.09, .86],
    [20.7, 10.02, -2.0, 8.08, .63],
    [22.45, 11.03, .79, 9.05, .43],
    [23.68, 11.96, 3.78, 9.63, .28],
    [24.55, 12.62, 6.4, 9.75, .16],
    [24.92, 12.98, 9.19, 9.39, .061],
];

const profile = stations.map(([x, y, leading, trailing, radius]) =>
    [x, y, (leading + trailing) / 2, radius, (trailing - leading) / 2]);
const add = (a, b) => a.map((v, i) => v + b[i]);
const sub = (a, b) => a.map((v, i) => v - b[i]);
const scale = (vector, scalar) => vector.map(value => value * scalar);
const unit = vector => scale(vector, 1 / Math.hypot(...vector));
const cross = ([x, y, z], [u, v, w]) => [y*w-z*v, z*u-x*w, x*v-y*u];

// Evaluate the frame of the matching sweep so the details follow the skin in 3D.
let up = [0, 1, 0];
const frames = profile.map((_, index) => {
    const before = profile[Math.max(0, index - 1)].slice(0, 3);
    const after = profile[Math.min(profile.length - 1, index + 1)].slice(0, 3);
    const tangent = unit(sub(after, before));
    const chord = unit(cross(tangent, up));
    up = cross(chord, tangent);
    return { normal: up, chord };
});

export function buildFins({ bone, sweep }) {
    for (const sign of [-1, 1]) {
        const side = sign < 0 ? 'left' : 'right';
        const group = 'wing_' + side;
        const mirror = ([x, ...rest]) => [sign * x, ...rest];
        bone(group, mirror([5.15, 8.65, -.15]));
        bone('fx_wingtip_' + side, mirror([24.92, 12.98, 9.32]), group);
        sweep(group, 'fin_membrane_' + side, 3, profile.map(mirror), 24);

        // A chord fraction of -1 is the front lip. Raised features overlap the skin.
        function seam(name, color, points, sides=8) {
            const path = points.map(([index, fraction, lift, depth, width]) => {
                const [x, y, z, thickness, span] = profile[index];
                const { normal, chord } = frames[index];
                const height = thickness * Math.sqrt(1 - fraction * fraction) + lift;
                const position = add(add([x, y, z], scale(normal, height)), scale(chord, fraction * span));
                return [...mirror(position), depth, width];
            });
            sweep(group, name + '_' + side, color, path, sides);
        }

        seam('leading_cartilage', 1, [
            [0,-.8,0,.49,1.14], [1,-.79,.02,.69,1.73], [2,-.81,.06,.73,1.77],
            [3,-.84,.12,.58,1.54], [4,-.86,.13,.52,1.32], [5,-.87,.11,.44,1.04],
            [6,-.87,.10,.39,.87], [7,-.83,.08,.28,.65], [8,-.81,.02,.19,.55],
            [9,-.73,0,.13,.37], [10,-.61,0,.09,.26], [11,-.04,0,.028,.052],
        ], 10);
        seam('dorsal_rib_outer', 1, [
            [0,-.46,.01,.62,1.4], [1,-.43,.04,.68,1.28], [2,-.39,.06,.56,1.06],
            [3,-.38,.05,.41,.8], [4,-.31,.06,.31,.59], [5,-.22,.05,.23,.49],
            [6,-.09,.04,.16,.34], [7,.03,.00,.075,.2], [8,.13,0,.03,.08],
        ]);
        seam('dorsal_rib_mid', 1, [
            [0,-.04,0,.57,1.25], [1,.06,.0,.58,1.18], [2,.19,.03,.46,.95],
            [3,.31,.02,.36,.78], [4,.44,.03,.3,.56], [5,.58,.02,.22,.46],
            [6,.61,.02,.15,.31], [7,.65,0,.08,.19], [8,.78,0,.03,.06],
        ]);
        seam('dorsal_rib_inner', 0, [
            [0,.38,0,.43,.98], [1,.49,.01,.37,.84], [2,.62,.01,.27,.68],
            [3,.73,.02,.22,.61], [4,.83,.03,.14,.42], [5,.91,.01,.045,.095],
        ]);
        seam('trailing_trim', 7, [
            [1,.92,-.03,.22,.68], [2,.937,-.02,.18,.52], [3,.94,0,.15,.48],
            [4,.95,0,.14,.45], [5,.947,.02,.13,.37], [6,.94,.015,.11,.31],
            [7,.94,.01,.075,.25], [8,.92,0,.073,.2], [9,.89,0,.067,.16], [10,.82,0,.028,.071],
        ]);
        seam('broad_light_channel', 4, [
            [1,-.61,0,.12,.24], [2,-.61,.045,.18,.47], [3,-.6,.035,.16,.46],
            [4,-.57,.02,.14,.36], [5,-.51,0,.093,.3], [6,-.49,0,.06,.16], [7,-.44,-.01,.026,.057],
        ]);
        seam('tip_light_channel', 4, [
            [7,-.15,-.02,.052,.11], [8,-.18,.012,.09,.25], [9,-.24,.018,.083,.32],
            [10,-.23,.006,.062,.28], [11,-.03,0,.031,.045],
        ]);
    }
}
