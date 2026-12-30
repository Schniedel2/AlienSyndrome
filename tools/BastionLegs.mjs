// Bastion's six load-bearing legs. The front sickles are a separate pair of limbs.
export function buildLegs({ bone, sweep }) {
    for (const sign of [-1, 1]) {
        leg('front', sign, -3, 17.1, -6.1, -.65, 0);
        leg('middle', sign, 2, 18.4, 3.6, -.35, 1.15);
        leg('rear', sign, 6.5, 12.1, 15.4, -1.05, .45);
    }

    function leg(row, sign, hipZ, footX, footZ, bow, rise) {
        const group = 'leg_' + row + (sign < 0 ? '_left' : '_right');
        bone(group, [sign * 6.5, 6, hipZ]);
        const dx = footX - 6.5, dz = footZ - hipZ;
        const length = Math.hypot(dx, dz);
        const lateral = [-sign * dz / length, 0, dx / length];

        // Local profile: reach (0 at hip to 10 at foot), height, sideways offset,
        // width and depth radii. Keep the ring axis transverse even on vertical claws.
        function part(name, slot, rings, sides = 8, smooth = true) {
            const path = rings.map(([reach, y, offset, width, depth]) => [
                sign * (6.5 + dx * reach / 10) + lateral[0] * offset, y,
                hipZ + dz * reach / 10 + lateral[2] * offset, width, depth
            ]);
            sweep(group, group + '_' + name, slot, path, sides, smooth, lateral);
        }

        const h = 9 + rise;
        part('femur', 2, [
            [0, 6, 0, 1.45, 1.25], [2, 6.2, bow * .4, 1.78, 1.55],
            [4, h - 1.3, bow, 1.33, 1.16], [6.3, h, bow, .88, .85]
        ]);
        part('mantle', 1, [
            [1.5, 6.85, bow * .4, 1.12, .62], [2.7, h - 1.45, bow * .7, 1.98, 1.36],
            [4.1, h - .45, bow, 1.84, 1.28], [5.4, h + .14, bow, 1.43, 1.15],
            [6.2, h + .64, bow, .75, .58]
        ]);
        part('hinge', 0, [
            [5.2, h - .23, bow, .76, .64], [5.95, h - .19, bow, 1.43, 1.45],
            [6.8, h - .42, bow, 1.39, 1.36], [7.6, h - .85, bow, .64, .62]
        ]);
        // A narrow seam of molten tissue peeks between the two shields.
        part('heat_seam', 4, [
            [5.55, h + .77, bow, .88, .34], [5.94, h + .86, bow, 1.24, .65],
            [6.35, h + .92, bow, 1.05, .48]
        ], 6);
        part('knee_spur', 1, [
            [6.05, h + .49, bow, 1.29, .98], [6.95, h + .69, bow, 1.71, 1.4],
            [8.12, h + 1.15, bow + .42, 1.06, .83], [9.4, h + 2.2, bow + 1.09, .07, .06]
        ]);
        part('spur_inlay', 3, [
            [6.4, h + 1.63, bow, .62, .2], [7.06, h + 1.91, bow + .08, .74, .36],
            [8.69, h + 2.03, bow + .75, .06, .04]
        ], 6, false);
        part('tibia', 2, [
            [6.4, h, bow, 1.14, 1.06], [7.6, h - 1.13, bow, 1.41, 1.25],
            [8.42, 5.86, bow * .72, 1.16, 1], [8.76, 3.85, bow * .28, .71, .66],
            [8.6, 2.4, 0, .54, .52]
        ]);
        part('shin_plate', 1, [
            [7.47, h - .24, bow, .94, .64], [8.45, h - 1.63, bow, 1.56, 1.14],
            [9.1, 5.3, bow * .48, .98, .73], [9.42, 3.61, 0, .12, .09]
        ]);
        part('dewclaw', 2, [
            [8.83, 3.58, 0, .52, .48], [8.1, 2.52, .2, .62, .55],
            [7.54, 1.35, .59, .08, .06]
        ], 6);
        part('talon', 6, [
            [8.63, 3.29, 0, .72, .64], [9.24, 2.18, 0, .84, .71],
            [10, .82, 0, .47, .39], [10, 0, 0, .14, .12]
        ], 6);
    }
}
