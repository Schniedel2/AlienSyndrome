// Swept profiles for the two fast legacy aliens. X/Z ground plane, head toward -Z.
const up = [0, 1, 0];
const right = [1, 0, 0];

function appendageSide(bone, sweep, sign) {
    const side = sign < 0 ? 'left' : 'right';
    const mirror = ([x, ...rest]) => [sign * x, ...rest];
    return {
        side,
        group: (key, point, parent = 'root') => bone(key + '_' + side, mirror(point), parent),
        shape: (parent, key, slot, path, sides = 8, smooth = true, hint = up) =>
            sweep(parent, key + '_' + side, slot, path.map(mirror), sides, smooth, mirror(hint))
    };
}

// The armoured upper leg, joint and hooked talon stay under one moving hip pivot.
function groundLeg(side, row, hip, knee, toe, bulk, illuminated) {
    const key = 'leg_' + row;
    const parent = key + '_' + side.side;
    side.group(key, hip);
    const [hx, hy, hz] = hip;
    const [kx, ky, kz] = knee;
    const [tx, , tz] = toe;
    const length = Math.hypot(tx - hx, tz - hz);
    const lateral = [(tz - hz) / length, 0, (hx - tx) / length];
    const part = (suffix, slot, rings, sides = 8, smooth = true) => side.shape(
        parent, key + '_' + suffix, slot,
        rings.map(([x, y, z, width, depth = width]) => [x, y, z, width * bulk, depth * bulk]),
        sides, smooth, lateral
    );
    part('femur', 2, [
        [hx - .62, hy - .17, hz, .68, .69],
        [(hx + kx) * .5, (hy + ky) * .5 - .27, (hz + kz) * .5, .82, .92],
        [kx - .52, ky + .05, kz, .65, .71],
        [kx + .24, ky - .31, kz, .33, .41]
    ]);
    part('femur_scale', 1, [
        [hx + .17, hy + .34, hz, .56, .34],
        [(hx + kx) * .5, (hy + ky) * .5 + .52, (hz + kz) * .5, 1.08, .68],
        [kx - .75, ky + .66, kz, .81, .63],
        [kx + .12, ky + .65, kz - .25, .085, .085]
    ], 9);
    part('hinge', 0, [
        [kx - .59, ky + .16, kz, .44, .42],
        [kx + .02, ky - .08, kz, .74, .7],
        [kx + .28, ky - .65, kz - .04, .56, .59],
        [kx + .04, ky - 1.25, kz - .12, .26, .24]
    ]);
    part('shin', 2, [
        [kx, ky - .51, kz, .48, .59],
        [kx * .55 + tx * .45, ky * .62, kz * .64 + tz * .36, .51, .53],
        [tx - .5, 2.67, tz * .8 + kz * .2, .38, .36],
        [tx - .3, 1.45, tz - .11, .26, .24]
    ]);
    part('shin_scale', 1, [
        [kx + .35, ky - .8, kz + .18, .35, .29],
        [kx * .55 + tx * .45 + .40, ky * .62, kz * .64 + tz * .36 + .10, .61, .4],
        [tx + .16, 2.67, tz * .8 + kz * .2, .38, .35],
        [tx + .12, 1.96, tz - .16, .055, .065]
    ], 7);
    part('toe', 6, [
        [tx - .28, 1.94, tz - .16, .31, .31],
        [tx, .98, tz, .38, .31],
        [tx, .36, tz, .22, .18],
        [tx, 0, tz, .06, .06]
    ], 8);
    if (illuminated)
        part('joint_seam', 4, [
            [kx - .60, ky + .77, kz - .31, .11, .12],
            [kx - .24, ky + .83, kz - .23, .24, .20],
            [kx + .19, ky + .67, kz - .12, .13, .12]
        ], 7);
    side.group('fx_foot_' + row, toe, parent);
}

function attachmentPoints(side, mounts, vent) {
    side.group('mount_carapace', mounts, 'carapace');
    side.group('fx_vent_dorsal', vent, 'carapace');
}

export function buildSkitter({ bone, sweep }) {
    bone('root', [0, 0, 0]);
    bone('carapace', [0, 7.5, 1.1]);
    bone('head', [0, 7.8, -3.2]);
    bone('tail', [0, 7.6, 6.7]);

    // Narrow waist, sloped front and raised pointed wing cases over a low torpedo body.
    sweep('carapace', 'thorax_muscle', 0, [
        [0, 7.0, -4.7, 1.8, 2.8], [0, 7.05, -2.35, 2.7, 3.65], [0, 7.25, .8, 3.4, 3.7],
        [0, 7.3, 4.3, 3.2, 3.25], [0, 7.45, 7.45, 1.3, 1.65]
    ], 14);
    sweep('carapace', 'raised_backbone', 2, [
        [0, 8.7, -3.5, 1.1, 1.1], [0, 10.1, -1.7, 2.2, 1.8], [0, 10.65, 1.8, 2.0, 2.15],
        [0, 10.45, 5.85, 1.55, 1.24], [0, 9.0, 7.65, .61, .69]
    ], 12);
    sweep('carapace', 'keel', 3, [
        [0, 10.95, -2.72, .24, .36], [0, 12.02, -.4, .77, .97], [0, 12.2, 2.6, .75, 1.11],
        [0, 11.6, 4.65, .58, .69], [0, 10.85, 6.58, .084, .1]
    ], 9);
    sweep('head', 'wedge_head', 2, [
        [0, 6.25, -8.45, .35, .69], [0, 7.07, -7.3, 1.25, 2.17],
        [0, 7.95, -5.48, 2.15, 2.7], [0, 7.95, -3.05, 2.05, 2.64]
    ], 14);
    sweep('head', 'low_mask', 1, [
        [0, 6.95, -8.66, .32, .62], [0, 8.02, -7.42, 1.15, 1.63],
        [0, 9.55, -5.56, 1.47, 2.38], [0, 9.48, -3.41, 1.0, 2.04]
    ], 13);
    sweep('tail', 'tail_shell', 1, [
        [0, 7.33, 6.20, 1.6, 1.64], [0, 7.57, 8.2, 1.35, 1.22], [0, 7.95, 10.35, .74, .72],
        [0, 8.44, 11.35, .44, .41]
    ], 12);
    sweep('tail', 'stinger', 6, [
        [0, 8.2, 10.93, .40, .42], [0, 8.48, 11.71, .4, .43], [0, 9.02, 12.79, .28, .3],
        [0, 9.42, 13.41, .05, .06]
    ], 9);

    for (const sign of [-1, 1]) {
        const side = appendageSide(bone, sweep, sign);
        groundLeg(side, 'front', [2.4, 6.55, -2.67], [6.9, 6.85, -4.12], [8.14, 0, -7.03], .79, true);
        groundLeg(side, 'middle', [2.79, 6.9, .8], [8.04, 7.5, 1.4], [9.44, 0, 1.82], .81, false);
        groundLeg(side, 'rear', [2.46, 6.63, 3.77], [6.82, 8.54, 6.02], [8.05, 0, 9.47], .91, true);
        side.shape('carapace', 'dorsal_elytron', 1, [
            [1.73, 9.55, -3.4, .8, .91], [2.1, 10.35, -1.58, 1.49, 1.52],
            [2.56, 10.45, 1.0, 1.7, 1.61], [2.53, 10.1, 4.07, 1.49, 1.5],
            [1.77, 9.45, 6.16, .98, .83], [1.03, 9.18, 8.34, .095, .09]
        ], 12);
        side.shape('carapace', 'outer_chitin', 3, [
            [2.67, 10.48, -2.7, .125, .32], [3.15, 11.48, -.82, .55, .81],
            [3.48, 11.61, 1.65, .61, .81], [3.37, 10.95, 4.03, .44, .63],
            [2.43, 9.83, 6.66, .08, .10]
        ], 8);
        side.shape('carapace', 'dorsal_amber', 4, [
            [.95, 11.14, -2.3, .11, .23], [1.93, 11.92, -.5, .24, .47],
            [2.1, 12.05, 1.65, .24, .46], [1.96, 11.60, 3.84, .19, .37], [1.34, 10.34, 6.75, .06, .13]
        ], 8);
        side.shape('carapace', 'separate_vent_socket', 2, [
            [2.91, 9.35, 2.35, 1.23], [3.07, 10.72, 2.62, 1.14],
            [3.27, 11.9, 2.96, .67]
        ], 10, true, right);
        side.shape('carapace', 'vent_ring', 5, [
            [3.21, 11.66, 2.89, .65], [3.29, 11.93, 2.96, .63], [3.35, 12.16, 3.03, .47]
        ], 10, true, right);
        side.shape('carapace', 'vent_mouth', 2, [
            [3.28, 12.03, 2.98, .28], [3.32, 12.20, 3.00, .29]
        ], 8, true, right);
        side.shape('head', 'eye_socket', 2, [
            [.6, 8.6, -7.78, .38, .47], [1.64, 9.48, -6.86, .63, .69], [2.29, 9.52, -5.62, .43, .48]
        ], 8);
        side.shape('head', 'forward_eye_slit', 5, [
            [.86, 8.99, -7.93, .09, .1], [1.6, 9.96, -6.89, .28, .38],
            [2.17, 9.94, -5.99, .24, .31], [2.43, 9.58, -5.48, .07, .08]
        ], 8);
        side.shape('head', 'barbed_cheek', 3, [
            [1.76, 8.04, -7.06, .48, .67], [2.68, 8.81, -6.2, .75, .76],
            [2.95, 9.51, -4.7, .48, .62], [3.14, 10.2, -3.24, .064, .06]
        ], 9);
        const jaw = 'limb_' + side.side;
        side.group('limb', [1.55, 5.9, -6.2]);
        side.shape(jaw, 'chelicera_pad', 7, [
            [1.45, 6.03, -5.93, .62], [1.48, 5.65, -7.16, .82], [1.13, 5.27, -7.98, .45]
        ], 9);
        side.shape(jaw, 'chelicera_hook', 6, [
            [1.44, 5.55, -7.48, .48], [1.63, 5.43, -8.45, .47], [1.24, 5.27, -9.25, .27],
            [.77, 5.51, -9.65, .065]
        ], 9);
        attachmentPoints(side, [2.67, 11.15, .95], [3.33, 12.24, 3]);
    }
    bone('mount_carapace_top', [0, 13, 2.5], 'carapace');
    bone('fx_mouth', [0, 5.8, -8.6], 'head');
    bone('fx_attack_primary', [0, 6, -9.17], 'head');
    bone('mount_tail_tip', [0, 9.42, 13.41], 'tail');
    bone('hit_center', [0, 8.15, .3], 'carapace');
}

export function buildSpitter({ bone, sweep }) {
    bone('root', [0, 0, 0]);
    bone('carapace', [0, 7.7, 1.9]);
    bone('head', [0, 7.4, -4.8]);
    bone('tail', [0, 7.5, 8.7]);

    // A soft-sided amphibia-like body carries two exposed, prominent pressure sacs.
    sweep('carapace', 'swollen_thorax', 0, [
        [0, 6.6, -5.4, 1.85, 3.32], [0, 6.85, -2.1, 3.6, 5.02], [0, 7.65, 2.56, 4.2, 5.42],
        [0, 7.28, 6.34, 3.7, 4.83], [0, 6.92, 9.87, 2.03, 2.54]
    ], 18);
    sweep('carapace', 'raised_sternum', 2, [
        [0, 6.28, -6.16, 1.35, 2.91], [0, 5.79, -3.17, 1.83, 4.42],
        [0, 5.42, 2.1, 1.67, 4.67], [0, 5.53, 7.3, 1.38, 3.85], [0, 6.2, 9.55, .68, 1.99]
    ], 15);
    sweep('carapace', 'spinal_crown', 1, [
        [0, 9.0, -4.57, 1.15, 1.51], [0, 10.7, -2.53, 2.2, 2.29],
        [0, 12.1, .95, 2.08, 2.29], [0, 11.7, 5.52, 1.9, 1.92], [0, 9.18, 8.82, .72, 1.39]
    ], 14);
    sweep('carapace', 'dorsal_spine_shine', 3, [
        [0, 11.39, -3.67, .17, .42], [0, 13.12, -1.83, .67, .86], [0, 14.27, 1.4, .62, .91],
        [0, 13.40, 4.41, .51, .78], [0, 12.15, 6.17, .09, .14]
    ], 9);
    sweep('head', 'wide_flat_skull', 1, [
        [0, 7.3, -10.21, 1.62, 3.23], [0, 7.57, -8.91, 2.54, 4.28], [0, 8.03, -6.87, 2.81, 4.62],
        [0, 8.37, -4.27, 2.12, 4.08]
    ], 18);
    sweep('head', 'oral_inner_cavity', 2, [
        [0, 5.83, -10.61, .97, 2.42], [0, 6.03, -10.17, 1.26, 2.71],
        [0, 6.02, -8.84, 1.33, 2.81], [0, 6.25, -6.83, 1.12, 2.32]
    ], 14);
    sweep('head', 'mouth_fluid', 7, [
        [0, 5.56, -10.76, .3, 1.62], [0, 5.56, -10.34, .45, 1.97], [0, 6.19, -9.42, .61, 1.7]
    ], 12);
    sweep('head', 'bifid_tongue', 5, [
        [0, 5.73, -10.96, .15, .61], [0, 5.70, -10.19, .19, .90], [0, 5.94, -9.39, .16, .57]
    ], 10);
    sweep('head', 'lance_brow', 3, [
        [0, 8.49, -10.83, .12, .39], [0, 9.39, -9.95, .63, 1.06], [0, 10.64, -8.33, .85, 1.82],
        [0, 11.57, -6, .63, 1.65], [0, 11.4, -4.74, .24, .71]
    ], 11);
    sweep('tail', 'counterweight', 2, [
        [0, 6.9, 8.6, 2, 2.29], [0, 7.41, 10.95, 1.8, 1.75], [0, 7.87, 13, 1.23, 1.17],
        [0, 8.96, 14.37, .82, .84], [0, 10.11, 15.26, .12, .13]
    ], 12);
    sweep('tail', 'dorsal_tail_fin', 3, [
        [0, 8.84, 9.36, .57, .81], [0, 9.1, 11.24, .93, .95], [0, 9.68, 13.41, .73, .79],
        [0, 10.94, 15.73, .10, .13]
    ], 10);

    for (const sign of [-1, 1]) {
        const side = appendageSide(bone, sweep, sign);
        groundLeg(side, 'front', [3.75, 6.35, -2.55], [7.6, 7.9, -4.2], [9.18, 0, -6.7], 1.09, false);
        groundLeg(side, 'rear', [3.92, 6.5, 5.14], [7.8, 8.3, 6.49], [9.64, 0, 8.65], 1.23, true);
        side.shape('carapace', 'flank_plates', 1, [
            [3.41, 7.87, -4.6, .68, .97], [4.57, 8.84, -2.7, 1.2, 1.54],
            [5.26, 8.85, .5, 1.54, 1.61], [5.48, 8.62, 3.45, 1.38, 1.49],
            [4.84, 8.03, 6.14, 1.1, 1.12], [3.56, 7.88, 8.4, .84, .92]
        ], 12);
        side.shape('carapace', 'gland_cradle', 2, [
            [2.72, 9.65, -.21, 1.2, 1.28], [3.66, 10.45, 1.86, 2.10, 2.51],
            [3.89, 11.13, 4.89, 2.27, 2.42], [3.55, 10.52, 7.73, 1.52, 1.65],
            [2.99, 9.08, 9.31, .52, .66]
        ], 14);
        side.shape('carapace', 'inflate_spore_sac', 4, [
            [3.71, 10.68, .77, .91, .94], [3.8, 12, 2.7, 2.26, 2.28],
            [4.29, 12.86, 4.5, 2.58, 2.64], [4.26, 12.84, 6.51, 2.44, 2.25],
            [3.65, 12.27, 8.33, 1.43, 1.35], [3.21, 11.22, 9.05, .41, .53]
        ], 16);
        side.shape('carapace', 'sac_surface_band', 7, [
            [4.26, 13.12, 2.2, .65, .56], [5.15, 14.19, 3.47, .77, .81],
            [5.38, 15.18, 4.98, .31, .55], [5.03, 14.72, 6.58, .38, .51],
            [4.71, 13.53, 8.26, .14, .26]
        ], 9);
        side.shape('carapace', 'vent_socket', 2, [
            [4.02, 12.06, 3.82, 1.04], [3.8, 14.38, 4.16, 1.40], [3.78, 15.57, 4.38, 1.42],
            [3.78, 16.03, 4.48, 1.1]
        ], 12, true, right);
        side.shape('carapace', 'vent_rim', 5, [
            [3.78, 15.77, 4.43, 1.09], [3.78, 16.11, 4.50, 1.22], [3.79, 16.34, 4.55, 1.05]
        ], 12, true, right);
        side.shape('carapace', 'vent_aperture', 2, [
            [3.79, 16.21, 4.52, .66], [3.8, 16.40, 4.56, .675]
        ], 12, true, right);
        side.shape('head', 'wide_orbital_crest', 2, [
            [1.91, 8.73, -10.04, .48, .77], [3.11, 9.56, -8.75, .96, 1.15],
            [3.91, 9.63, -7.14, .87, .93], [4.31, 8.96, -5.54, .38, .48]
        ], 11);
        side.shape('head', 'eye_patch', 5, [
            [2.04, 9.31, -10.00, .26, .3], [3.02, 10.25, -9.06, .55, .67],
            [3.71, 10.29, -7.88, .37, .49], [3.99, 9.87, -7.13, .08, .08]
        ], 10);
        side.shape('head', 'folded_face_fin', 3, [
            [3.42, 7.49, -9.37, .62, .66], [4.52, 8.41, -7.63, .91, .74],
            [5.24, 9.23, -5.78, .69, .58], [5.66, 10.45, -4.83, .075, .082]
        ], 11);
        side.shape('head', 'upper_fang', 6, [
            [2.5, 6.72, -10.21, .29], [2.33, 6.46, -10.81, .46], [1.86, 5.52, -10.88, .26],
            [1.62, 4.98, -10.76, .045]
        ], 8);
        const jaw = 'limb_' + side.side;
        side.group('limb', [3.1, 5.8, -8.4]);
        side.shape(jaw, 'lower_jaw', 3, [
            [3.32, 5.97, -8.01, .73, .65], [3.05, 5.01, -9.4, .81, .82],
            [2.25, 4.71, -10.41, .51, .66], [1.05, 4.76, -10.67, .39, .54]
        ], 10);
        side.shape(jaw, 'jaw_barb', 6, [
            [2.48, 4.92, -10.28, .25], [2.13, 5.04, -10.95, .35], [1.77, 5.43, -11.12, .21],
            [1.57, 5.75, -11.06, .045]
        ], 8);
        attachmentPoints(side, [4.45, 8.96, -1.9], [3.81, 16.43, 4.58]);
    }
    bone('mount_carapace_top', [0, 14.82, 1.4], 'carapace');
    bone('fx_mouth', [0, 5.95, -10.88], 'head');
    bone('fx_attack_primary', [0, 6.15, -11.37], 'head');
    bone('mount_tail_tip', [0, 10.94, 15.73], 'tail');
    bone('hit_center', [0, 8.64, 1.0], 'carapace');
}

