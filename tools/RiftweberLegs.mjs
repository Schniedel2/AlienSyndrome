// Four individually hinged pairs radiate from the lower thorax in the bind pose.
const legPairs = [
    { row: 'front', hip: [4.75, 7.3, -6.4], knee: [11.3, 10.2, -11.2], toe: [13.7, 0, -17.3], strength: 1.04 },
    { row: 'outer_front', hip: [6.05, 6.8, -3.4], knee: [14.2, 9.7, -5.9], toe: [18.1, 0, -8.7], strength: .93 },
    { row: 'outer_rear', hip: [6.1, 6.45, -.25], knee: [14.4, 10.4, 2.85], toe: [17.6, 0, 5.85], strength: 1 },
    { row: 'rear', hip: [4.8, 6.2, 2.9], knee: [10.2, 12.6, 8.55], toe: [13.2, 0, 16.65], strength: 1.34 }
];

export function buildLegs({ bone, sweep }) {
    for (const sign of [-1, 1]) {
        const side = sign < 0 ? 'left' : 'right';
        for (const { row, hip, knee, toe, strength } of legPairs) {
            const upper = `leg_${row}_${side}`;
            const lower = `${upper}_knee`;
            const reflect = ([x, y, z]) => [sign * x, y, z];
            bone(upper, reflect(hip));
            bone(lower, reflect(knee), upper);
            bone(`fx_foot_${row}_${side}`, reflect(toe), lower);

            function part(group, name, color, from, to, profile, sides = 8, smooth = true) {
                const dx = to[0] - from[0], dz = to[2] - from[2];
                const span = Math.hypot(dx, dz);
                const lateral = [-dz / span, 0, dx / span];
                const path = profile.map(([reach, height, edge, wide, deep]) => [
                    ...reflect([
                        from[0] + dx * reach + edge * lateral[0],
                        from[1] + (to[1] - from[1]) * reach + height,
                        from[2] + dz * reach + edge * lateral[2]
                    ]),
                    wide * strength, deep * strength
                ]);
                sweep(group, `${upper}_${name}`, color, path, sides, smooth, reflect(lateral));
            }

            part(upper, 'femur', 2, hip, knee, [
                [-.06, 0, 0, .9, .85], [.16, -.18, 0, 1.19, 1.08],
                [.41, -.1, .2, 1.19, 1.03], [.78, .16, .13, .82, .74], [1.01, -.08, 0, .68, .69]
            ]);
            part(upper, 'crest', 1, hip, knee, [
                [.05, .72, 0, .63, .49], [.29, 1.0, .1, 1.66, .97],
                [.53, 1.13, .05, 1.47, 1.02], [.76, .95, .15, .95, .73], [.99, .62, .11, .13, .11]
            ]);
            part(upper, 'edge', 3, hip, knee, [
                [.23, 1.25, .65, .21, .19], [.43, 1.84, .63, .36, .29],
                [.65, 1.63, .49, .27, .23], [.91, 1.06, .25, .045, .04]
            ], 6, false);

            // The soft joint crosses both rigid shells and pivots with the tibia.
            part(lower, 'hinge', 0, knee, toe, [
                [-.1, 0, 0, .58, .54], [-.024, -.03, 0, 1.01, .94],
                [.049, -.05, 0, 1.03, .86], [.13, 0, 0, .49, .45]
            ], 6);
            part(lower, 'tibia', 2, knee, toe, [
                [.07, 0, 0, .69, .58], [.24, -.12, -.12, .87, .83],
                [.48, -.2, -.34, .68, .61], [.67, -.24, -.29, .45, .44],
                [.83, -.09, -.12, .3, .32]
            ], 6);
            part(lower, 'blade_shin', 1, knee, toe, [
                [-.02, .15, -.57, .41, .32], [.10, .03, -.81, .94, .72],
                [.32, -.05, -.74, .83, .67], [.53, -.16, -.59, .54, .37],
                [.73, -.25, -.36, .045, .04]
            ], 7);
            part(lower, 'hook', 6, knee, toe, [
                [.74, -.12, -.17, .35, .39], [.84, -.14, -.11, .47, .45],
                [.91, -.06, -.06, .42, .38], [1, .43, 0, .23, .23],
                [1, 0, 0, .08, .08]
            ], 6);
            if (row === 'front' || row === 'rear') {
                part(lower, 'signal', 4, knee, toe, [
                    [.087, .13, .46, .22, .17], [.152, .09, .63, .39, .24],
                    [.21, -.19, .62, .19, .18], [.244, -.23, .45, .045, .045]
                ], 6);
            }
        }
    }
}
