using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace VoidRelay;

internal sealed class WorldArt(Canvas g, BlockbenchRenderer models)
{
    public static readonly Color Ink = new(5, 9, 18);
    public static readonly Color Neon = new(84, 239, 238);
    public static readonly Color Alert = new(255, 86, 137);
    public static readonly Color Paper = new(228, 241, 247);
    public static readonly Color Muted = new(142, 171, 191);
    private static readonly Color Steel = new(24, 40, 55);

    public void Draw(Session run)
    {
        var camera = run.Camera;
        var origin = camera.ToWorld(Vector2.Zero);
        var end = camera.ToWorld(new Vector2(Camera.Width, Camera.Height));
        var view = new Rectangle((int)origin.X - 115, (int)origin.Y - 115,
            (int)(end.X - origin.X) + 230, (int)(end.Y - origin.Y) + 230);
        var mode = run.Level.Mode;

        g.Batch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: camera.Transform);
        Station(run.Level, view, run.Time);
        foreach (var arrival in run.Arrivals)
            if (view.Contains(arrival.Position.ToPoint())) DrawArrival(arrival, run.Time);
        g.Batch.End();

        models.DrawGroundShadows(run.Players, run.Aliens, run.Level, camera, run.Time, g.Batch);
        models.DrawLevel(run.Level, camera);
        models.Draw(run.Players, run.Aliens, camera, run.Time, mode == Mode.Arena);

        g.Batch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: camera.Transform);
        foreach (var pickup in run.Pickups)
            if (view.Contains(pickup.Position.ToPoint())) DrawPickup(pickup, run.Time);
        foreach (var shot in run.Shots)
            if (view.Contains(shot.Position.ToPoint())) DrawShot(shot, run.Time);
        DrawEffects(run.Fx);
        DrawAlienVents(run, view);
        foreach (var boss in run.Aliens)
            if (boss.IsBoss && boss.Telegraph > 0 && view.Contains(boss.Position.ToPoint()))
                DrawTelegraph(boss);
        g.Batch.End();

        g.Batch.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp,
            transformMatrix: camera.Transform);
        foreach (var player in run.Players)
        {
            if (!player.Alive || player.Weapon == WeaponKind.Flame || player.Cooldown <= 0 ||
                player.Cooldown < Weapons.Get(player.Weapon).Cadence - .08f)
                continue;
            Vector2 muzzle = models.LocateWeaponMuzzle(player, run.Time);
            var tint = Weapons.Get(player.Weapon).Color;
            g.SpriteFromLeft("Muzzle", MuzzleVariant(player.Weapon, player.Slot), muzzle,
                new Vector2(player.Weapon == WeaponKind.Flame ? 62 : 48, 38),
                Geometry.Angle(player.Aim), tint * .92f);
            g.Halo(muzzle, player.Weapon == WeaponKind.Flame ? 43 : 30, tint, .9f);
            g.Disc(muzzle, player.Weapon == WeaponKind.Flame ? 9 : 6, tint);
        }
        DrawLighting(run, view);
        g.Batch.End();

        g.Batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: camera.Transform);
        foreach (var player in run.Players)
        {
            DrawMarker(player, mode);
            DrawAimCross(player);
        }
        g.Batch.End();
    }

    private void Station(Level level, Rectangle view, float time)
    {
        Rectangle floor = level.Floor;
        g.Box(new Rectangle(floor.X - 12, floor.Y - 12, floor.Width + 24, floor.Height + 24), new Color(15, 27, 43));
        g.Box(floor, new Color(48, 61, 74));
        var visible = Rectangle.Intersect(view, floor);
        g.TiledFloor(visible, 128, Color.White);

        const int tile = 64;
        for (int y = floor.Top + (visible.Top - floor.Top) / tile * tile; y < visible.Bottom; y += tile)
        for (int x = floor.Left + (visible.Left - floor.Left) / tile * tile; x < visible.Right; x += tile)
        {
            int pattern = Math.Abs((x * 31 ^ y * 113) >> 4) % 9;

            g.Box(new Rectangle(x, y, Math.Min(tile, floor.Right - x), 1), new Color(74, 88, 101));
            g.Box(new Rectangle(x, y, 1, Math.Min(tile, floor.Bottom - y)), new Color(74, 88, 101));
            if (pattern == 4)
                g.Box(new Rectangle(x + 10, y + 8, 6, 2), new Color(44, 66, 76));
        }

        if (level.Mode == Mode.Coop)
        {
            for (int i = 0; i < Level.Zones.Length; i++)
            {
                var zone = Level.Zones[i];
                if (view.Right >= zone.Start && view.Left <= zone.End)
                    SectorArt(zone, floor, i, visible);
            }
        }
        else
        {
            var middle = floor.Center.ToVector2();
            g.Polygon(middle, 214, 8, MathHelper.Pi / 8, 2, Neon * .25f);
            g.Polygon(middle, 228, 8, MathHelper.Pi / 8, 1, Neon * .12f);
            foreach (var at in level.Spawns)
            {
                g.Polygon(at, 37, 8, MathHelper.Pi / 8, 2, Neon * .35f);
                g.Polygon(at, 29, 8, MathHelper.Pi / 8, 1, Neon * .22f);
            }
            g.CenterText("ARENA / 01", Camera.Width / 2, 166, 2, Neon * .65f);
        }

        g.Frame(floor, new Color(45, 69, 86), 3);
        foreach (var cube in level.Obstacles)
            if (view.Intersects(cube.Bounds)) DrawCubeFootprint(cube);

        for (int i = 0; i < level.Gates.Length; i++)
        {
            var gate = level.Gates[i];
            if (!view.Intersects(gate))
                continue;
            bool open = i < level.OpenGates;
            Color light = open ? Neon : Alert;
            g.Box(gate, open ? new Color(20, 34, 45) : new Color(30, 22, 39));
            g.Frame(gate, Steel * 1.5f, 3);
            g.Box(new Rectangle(gate.X + 7, gate.Y, 2, gate.Height), light * .42f);
            g.Box(new Rectangle(gate.Right - 9, gate.Y, 2, gate.Height), light * .42f);
            for (int y = gate.Top + 36; y < gate.Bottom - 14; y += 42)
            {
                if (y < view.Top || y > view.Bottom)
                    continue;
                var at = new Vector2(gate.Center.X, y);
                if (open)
                    g.Line(at + new Vector2(-5, -5), at + new Vector2(4, 0), 2, light * .57f);
                else
                    g.Diamond(at, 5, light * (.55f + MathF.Sin(time * 3 + y * .025f) * .25f));
            }
        }
    }

    private void SectorArt(Zone zone, Rectangle floor, int index, Rectangle view)
    {
        var color = zone.Accent;
        int from = Math.Max(zone.Start + 22, view.Left);
        int to = Math.Min(zone.End - 22, view.Right);
        if (to > from)
        {
            g.Box(new Rectangle(from, floor.Top + 18, to - from, 2), color * .3f);
            g.Box(new Rectangle(from, floor.Bottom - 20, to - from, 2), color * .3f);
            int y = (int)zone.Rally.Y;
            g.Box(new Rectangle(from, y - 62, to - from, 2), color * .16f);
            g.Box(new Rectangle(from, y + 63, to - from, 2), color * .16f);
            for (int x = zone.Start + 77; x < zone.End - 31; x += 113)
            {
                if (x < view.Left || x > view.Right)
                    continue;
                var top = new Vector2(x, floor.Top + 15);
                var bottom = new Vector2(x, floor.Bottom - 16);
                g.Line(top - new Vector2(12, 0), top + new Vector2(12, 0), 4, color * .77f);
                g.Line(bottom - new Vector2(12, 0), bottom + new Vector2(12, 0), 4, color * .77f);
                var arrow = new Vector2(x, y);
                g.Line(arrow + new Vector2(-7, -8), arrow + new Vector2(6, 0), 2, color * .24f);
                g.Line(arrow + new Vector2(6, 0), arrow + new Vector2(-7, 8), 2, color * .24f);
            }
        }

        if (index < Level.Zones.Length - 1 && zone.End >= view.Left && zone.End <= view.Right)
        {
            int markerTop = floor.Top + 116;
            int markerHeight = floor.Height - 232;
            g.Box(new Rectangle(zone.End - 3, markerTop, 6, markerHeight), color * .48f);
            g.Box(new Rectangle(zone.End - 10, markerTop, 2, markerHeight), color * .2f);
            for (int y = markerTop + 12; y < markerTop + markerHeight; y += 40)
                g.Box(new Rectangle(zone.End - 12, y, 24, 3), color * .72f);
            g.Text("NEXT SECTOR", zone.End - 102, markerTop - 23, 2, color * .8f);
        }

        if (view.Contains(zone.Rally.ToPoint()))
        {
            g.Polygon(zone.Rally, index == 3 ? 230 : 101, 8, MathHelper.Pi / 8, 2, color * .2f);
            g.Polygon(zone.Rally, index == 3 ? 210 : 82, 8, MathHelper.Pi / 8, 1, color * .14f);
        }
        g.Text($"0{index + 1} / {zone.Name}", zone.Start + 74, floor.Top + 76, 3, color * .54f);
        g.Text($"0{index + 1}", zone.End - 133, floor.Bottom - 151, 9, color * .2f);
    }

    private void DrawCubeFootprint(SolidCube cube)
    {
        Rectangle bounds = cube.Bounds;
        Color body = cube.BlocksProjectiles ? new Color(24, 37, 52) : new Color(24, 49, 57);
        Color rim = cube.BlocksProjectiles ? new Color(64, 88, 108) : new Color(67, 149, 157);
        int detail = Math.Clamp(Math.Min(bounds.Width, bounds.Height) / 24, 2, 5);
        g.Box(bounds, body);
        g.Frame(bounds, rim, detail);
        g.Box(new Rectangle(bounds.X + detail + 4, bounds.Y + detail + 4,
            Math.Max(1, bounds.Width - (detail + 4) * 2), detail), rim * .82f);
        g.Box(new Rectangle(bounds.X + detail + 4, bounds.Bottom - detail - 5,
            Math.Max(1, bounds.Width - (detail + 4) * 2), detail), new Color(11, 20, 31));
        if (bounds.Width > 96)
        {
            int mid = bounds.Center.X;
            g.Line(new Vector2(mid, bounds.Top + detail + 5), new Vector2(mid, bounds.Bottom - detail - 5),
                2, cube.BlocksProjectiles ? Steel : new Color(40, 94, 100));
        }
        g.Box(new Rectangle(bounds.Center.X - 8, bounds.Top + detail + 5, 16, detail),
            cube.BlocksProjectiles ? Neon * .56f : new Color(104, 243, 222) * .72f);
    }

    private void DrawPickup(Pickup pickup, float time)
    {
        if (pickup.Wait > 0)
        {
            g.Polygon(pickup.Position, 19, 4, 0, 1, Muted * .33f);
            return;
        }
        Vector2 at = pickup.Position + new Vector2(0, MathF.Sin(time * 4 + pickup.Position.X) * 3);
        if (pickup.UpgradeOnly)
        {
            var upgradeColor = new Color(255, 198, 93);
            g.Halo(at, 42, upgradeColor, .32f);
            g.Polygon(at, 19, 6, time * .35f, 2, upgradeColor * .8f);
            g.Sprite("Glitter", 4, at, new Vector2(24), -time * .24f, upgradeColor);
            g.CenterText("+", (int)at.X, (int)at.Y - 4, 2, Paper);
            return;
        }
        Color color = pickup.Weapon is WeaponKind kind ? Weapons.Get(kind).Color : new Color(112, 255, 146);
        g.Halo(at, 46, color, .5f);
        g.Polygon(at, 28, 4, time * .6f, 1.5f, color * .43f);
        string sprite = pickup.Weapon is WeaponKind weapon ? WeaponSprite(weapon) : "Marine/MarineTorso.png";
        g.SpriteFile(sprite, at, pickup.Weapon.HasValue ? new Vector2(46, 38) : new Vector2(29),
            pickup.Weapon.HasValue ? MathHelper.PiOver2 + time * .12f : 0, Color.White);
    }

    private static string WeaponSprite(WeaponKind kind) => kind switch
    {
        WeaponKind.Pulse => "Marine/PulsePistol.png",
        WeaponKind.Burst => "Marine/BurstSMG.png",
        WeaponKind.Scatter => "Marine/Scattergun.png",
        WeaponKind.Rail => "Marine/RailLance.png",
        WeaponKind.Flame => "Marine/FlameProjector.png",
        WeaponKind.Arc => "Marine/ArcCoil.png",
        WeaponKind.Rocket => "Marine/Starbreaker.png",
        _ => "Marine/SporeLauncher.png"
    };

    private static int MuzzleVariant(WeaponKind weapon, int playerSlot)
    {
        var pair = weapon switch
        {
            WeaponKind.Pulse => (0, 5),
            WeaponKind.Burst or WeaponKind.Scatter or WeaponKind.Rocket => (1, 6),
            WeaponKind.Rail or WeaponKind.Arc => (2, 7),
            WeaponKind.Flame => (3, 6),
            _ => (7, 2)
        };
        return playerSlot % 2 == 0 ? pair.Item1 : pair.Item2;
    }
    private void DrawArrival(Arrival arrival, float time)
    {
        Color tint = arrival.Kind switch
        {
            AlienKind.Warden => Alert,
            AlienKind.Sentinel => new Color(255, 180, 76),
            _ => new Color(130, 246, 145)
        };
        g.Polygon(arrival.Position, 24 + MathF.Sin(time * 13) * 6, 8, time * 3, 2, tint * .72f);
        g.Polygon(arrival.Position, 43, 4, -time, 1, tint * .5f);
        g.CenterText("!", (int)arrival.Position.X, (int)arrival.Position.Y - 6, 2, tint);
    }

    private void DrawFighter(Fighter fighter, float time, Mode mode)
    {
        Vector2 at = fighter.Position;
        Color ink = Ink;
        Color body = fighter.HitFlash > 0 ? Color.White : fighter.Color;
        g.Oval(at + new Vector2(4, 8), new Vector2(56, 32), Color.Black * .54f);
        if (!fighter.Alive)
        {
            g.Polygon(at, 25, 4, 0, 2, fighter.Color * .63f);
            g.Line(at - new Vector2(9, 0), at + new Vector2(9, 0), 3, fighter.Color);
            g.Line(at - new Vector2(0, 9), at + new Vector2(0, 9), 3, fighter.Color);
            if (mode == Mode.Coop && fighter.Revive > 0)
                g.Box(new Rectangle((int)at.X - 23, (int)at.Y + 29, (int)(46 * fighter.Revive / Session.ReviveTime), 3), fighter.Color);
            return;
        }
        var face = fighter.Aim;
        var side = new Vector2(-face.Y, face.X);
        float angle = Geometry.Angle(face);
        for (int i = -1; i <= 1; i += 2)
        {
            float stride = MathF.Sin(fighter.Walk) * 5 * i;
            var foot = at - face * (11 + stride) + side * (i * 9);
            g.Rect(foot, new Vector2(14, 8), angle, ink);
            g.Rect(foot, new Vector2(9, 4), angle, body * .64f);
            var shoulder = at + face * 1 + side * (i * 13);
            g.Rect(shoulder, new Vector2(18, 12), angle, ink);
            g.Rect(shoulder, new Vector2(13, 8), angle, body * .82f);
        }
        g.Disc(at, 32, ink);
        g.Disc(at, 25, new Color(49, 68, 83));
        g.Disc(at + face * 2, 19, body * .73f);
        g.Line(at + face * 8 - side * 7, at + face * 8 + side * 7, 4, Paper);
        var weapon = Weapons.Get(fighter.Weapon).Color;
        g.Line(at + face * 9 + side * 8, at + face * 27 + side * 8, 8, ink);
        g.Line(at + face * 17 + side * 8, at + face * 27 + side * 8, 3, weapon);
        if (fighter.Invulnerable > .18f)
            g.Polygon(at, 29 + MathF.Sin(time * 14) * 3, 8, time, 1.5f, fighter.Color * .62f);
    }

    private void DrawMarker(Fighter fighter, Mode mode)
    {
        if (fighter.PingTime <= 0 || (!fighter.Alive && mode == Mode.Arena)) return;
        float pulse = 1 - fighter.PingTime / 1.15f;
        var at = fighter.Position;
        float radius = 29 + pulse * 30;
        g.Ring(at, radius, fighter.Color * (1 - pulse * .55f));
        g.Ring(at, radius * .72f, fighter.Color * .5f);
        g.Sprite("Glitter", fighter.Slot + (int)(pulse * 7), at, new Vector2(27), pulse * 4, fighter.Color);
        g.Line(at - new Vector2(0, 39), at - new Vector2(0, 26), 2, fighter.Color * .8f);
    }

    private void DrawAimCross(Fighter fighter)
    {
        if (!fighter.Alive || fighter.Device is not int device || device < 0)
            return;

        Vector2 direction = Geometry.Unit(fighter.Aim);
        if (direction == Vector2.Zero)
            return;

        Vector2 at = fighter.Position + direction * 112;
        Vector2 side = new(-direction.Y, direction.X);
        const float inner = 4.5f;
        const float outer = 11f;

        // Dark underlay keeps the tiny controller reticle legible over bright floors and FX.
        foreach (Vector2 axis in new[] { direction, side })
        {
            g.Line(at + axis * inner, at + axis * outer, 4, Ink * .82f);
            g.Line(at - axis * inner, at - axis * outer, 4, Ink * .82f);
        }
        Color tint = Weapons.Get(fighter.Weapon).Color;
        foreach (Vector2 axis in new[] { direction, side })
        {
            g.Line(at + axis * inner, at + axis * outer, 1.8f, tint * .94f);
            g.Line(at - axis * inner, at - axis * outer, 1.8f, tint * .94f);
        }
        g.Disc(at, 3.5f, Paper * .92f);
    }
    private void DrawAlien(Alien alien)
    {
        var at = alien.Position;
        var facing = alien.Aim == Vector2.Zero ? Vector2.UnitX : alien.Aim;
        var side = new Vector2(-facing.Y, facing.X);
        float angle = Geometry.Angle(facing);
        float radius = alien.Radius;
        Color tint = alien.HitFlash > 0 ? Color.White : alien.Color;
        g.Oval(at + new Vector2(5, 9), new Vector2(radius * 3.2f, radius * 2.05f), Color.Black * .55f);
        int pairs = alien.IsBoss ? 4 : 3;
        for (int i = 0; i < pairs; i++)
        for (int hand = -1; hand <= 1; hand += 2)
        {
            float gait = MathF.Sin(alien.Animation * 13 + i * 2 + hand) * radius * .22f;
            var root = at + facing * ((i - 1.3f) * radius * .47f);
            var elbow = root + side * (hand * radius * (1.05f + i * .06f));
            var claw = elbow + facing * (gait + radius * .55f) + side * (hand * radius * .28f);
            g.Line(root, elbow, radius * .32f, Ink);
            g.Line(elbow, claw, radius * .24f, tint * .68f);
            g.Disc(elbow, radius * .27f, tint * .48f);
        }

        g.Disc(at, radius * 2.13f, Ink);
        g.Rect(at, new Vector2(radius * 1.68f, radius * 1.29f), angle, tint * .26f);
        g.Disc(at - facing * radius * .26f, radius * 1.12f, tint * .58f);
        g.Disc(at + facing * (radius * .42f), radius * .93f, new Color(18, 27, 38));
        g.Line(at + facing * (.59f * radius) - side * (.24f * radius),
            at + facing * (.59f * radius) + side * (.24f * radius), radius * .22f, tint);
        if (alien.IsBoss)
        {
            g.Polygon(at, radius * .81f, 6, angle, 3, tint * .74f);
            g.Diamond(at - facing * radius * .23f, radius * .29f, tint);
            if (alien.Telegraph > 0)
                DrawTelegraph(alien);
        }
    }

    private void DrawTelegraph(Alien boss)
    {
        float duration = boss.Kind == AlienKind.Sentinel ? .69f : .78f;
        float windup = 1 - Math.Clamp(boss.Telegraph / duration, 0, 1);
        float pulse = .65f + MathF.Sin(boss.Animation * 23) * .15f + windup * .2f;
        Color color = boss.Color * pulse;
        g.Ring(boss.Position, boss.Radius + 14 + MathF.Sin(boss.Animation * 15) * 3, color * .9f);
        if (boss.Kind == AlienKind.Warden && boss.Pattern % 2 == 0)
        {
            float warningRadius = MathHelper.Lerp(168, 214, windup);
            g.Polygon(boss.Position, warningRadius, 24, boss.Animation * .22f, 4, color);
            g.Polygon(boss.Position, warningRadius - 18, 24, -boss.Animation * .18f, 2, color * .55f);
            for (int i = 0; i < 24; i++)
            {
                float tickAngle = i * MathHelper.TwoPi / 24;
                float inner = i % 3 == 0 ? warningRadius - 30 : warningRadius - 16;
                g.Line(boss.Position + Geometry.Direction(tickAngle) * inner,
                    boss.Position + Geometry.Direction(tickAngle) * (warningRadius + 3),
                    i % 3 == 0 ? 3 : 1.5f, color * (i % 3 == 0 ? .85f : .42f));
            }
            return;
        }
        float angle = Geometry.Angle(boss.AttackDirection);
        int pellets = boss.Kind == AlienKind.Sentinel ? 5 : 7;
        float spread = boss.Kind == AlienKind.Sentinel ? .1f : .14f;
        for (int i = -(pellets / 2); i <= pellets / 2; i++)
        {
            var direction = Geometry.Direction(angle + i * spread);
            for (int segment = 0; segment < 9; segment++)
            {
                float start = boss.Radius + 9 + segment * 42;
                var from = boss.Position + direction * start;
                var to = boss.Position + direction * (start + (segment % 3 == 2 ? 33 : 25));
                g.Line(from, to, segment == 0 ? 4 : 2.5f,
                    color * (segment == 0 ? .95f : .6f - segment * .025f));
            }
        }
    }

    private void DrawShot(Shot shot, float time)
    {
        var tint = Weapons.Get(shot.Kind).Color;
        Vector2 direction = Geometry.Unit(shot.Velocity);
        string sprite = shot.Kind switch
        {
            WeaponKind.Pulse => "Projectiles/Pulse-01.png",
            WeaponKind.Burst => "Projectiles/Burst-01.png",
            WeaponKind.Scatter => "Projectiles/Scatter-01.png",
            WeaponKind.Rail => "Projectiles/Rail-01.png",
            WeaponKind.Flame => "Projectiles/Flame-01.png",
            WeaponKind.Arc => "Projectiles/Arc-01.png",
            WeaponKind.Rocket => "Projectiles/Rocket-01.png",
            _ => "Projectiles/Spore-01.png"
        };
        Vector2 size = shot.Kind switch
        {
            WeaponKind.Rail => new Vector2(66, 15),
            WeaponKind.Rocket => new Vector2(31, 21),
            WeaponKind.Flame => new Vector2(41, 28),
            WeaponKind.Spore => new Vector2(23),
            WeaponKind.Arc => new Vector2(21),
            WeaponKind.Scatter => new Vector2(18),
            _ => new Vector2(19, 13)
        };
        if (shot.Kind == WeaponKind.Flame)
        {
            // Plasma globs have a round silhouette; motion direction belongs to the trail, not the sprite.
            float spin = (shot.Variant % 2 == 0 ? 1 : -1) * .38f;
            g.Sprite("SoftPuffs", shot.Variant, shot.Position,
                new Vector2(14 + shot.Radius * 1.1f, 12 + shot.Radius * .86f), time * spin,
                PremultipliedTint(new Color(255, 139, 76), 116));
            g.Halo(shot.Position, 17, tint, .2f);
        }
        else
            g.SpriteFile(sprite, shot.Position, size, Geometry.Angle(direction), tint * .95f);
        if (shot.Kind is WeaponKind.Rocket or WeaponKind.Arc or WeaponKind.Rail)
            g.Halo(shot.Position, shot.Kind == WeaponKind.Rail ? 38 : 28, tint, .72f);
    }
    private void DrawEffects(Effects fx)
    {
        foreach (var p in fx.Particles)
        {
            float age = p.Life / p.Duration;
            switch (p.Kind)
            {
            case ParticleKind.Spark:
                g.Sprite("Sparks", p.Variant, p.Position, new Vector2(p.Size * 4.2f),
                    p.Rotation, p.Color * (age * .72f));
                g.Line(p.Position, p.Position - p.Velocity * .037f, p.Size * age, p.Color * age);
                break;
            case ParticleKind.Ember:
                g.Sprite("SoftPuffs", p.Variant, p.Position, new Vector2(p.Size * 2.7f),
                    p.Rotation, PremultipliedTint(new Color(255, 145, 83), (int)(age * 82)));
                break;
            case ParticleKind.Flame:
                float growth = .35f + (1 - age) * 1.65f;
                float flameSize = Math.Clamp(p.Size * 2.25f * growth, 5, 27);
                // Build the plume from low-opacity, round sprite layers. The sprites
                // drift and grow independently, so the fire feels turbulent without
                // reading as a string of hard-edged pellets.
                g.Sprite("SoftPuffs", p.Variant, p.Position, new Vector2(flameSize * 1.8f),
                    p.Rotation * .55f, PremultipliedTint(new Color(255, 105, 39), (int)(age * p.Opacity * 40)));
                g.Sprite("FlamePuffs", p.Variant, p.Position, new Vector2(flameSize),
                    p.Rotation, PremultipliedTint(p.Color, (int)(age * p.Opacity * 156)));
                break;
            case ParticleKind.Smoke:
                float smokeSize = p.Size * (.9f + (1 - age) * .35f);
                g.Sprite("SoftPuffs", p.Variant, p.Position, new Vector2(smokeSize),
                    p.Rotation, PremultipliedTint(new Color(220, 231, 239), (int)(age * 66)));
                break;
            case ParticleKind.Glitter:
                g.Sprite("Glitter", p.Variant, p.Position, new Vector2(p.Size * 4.5f),
                    p.Rotation, p.Color * (age * .68f));
                break;
            }
        }
        foreach (var flash in fx.Flashes)
        {
            float age = flash.Life / flash.Duration;
            if (flash.Size >= 120)
            {
                float pulse = .92f + MathF.Sin((1 - age) * 15) * .08f;
                g.Sprite("SoftPuffs", flash.Variant, flash.Position,
                    new Vector2(flash.Size * 2.05f * pulse), (1 - age) * .3f,
                    PremultipliedTint(new Color(255, 154, 76), (int)(age * 155)));
                g.Sprite("SoftPuffs", (flash.Variant + 3) & 7, flash.Position,
                    new Vector2(flash.Size * 1.05f * pulse), -(1 - age) * .42f,
                    PremultipliedTint(new Color(255, 218, 143), (int)(age * 138)));
            }
            else
                g.Sprite("Sparks", flash.Variant, flash.Position,
                    new Vector2(Math.Clamp(flash.Size * .48f, 24, 58)),
                    flash.Variant * MathHelper.PiOver4, flash.Color * (age * .88f));
            if (flash.Ring)
            {
                g.Ring(flash.Position, flash.Size * (1 - age * .72f), flash.Color * (age * .74f));
                g.Ring(flash.Position, flash.Size * .66f * (1 - age * .48f), flash.Color * (age * .36f));
            }
        }
        foreach (var arc in fx.Arcs)
        {
            Vector2 side = Geometry.Unit(arc.To - arc.From) * new Vector2(1, -1);
            side = new Vector2(side.Y, side.X);
            var prior = arc.From;
            for (int i = 1; i <= 7; i++)
            {
                var next = Vector2.Lerp(arc.From, arc.To, i / 7f);
                if (i < 7) next += side * MathF.Sin(i * 3.4f + arc.Life * 52) * 12;
                g.Line(prior, next, 7, arc.Color * (arc.Life * 4.8f));
                g.Line(prior, next, 2, Paper);
                prior = next;
            }
        }
    }

    private void DrawAlienVents(Session run, Rectangle view)
    {
        foreach (var alien in run.Aliens)
        {
            if (!view.Contains(alien.Position.ToPoint()))
                continue;

            string model = BlockbenchRenderer.AlienModel(alien.Kind);
            float scale = BlockbenchRenderer.AlienScale(alien.Kind);
            for (int vent = 0; vent < 2; vent++)
            for (int puff = 0; puff < 2; puff++)
            {
                float phase = (run.Time * 1.15f + alien.Animation * .21f + vent * .47f + puff * .5f) % 1f;
                var anchor = models.ProjectLocator(model,
                    vent == 0 ? "fx_vent_dorsal_left" : "fx_vent_dorsal_right",
                    alien.Position, alien.Aim, scale, BlockbenchRenderer.AlienAnimationPhase(alien),
                    alien.MoveBlend, alien.AttackMotion, alien.Telegraph);
                var position = anchor + new Vector2((vent == 0 ? -1 : 1) * puff * 3, -phase * 20);
                float size = (14 + phase * 19) * scale / WeaponRig.ModelScale;
                int variant = (int)(alien.Animation * 3 + vent * 3 + puff) & 7;
                var tint = alien.Color * ((1 - phase) * .66f);
                g.Sprite("SoftPuffs", variant, position, new Vector2(size), run.Time * (vent == 0 ? .24f : -.24f) + puff,
                    PremultipliedTint(tint, (int)(80 * (1 - phase))));
            }
        }
    }

    private void DrawLighting(Session run, Rectangle view)
    {
        foreach (var player in run.Players)
            if (player.Alive) g.Halo(player.Position, 180, player.Color, .18f);
        foreach (var alien in run.Aliens)
            if (view.Contains(alien.Position.ToPoint()))
            {
                g.Halo(alien.Position, alien.Radius * 5, alien.Color, alien.Telegraph > 0 ? .63f : .25f);
                string model = BlockbenchRenderer.AlienModel(alien.Kind);
                float scale = BlockbenchRenderer.AlienScale(alien.Kind);
                for (int vent = 0; vent < 2; vent++)
                {
                    var anchor = models.ProjectLocator(model,
                        vent == 0 ? "fx_vent_dorsal_left" : "fx_vent_dorsal_right",
                        alien.Position, alien.Aim, scale, BlockbenchRenderer.AlienAnimationPhase(alien),
                        alien.MoveBlend, alien.AttackMotion, alien.Telegraph);
                    float pulse = .35f + (MathF.Sin(alien.Animation * 8 + vent * MathF.PI) + 1) * .16f;
                    g.Halo(anchor, 24 * scale / WeaponRig.ModelScale, alien.Color, pulse);
                }
            }
        foreach (var pickup in run.Pickups)
            if (pickup.Wait <= 0 && view.Contains(pickup.Position.ToPoint()))
                g.Halo(pickup.Position, 115, pickup.Weapon is WeaponKind kind ? Weapons.Get(kind).Color : Neon, .37f);
        foreach (var flash in run.Fx.Flashes)
            if (view.Contains(flash.Position.ToPoint()))
                g.Halo(flash.Position, flash.Size, flash.Color, flash.Life / flash.Duration * .79f);
        foreach (var shot in run.Shots)
            if (view.Contains(shot.Position.ToPoint()))
                g.Halo(shot.Position, shot.Kind == WeaponKind.Flame ? 72 : shot.Radius * 9 + 23,
                    Weapons.Get(shot.Kind).Color, .49f);
        foreach (var p in run.Fx.Particles)
            if ((p.Kind is ParticleKind.Ember or ParticleKind.Flame) && view.Contains(p.Position.ToPoint()))
            {
                float age = p.Life / p.Duration;
                float growth = p.Kind == ParticleKind.Flame ? .35f + (1 - age) * 1.65f : 1;
                float strength = p.Kind == ParticleKind.Flame ? p.Opacity * age * .18f : age * .26f;
                g.Halo(p.Position, p.Size * 3.3f * growth, p.Color, strength);
            }
    }

    private static Color PremultipliedTint(Color color, int alpha)
    {
        int a = Math.Clamp(alpha, 0, 255);
        return new Color(color.R * a / 255, color.G * a / 255, color.B * a / 255, a);
    }
}
