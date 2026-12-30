// Sculpted replacements for the two original Void Relay boss rigs.
// Coordinates are in the shared Blockbench bind pose: X right, Y up, -Z forward.
const up = [0, 1, 0];
const right = [1, 0, 0];

function mirroredSide({bone, sweep}, sign) {
    const suffix = sign < 0 ? '_left' : '_right';
    const mirror = ([x, ...rest]) => [sign * x, ...rest];
    return {
        joint: (name, at, parent = 'root') => bone(name + suffix, mirror(at), parent),
        part: (parent, name, material, profile, sides = 10, smooth = true, hint = up) =>
            sweep(parent, name + suffix, material, profile.map(mirror), sides, smooth, hint),
        suffix
    };
}

function addWalkers(rig, sign, legs) {
    const { joint, part, suffix } = mirroredSide(rig, sign);
    for (const { row, hip, knee, toe, bulk } of legs) {
        const name = 'leg_' + row;
        const parent = name + suffix;
        joint(name, hip);

        // These soft and hard volumes overlap at the joints. The endpoint at Y=0
        // is the center of the distal cap, so the model has a reliable floor datum.
        const between = (start, end, t, lift, ry, rw) => [
            start[0] + (end[0] - start[0]) * t,
            start[1] + (end[1] - start[1]) * t + lift,
            start[2] + (end[2] - start[2]) * t,
            ry * bulk, rw * bulk
        ];
        part(parent, name + '_femur', 0, [
            between(hip, knee, -.12, -.3, 1.15, 1.4),
            between(hip, knee, .2, 0, 1.65, 1.75),
            between(hip, knee, .51, .1, 1.48, 1.65),
            between(hip, knee, .84, -.08, 1.1, 1.18),
            between(hip, knee, 1.04, -.12, .68, .69)
        ], 8);
        part(parent, name + '_mantle', 1, [
            between(hip, knee, .04, .8, .74, 1.11),
            between(hip, knee, .30, 1.08, 1.10, 1.98),
            between(hip, knee, .57, 1.25, 1.14, 1.73),
            between(hip, knee, .83, 1.23, .95, 1.4),
            between(hip, knee, 1.13, 1.04, .17, .36)
        ], 10);
        part(parent, name + '_mantle_crest', 3, [
            between(hip, knee, .25, 1.94, .16, .60),
            between(hip, knee, .55, 2.26, .29, .75),
            between(hip, knee, .82, 2.04, .22, .45),
            between(hip, knee, 1.13, 1.18, .07, .13)
        ], 6);
        part(parent, name + '_hinge', 7, [
            between(knee, toe, -.075, 0, .56, .64),
            between(knee, toe, .03, -.06, 1.26, 1.32),
            between(knee, toe, .15, -.1, 1.21, 1.2),
            between(knee, toe, .25, -.07, .54, .58)
        ], 8, true, right);
        part(parent, name + '_tibia', 2, [
            between(knee, toe, .1, 0, .75, .81),
            between(knee, toe, .26, -.05, 1.05, 1.16),
            between(knee, toe, .45, -.21, 1.0, .91),
            between(knee, toe, .66, -.36, .76, .68),
            between(knee, toe, .86, -.1, .34, .29)
        ], 8, true, right);
        part(parent, name + '_greave', 1, [
            between(knee, toe, .15, .55, .50, .79),
            between(knee, toe, .31, .46, .95, 1.05),
            between(knee, toe, .52, .31, .77, .77),
            between(knee, toe, .71, .14, .57, .54),
            between(knee, toe, .92, .17, .06, .12)
        ], 8, true, right);
        part(parent, name + '_tarsal_claw', 6, [
            between(knee, toe, .76, .29, .35, .39),
            between(knee, toe, .87, .28, .54, .52),
            between(knee, toe, .96, .18, .35, .44),
            [toe[0], toe[1] + .36, toe[2], .16, .19],
            [toe[0], toe[1], toe[2], .055, .074]
        ], 7, true, right);
        joint('fx_foot_' + row, toe, parent);
    }
}

export function buildSentinel(rig) {
    const { bone, sweep } = rig;
    bone('root', [0, 0, 0]);
    bone('carapace', [0, 8.0, 1.1]);
    bone('head', [0, 10.6, -4.1]);
    bone('fx_mouth', [0, 7.7, -9.05], 'head');
    bone('fx_attack_primary', [0, 12.62, -10.55], 'head');
    bone('hit_center', [0, 10.2, -.8], 'carapace');
    bone('mount_carapace_top', [0, 14.45, 2.2], 'carapace');

    // Raised crossbar behind the cyclopean lens, with a visibly recessed waist.
    sweep('carapace', 'sentinel_underbody', 0, [
        [0, 7.15, -5.3, 2.35, 3.35], [0, 7.15, -2.05, 3.10, 5.85],
        [0, 7.25, 1.9, 3.35, 6.75], [0, 7.15, 5.8, 2.6, 4.7],
        [0, 7.55, 8.6, 1.00, 2.05], [0, 8.0, 9.9, .40, .78]
    ], 16);
    sweep('carapace', 'sentinel_lower_shield', 2, [
        [0, 8.9, -5.0, 1.16, 3.45], [0, 9.3, -1.6, 2.1, 6.3],
        [0, 9.6, 2.0, 2.3, 7.5], [0, 9.8, 5.65, 1.98, 5.7],
        [0, 9.95, 8.15, .9, 2.56]
    ], 16);
    sweep('carapace', 'sentinel_transverse_crown', 1, [
        [0, 11.6, -2.55, .78, 4.2], [0, 12.04, -.78, 1.69, 7.3],
        [0, 12.27, 1.34, 2.1, 8.65], [0, 12.12, 3.82, 1.76, 8.1],
        [0, 11.7, 5.96, 1.24, 5.95], [0, 11.0, 7.65, .56, 3.0]
    ], 18);
    sweep('carapace', 'sentinel_abdominal_spine', 3, [
        [0, 13.1, 1.2, .28, 1.1], [0, 14.35, 3.0, .77, 2.0],
        [0, 13.8, 4.9, 1.03, 1.6], [0, 12.77, 6.5, .76, 1.1],
        [0, 11.26, 9.39, .13, .32]
    ], 10);
    sweep('head', 'sentinel_cranial_housing', 2, [
        [0, 10.15, -9.3, 1.48, 2.45], [0, 10.9, -7.53, 3.36, 4.70],
        [0, 11.06, -4.75, 4.45, 5.05], [0, 10.62, -1.54, 2.6, 3.6]
    ], 18);
    sweep('head', 'sentinel_brow_shield', 1, [
        [0, 13.26, -8.67, .42, 2.93], [0, 14.45, -6.75, 1.62, 4.88],
        [0, 14.8, -4.45, 2.02, 4.94], [0, 13.75, -2.5, 1.28, 3.45]
    ], 16);
    sweep('head', 'sentinel_eye_mount', 6, [
        [0, 11.83, -6.3, 2.95, 3.3], [0, 12.34, -7.46, 3.37, 3.85],
        [0, 13.02, -8.47, 3.02, 3.55], [0, 13.23, -8.82, 2.28, 2.71]
    ], 20, true, right);
    sweep('head', 'sentinel_eye', 4, [
        [0, 13.15, -8.54, 2.66, 2.27], [0, 13.54, -9.16, 2.48, 2.03],
        [0, 13.82, -9.6, 1.87, 1.46], [0, 14.03, -9.98, 1.23, 1.03],
        [0, 14.13, -10.16, .48, .43]
    ], 22, true, right);
    sweep('head', 'sentinel_eye_pupil', 2, [
        [0, 13.61, -9.81, .53, 1.04], [0, 13.89, -10.15, .52, 1.04],
        [0, 14.11, -10.27, .33, .54], [0, 14.18, -10.32, .11, .26]
    ], 12, true, right);
    sweep('head', 'sentinel_eye_glint', 5, [
        [-1.23, 14.57, -9.78, .32, .42], [-1.39, 14.79, -9.98, .36, .47],
        [-1.51, 14.96, -10.05, .18, .2]
    ], 12, true, right);
    sweep('head', 'sentinel_mouth', 7, [
        [0, 7.3, -9.32, .66, 2.3], [0, 7.61, -8.12, 1.35, 3.15],
        [0, 7.94, -6.20, .79, 3.05]
    ], 12);

    const legs = [
        { row:'front', hip:[5.6, 7.4, -2.65], knee:[10.4, 8.15, -3.25], toe:[14.0, 0, -3.0], bulk:.81 },
        { row:'rear', hip:[5.2, 7.5, 3.9], knee:[9.55, 8.45, 6.25], toe:[12.3, 0, 10.75], bulk:.90 }
    ];
    for (const sign of [-1, 1]) {
        const { joint, part, suffix } = mirroredSide(rig, sign);
        addWalkers(rig, sign, legs);
        joint('limb', [5.50, 8.38, -3.78]);
        const limb = 'limb' + suffix;
        joint('fx_vent_dorsal', [4.71, 15.03, 3.02], 'carapace');
        joint('mount_carapace', [7.28, 12.71, 1.13], 'carapace');
        joint('fx_pincer', [6.9, 8.3, -13.1], limb);
        part('carapace', 'sentinel_shoulder_rim', 1, [
            [4.18, 12.24, -.25, .48, .98], [6.25, 12.69, .86, 1.00, 1.56],
            [7.77, 12.55, 2.37, 1.34, 1.66], [9.18, 11.67, 4.21, .87, 1.25],
            [9.75, 10.87, 5.97, .26, .55], [9.86, 10.7, 6.75, .08, .11]
        ], 12);
        part('carapace', 'sentinel_shoulder_light', 4, [
            [5.36, 13.45, .55, .11, .18], [6.36, 13.8, 1.09, .27, .39],
            [7.32, 13.95, 2.1, .25, .49], [8.52, 13.15, 3.79, .29, .51],
            [9.05, 12.6, 4.7, .07, .13]
        ]);
        part('carapace', 'sentinel_vent_flange', 2, [
            [4.71, 12.12, 3.04, .9], [4.71, 13.10, 3.02, 1.64],
            [4.71, 14.38, 3.02, 1.37], [4.71, 14.68, 3.02, 1.18]
        ], 14, true, right);
        part('carapace', 'sentinel_vent_rim', 3, [
            [4.71, 14.44, 3.02, 1.18], [4.71, 14.74, 3.02, 1.12], [4.71, 14.92, 3.02, .87]
        ], 14, true, right);
        part('carapace', 'sentinel_vent_throat', 2, [
            [4.71, 14.64, 3.02, .76], [4.71, 14.86, 3.02, .72], [4.71, 14.98, 3.02, .54]
        ], 12, true, right);
        part('head', 'sentinel_jowl_razor', 6, [
            [2.4, 8.01, -8.14, .66, .72], [3.05, 7.69, -8.82, .67, .84],
            [3.12, 7.55, -10.02, .48, .66], [2.33, 7.47, -10.99, .27, .39],
            [1.71, 7.41, -11.23, .06, .13]
        ], 10);

        // Scythe arms surround a hooked inner thumb. Their own pivot carries all of each claw.
        part(limb, 'sentinel_pincer_tendon', 7, [
            [5.14, 7.83, -3.43, 1.21, 1.37], [7.6, 7.82, -4.72, 1.42, 1.76],
            [9.92, 7.71, -5.55, 1.71, 1.74], [11.4, 7.43, -6.53, 1.49, 1.98],
            [12.4, 7.47, -8.07, .72, 1.13]
        ], 12);
        part(limb, 'sentinel_pincer_shell', 1, [
            [6.33, 8.09, -4.31, .77, 1.04], [8.32, 8.35, -4.70, 1.77, 1.84],
            [10.65, 8.6, -5.72, 2.08, 2.52], [12.51, 8.55, -7.08, 1.78, 2.23],
            [13.32, 8.47, -8.87, 1.23, 1.41], [13.03, 8.42, -10.02, .72, .79]
        ], 14);
        part(limb, 'sentinel_pincer_groove', 4, [
            [8.10, 9.53, -4.70, .2, .36], [9.53, 10.15, -5.28, .38, .52],
            [11.19, 10.48, -5.90, .35, .6], [12.57, 10.08, -7.07, .29, .49],
            [13.18, 9.60, -8.24, .10, .17]
        ], 10);
        part(limb, 'sentinel_outer_scythe', 6, [
            [12.90, 8.28, -7.75, 1.00, 1.28], [13.75, 8.68, -9.05, 1.34, 1.31],
            [13.80, 8.76, -10.69, 1.08, 1.15], [12.74, 8.93, -12.02, .88, 1.01],
            [11.18, 9.24, -12.99, .61, .76], [9.87, 9.42, -13.12, .36, .46],
            [8.35, 9.17, -12.83, .079, .13]
        ], 14);
        part(limb, 'sentinel_inner_scythe', 6, [
            [11.63, 7.51, -7.68, .76, 1.03], [10.14, 7.24, -8.86, .73, .85],
            [9.09, 7.38, -10.31, .63, .66], [8.77, 7.62, -11.56, .48, .47],
            [8.07, 8.04, -12.09, .06, .13]
        ], 12);
        part(limb, 'sentinel_scythe_edge', 3, [
            [13.41, 9.48, -9.27, .23, .47], [13.65, 9.77, -10.79, .27, .59],
            [12.09, 9.98, -12.42, .25, .43], [11.07, 9.93, -13.06, .11, .22],
            [9.57, 9.67, -13.10, .05, .09]
        ], 10);
    }
}



export function buildWarden(rig) {
    const { bone, sweep } = rig;
    bone('root', [0, 0, 0]);
    bone('carapace', [0, 9.1, 0]);
    bone('head', [0, 10.1, -6.9]);
    bone('tail', [0, 8.0, 5.57]);
    bone('fx_mouth', [0, 8.1, -12.98], 'head');
    bone('fx_attack_primary', [0, 10.4, -15.1], 'head');
    bone('hit_center', [0, 10.1, -.15], 'carapace');
    bone('mount_carapace_top', [0, 17.45, -.85], 'carapace');
    bone('mount_tail_tip', [-1.03, 10.44, 20.29], 'tail');

    sweep('carapace', 'warden_soft_underside', 0, [
        [0, 7.92, -7.52, 2.71, 4.12], [0, 7.81, -4.4, 3.47, 6.7],
        [0, 7.8, -.54, 4.0, 7.3], [0, 7.84, 3.13, 3.63, 6.81],
        [0, 8.17, 7.12, 2.81, 5.25], [0, 8.32, 9.61, 1.65, 3.72]
    ], 16);
    sweep('carapace', 'warden_dorsal_keel', 2, [
        [0, 11.46, -7.63, 1.67, 2.44], [0, 12.35, -4.54, 3.33, 5.68],
        [0, 12.52, -.53, 4.43, 6.30], [0, 12.9, 3.24, 3.82, 5.35],
        [0, 11.65, 6.7, 2.9, 4.55], [0, 9.38, 9.57, 1.71, 2.38]
    ], 16);
    sweep('carapace', 'warden_keel_ridge', 3, [
        [0, 14.37, -5.69, .16, .6], [0, 16.65, -2.91, .78, 1.9],
        [0, 17.17, .14, 1.00, 2.06], [0, 17.04, 2.98, .86, 1.8],
        [0, 16.72, 5.75, .69, 1.2], [0, 16.26, 7.57, .1, .3]
    ], 12, false);
    sweep('head', 'warden_cranial_mass', 2, [
        [0, 8.98, -14.65, 1.82, 2.14], [0, 9.15, -12.45, 3.24, 4.35],
        [0, 10.08, -9.93, 4.02, 5.67], [0, 10.9, -6.35, 3.8, 5.48],
        [0, 10.55, -4.33, 2.15, 3.63]
    ], 18);
    sweep('head', 'warden_jaw_housing', 0, [
        [0, 6.83, -14.25, 1.14, 2.22], [0, 7.12, -12.91, 1.53, 3.64],
        [0, 7.24, -10.75, 1.77, 4.64], [0, 7.35, -8.93, 1.75, 4.42]
    ], 14);
    sweep('head', 'warden_wedge_face_plate', 1, [
        [0, 9.85, -15.93, .38, 1.43], [0, 10.12, -14.35, 1.29, 2.82],
        [0, 11.34, -12.32, 2.49, 3.76], [0, 12.77, -9.88, 2.73, 4.67],
        [0, 13.42, -7.20, 2.3, 5.15], [0, 12.48, -5.12, 1.62, 3.86]
    ], 16);
    sweep('head', 'warden_snout_crest', 3, [
        [0, 9.98, -16.06, .12, .17], [0, 12.65, -12.86, .65, .71],
        [0, 14.96, -10.26, .95, .98], [0, 15.58, -8.24, .69, 1.07],
        [0, 16.37, -6.23, .089, .23]
    ], 12, false);

    sweep('tail', 'warden_tail_muscle', 0, [
        [0, 8.60, 5.0, 1.91, 3.07], [0, 8.33, 8.3, 2.06, 3.43],
        [-.18, 8.02, 10.6, 1.68, 2.9], [-.35, 8.31, 13.1, 1.31, 2.32],
        [-.60, 8.80, 15.89, 1.05, 1.63], [-.85, 9.14, 18.17, .61, .93],
        [-1.03, 9.44, 19.8, .26, .56]
    ], 14);
    for (let i=0; i<5; i++) {
        const z=8.6+2.03*i;
        const x=-.16*i;
        const y=8.8+.15*i;
        const width=3.78-.57*i;
        const height=2.15-.31*i;
        sweep('tail', 'warden_tail_scute_' + i, 1, [
            [x, y-.2, z-1.49, height*.66, width*.76],
            [x, y+.39, z-.61, height, width],
            [x, y+.40, z+.30, height*.88, width*.92],
            [x-.11, y+.74, z+1.12, height*.59, width*.64],
            [x-.12, y+1.08, z+1.48, height*.12, width*.28]
        ], 10);
        sweep('tail', 'warden_tail_scute_keel_' + i, i%2===0 ? 3 : 7, [
            [x, y+height*.72+.29, z-1.01, .09, width*.14],
            [x, y+height+.38, z-.45, .29, width*.25],
            [x-.03, y+height*.87+.49, z+.28, .34, width*.26],
            [x-.10, y+height*.62+.52, z+1.16, .075, width*.16]
        ], 6);
    }
    sweep('tail', 'warden_tail_spur', 6, [
        [-.77, 9.23, 17.84, .55, .91], [-.89, 9.38, 19.34, .57, .85],
        [-1.04, 9.86, 20.36, .34, .67], [-1.07, 10.46, 20.87, .062, .28]
    ], 12, true, right);

    const legs = [
        { row:'front', hip:[5.31, 7.83, -3.49], knee:[10.0, 8.87, -4.69], toe:[12.29, 0, -6.25], bulk:1.04 },
        { row:'rear', hip:[5.01, 7.88, 3.67], knee:[9.36, 9.02, 6.31], toe:[12.90, 0, 9.27], bulk:1.16 }
    ];
    for (const sign of [-1, 1]) {
        const { joint, part } = mirroredSide(rig, sign);
        addWalkers(rig, sign, legs);
        joint('mount_carapace', [7.03, 13.00, .86], 'carapace');
        joint('fx_vent_dorsal', [4.27, 16.99, 2.51], 'carapace');

        // Each tier ends in an independent backwards barb, leaving dark overlap channels.
        for (let i=0; i<3; i++) {
            const z=-3.90+3.32*i;
            const y=13.1-.33*i;
            const reach=7.65-.36*i;
            part('carapace', 'warden_back_shingle_' + i, 1, [
                [1.71, y+.78, z-.91, 1.04, 1.24],
                [3.88, y+.90, z-.30, 2.56, 1.95],
                [6.11, y+.23, z+.34, 2.64, 2.42],
                [reach, y-.90, z+1.19, 1.95, 1.72],
                [reach+.92, y-1.45, z+2.33, 1.02, 1.29],
                [reach+1.44, y-1.53, z+3.04, .094, .17]
            ], 10);
            part('carapace', 'warden_shingle_spur_' + i, 6, [
                [reach-.92, y+.70, z+.74, .48, .63],
                [reach+.12, y+.01, z+1.54, .71, .90],
                [reach+.87, y-.71, z+2.44, .54, .69],
                [reach+1.23, y-.59, z+3.16, .27, .33],
                [reach+1.73, y-.37, z+3.79, .068, .14]
            ], 8);
            part('carapace', 'warden_pressure_fissure_' + i, 4, [
                [3.03, y+2.82, z-.36, .10, .25],
                [4.09, y+3.23, z-.23, .36, .65],
                [5.43, y+2.88, z+.18, .35, .58],
                [6.67, y+1.93, z+.78, .29, .56],
                [reach-.11, y+1.25, z+1.25, .079, .16]
            ], 8);
        }

        part('carapace', 'warden_vent_neck', 2, [
            [4.53, 13.91, 2.40, 1.05, 1.28], [4.41, 15.1, 2.45, 1.83, 1.70],
            [4.29, 16.17, 2.5, 1.42, 1.3], [4.27, 16.61, 2.51, 1.17, 1.06]
        ], 12, true, right);
        part('carapace', 'warden_vent_lip', 5, [
            [4.28, 16.47, 2.51, 1.18, 1.07], [4.27, 16.70, 2.51, 1.17, 1.05],
            [4.27, 16.91, 2.51, .93, .83]
        ], 12, true, right);
        part('carapace', 'warden_vent_throat', 2, [
            [4.275, 16.73, 2.51, .79, .71], [4.27, 16.87, 2.51, .73, .67],
            [4.27, 16.96, 2.51, .58, .54]
        ], 10, true, right);

        part('head', 'warden_horn_base', 2, [
            [3.1, 12.14, -10.53, .93, .97], [4.16, 13.07, -9.41, 1.44, 1.65],
            [5.35, 13.76, -8.36, 1.54, 1.64], [6.69, 14.8, -8.01, .87, 1.07]
        ], 12);
        part('head', 'warden_crown_horn', 6, [
            [4.91, 13.41, -9.35, 1.28, 1.34], [6.05, 14.03, -9.65, 1.33, 1.47],
            [7.11, 15.23, -10.45, 1.19, 1.25], [7.62, 16.66, -11.33, .85, .92],
            [7.79, 18.04, -12.06, .62, .7], [7.46, 19.13, -12.92, .32, .36],
            [7.02, 20.00, -13.49, .063, .095]
        ], 10, true, [0, 0, 1]);
        part('head', 'warden_mask_edge', 3, [
            [1.43, 10.22, -15.03, .17, .38], [2.83, 11.81, -13.47, .56, .71],
            [3.82, 12.92, -11.49, .60, .77], [4.42, 13.53, -9.56, .57, .65],
            [5.10, 13.88, -7.92, .27, .38], [5.68, 13.68, -7.19, .066, .098]
        ], 10, false);
        part('head', 'warden_eye_slit', 4, [
            [2.05, 11.15, -14.33, .076, .14], [2.90, 11.87, -13.54, .35, .61],
            [3.74, 12.51, -12.48, .32, .54], [4.48, 12.88, -11.45, .26, .57],
            [5.13, 13.12, -10.82, .074, .19]
        ], 12);
        part('head', 'warden_pupil_sliver', 5, [
            [2.72, 12.08, -13.72, .092, .29], [3.02, 12.2, -13.46, .14, .29],
            [3.3, 12.29, -13.16, .082, .19]
        ], 8, true, right);
        part('head', 'warden_cheek_spur', 1, [
            [2.92, 8.41, -13.04, .77, 1.01], [4.43, 8.73, -12.11, 1.22, 1.37],
            [5.96, 9.30, -10.84, 1.6, 1.22], [7.43, 9.89, -9.03, 1.46, .92],
            [8.52, 10.22, -7.79, .183, .29]
        ], 12);
        part('head', 'warden_lower_tusk', 6, [
            [3.15, 7.22, -12.14, .78, .82], [3.12, 6.46, -13.52, .87, .85],
            [2.78, 6.64, -14.77, .70, .62], [2.23, 7.14, -15.53, .56, .53],
            [1.54, 7.65, -16.04, .33, .36], [1.07, 8.01, -15.87, .079, .101]
        ], 12);
    }
}

