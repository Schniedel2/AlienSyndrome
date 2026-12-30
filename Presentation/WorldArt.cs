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
    public bool ShowBossShotGuides { get; set; }

    public void Draw(Session run, IReadOnlyList<int> devices)
    {
        var camera = run.Camera;
        var view = camera.WorldBounds(115);
        var mode = run.Level.Mode;

        g.Batch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: camera.Transform);
        Station(run, view);
        DrawHazardFields(run, view);
        foreach (var alien in run.Aliens)
            if (alien.Kind is AlienKind.Bastion or AlienKind.Colossus && alien.Telegraph > 0)
            {
                g.Ring(alien.Position, 2 * (alien.Radius + 14 + MathF.Sin(alien.Animation * 15) * 3),
                    alien.Color * .72f);
                if (ShowBossShotGuides && alien.Kind == AlienKind.Colossus)
                    DrawColossusTelegraph(alien, run.Level);
            }
        foreach (var arrival in run.Arrivals)
            if (view.Contains(arrival.Position.ToPoint())) DrawArrival(arrival, run.Time);
        g.Batch.End();

        models.DrawGroundShadows(run.Players, run.Aliens, run.Level, camera, run.Time, g.Batch);
        models.DrawLevel(run.Level, camera, run.Time);
        if (mode == Mode.Arena)
        {
            g.Batch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: camera.Transform);
            foreach (var player in run.Players.Where(player => player.Alive))
            {
                float pulse = player.SpawnSafeTime > 0 ? 2 + MathF.Sin(run.Time * 18) * 3 : 0;
                float opacity = player.SpawnSafeTime > 0 ? .9f : .68f;
                if (DeathmatchRules.IsTeamMode(run.ArenaMode))
                {
                    g.Ring(player.Position, 43 + pulse, player.TeamColor * opacity);
                    g.Ring(player.Position, 34 + pulse * .55f, player.Color * .82f);
                }
                else
                    g.Ring(player.Position, 38 + pulse, player.Color * opacity);
                if (player.Juggernaut)
                {
                    float juggPulse = MathF.Sin(run.Time * 5) * 5;
                    g.Ring(player.Position, 54 + juggPulse, new Color(255, 190, 74) * .9f);
                    g.Polygon(player.Position, 48 + juggPulse, 8, run.Time * .28f, 1.5f,
                        new Color(255, 190, 74) * .65f);
                }
            }
            DrawArenaObjective(run, devices);
            g.Batch.End();
        }
        models.Draw(run.Players, run.Aliens, camera, run.Time, mode == Mode.Arena,
            mode == Mode.Arena && DeathmatchRules.IsTeamMode(run.ArenaMode));

        // Translucent 3D shield shells render after the characters so the models remain visible inside them.
        models.DrawShields(run.Players, camera, run.Time);

        g.Batch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: camera.Transform);
        foreach (var player in run.Players.Where(player => player.Alive && player.ShieldTime > 0))
            DrawActiveShield(player, run.Time, Geometry.Unit(player.Aim));
        g.Batch.End();

        g.Batch.Begin(samplerState: SamplerState.LinearClamp, transformMatrix: camera.Transform);
        foreach (var pickup in run.Pickups)
            if (view.Contains(pickup.Position.ToPoint())) DrawPickup(pickup, run.Time);
        foreach (var shot in run.Shots)
            if (view.Contains(shot.Position.ToPoint())) DrawShot(shot, run.Time, camera);
        foreach (var splash in run.AcidSplashes)
            DrawAcidSplash(splash, camera);
        DrawEffects(run.Fx, camera, run.Time);
        DrawAlienVents(run, view, camera);
        DrawEnvironmentEffects(run, view, camera);
        foreach (CoreStrike strike in run.CoreStrikes)
            DrawCoreStrike(strike);
        foreach (var boss in run.Aliens)
            if (boss.IsBoss && boss.Kind is not (AlienKind.Prism or AlienKind.Colossus) && boss.Telegraph > 0 &&
                (view.Contains(boss.Position.ToPoint()) || boss.Kind == AlienKind.Bastion))
                DrawTelegraph(boss, run.IsDunkelzone);
        g.Batch.End();

        g.Batch.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp,
            transformMatrix: camera.Transform);
        foreach (var juggernaut in run.Players.Where(player => player.Alive && player.Juggernaut))
            g.Halo(juggernaut.Position, 105, new Color(255, 172, 49), .46f);
        foreach (var player in run.Players)
        {
            if (!player.Alive || player.Weapon == WeaponKind.Flame || player.Cooldown <= 0 ||
                player.Cooldown < Weapons.Get(player.Weapon).Cadence - .08f)
                continue;
            Vector2 muzzle = models.LocateWeaponMuzzle(player, run.Time, camera);
            var tint = Weapons.Get(player.Weapon).Color;
            g.SpriteFromLeft("Muzzle", MuzzleVariant(player.Weapon, player.Slot), muzzle,
                new Vector2(player.Weapon == WeaponKind.Flame ? 62 : 48, 38),
                Geometry.Angle(player.Aim), tint * .92f);
            g.Halo(muzzle, player.Weapon == WeaponKind.Flame ? 43 : 30, tint, .9f);
            g.Disc(muzzle, player.Weapon == WeaponKind.Flame ? 9 : 6, tint);
        }
        DrawLighting(run, view, camera);
        g.Batch.End();

        TeslaLightning.DrawStrikes(g, run.Fx.Arcs, camera);

        g.Batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: camera.Transform);
        foreach (var player in run.Players)
        {
            DrawMarker(player, mode);
            if (!player.Bot && devices[player.Slot] >= 0)
                DrawAimCross(player);
        }
        g.Batch.End();
    }

    private void DrawArenaObjective(Session run, IReadOnlyList<int> devices)
    {
        if (run.ArenaMode == DeathmatchMode.SwitchRaid)
        {
            Vector2 at = run.RaidSwitchPosition;
            bool ready = run.RaidSwitchCooldown <= 0;
            Color signal = ready ? Fighter.TeamColorFor(DeathmatchRules.Raiders) : Muted;
            g.Oval(at, new Vector2(Session.RaidSwitchRadius * 2), signal * .11f);
            g.Ring(at, Session.RaidSwitchRadius * 2, signal * .7f);
            g.Box(new Rectangle((int)at.X - 15, (int)at.Y - 15, 30, 30), Ink);
            g.Polygon(at, 21, 4, MathHelper.PiOver4, 3, signal);
            g.Oval(at, new Vector2(15), signal);
            if (!ready)
                DrawProgressRing(at, 30, 1 - run.RaidSwitchCooldown / Session.RaidSwitchReset, signal);

            string label = "SCHALTER";
            if (!ready)
                label = $"{MathF.Ceiling(run.RaidSwitchCooldown):0}s";
            else
            {
                bool keyboard = run.Players.Any(player => !player.Bot && devices[player.Slot] == Input.KeyboardDevice && run.AtRaidSwitch(player));
                bool gamepad = run.Players.Any(player => !player.Bot && devices[player.Slot] >= 0 && run.AtRaidSwitch(player));
                if (keyboard || gamepad)
                    label = keyboard ? (gamepad ? "E / A" : "E") : "A";
            }
            g.CenterText(label, (int)at.X, (int)at.Y - 38, 1, Paper);
            return;
        }
        if (run.ArenaMode == DeathmatchMode.KingOfHill)
        {
            Color color = run.HillContested ? Alert : run.HillOwner >= 0
                ? Fighter.TeamColorFor(run.HillOwner) : new Color(87, 118, 137);
            Color captureColor = run.HillCapturingTeam >= 0
                ? Fighter.TeamColorFor(run.HillCapturingTeam) : color;
            float pulse = MathF.Sin(run.Time * 4) * 4;
            g.Oval(run.HillPosition, new Vector2(106 + pulse, 82 + pulse * .55f), color * .12f);
            g.Ring(run.HillPosition, Session.HillControlRadius, color * .38f);
            g.Ring(run.HillPosition, 96 + pulse,
                run.HillOwner >= 0 && !run.HillContested ? color * (run.HillHeld ? .72f : .32f) : color * .34f);
            if (run.HillCapturingTeam >= 0 && run.HillCaptureProgress > 0)
                DrawProgressRing(run.HillPosition, 78 + pulse, run.HillCaptureProgress, captureColor);
            else if (run.HillOwner >= 0 && run.HillHeld && !run.HillContested)
                g.Ring(run.HillPosition, 78 + pulse, color * .95f);
            g.Polygon(run.HillPosition, 39, 6, run.Time * .36f, 2, color * .65f);
            string status = run.HillContested ? "UMKAEMPFT" : run.HillCapturingTeam >= 0
                ? $"TEAM {run.HillCapturingTeam + 1} EROBERT {(int)(run.HillCaptureProgress * 100):00}%" :
                run.HillHeld && run.HillOwner >= 0 ? $"TEAM {run.HillOwner + 1} HAELT" :
                run.HillOwner >= 0 ? $"TEAM {run.HillOwner + 1} / FREI" : "PUNKT FREI";
            g.CenterText(status, (int)run.HillPosition.X, (int)run.HillPosition.Y - 8, 1,
                run.HillContested ? Alert : captureColor);
        }
    }

    private void DrawProgressRing(Vector2 center, float radius, float progress, Color color)
    {
        int segments = Math.Clamp((int)MathF.Ceiling(progress * 48), 1, 48);
        Vector2 previous = center + Geometry.Direction(-MathHelper.PiOver2) * radius;
        for (int i = 1; i <= segments; i++)
        {
            float angle = -MathHelper.PiOver2 + i * MathHelper.TwoPi / 48;
            Vector2 next = center + Geometry.Direction(angle) * radius;
            g.Line(previous, next, 5, color);
            previous = next;
        }
    }

    private void Station(Session run, Rectangle view)
    {
        Level level = run.Level;
        Rectangle floor = level.Floor;
        g.Box(new Rectangle(floor.X - 12, floor.Y - 12, floor.Width + 24, floor.Height + 24), new Color(15, 27, 43));
        g.Box(floor, new Color(48, 61, 74));
        var visible = Rectangle.Intersect(view, floor);
        g.TiledFloor(visible, 512, Color.White);

        if (run.IsHubwerk)
            DrawHubwerkDeck(run, visible);
        else if (run.IsDunkelzone)
            DrawDunkelzoneDeck(run, visible);
        else if (run.IsDoppelCore)
            DrawDoppelCoreDeck(run, visible);
        else if (run.IsLeviathan)
            DrawLeviathanDeck(run, visible);
        else if (level.Mode == Mode.Horde)
            DrawHordeDeck(run);
        else if (level.Mode == Mode.Coop)
        {
            for (int i = 0; i < Level.Zones.Length; i++)
            {
                var zone = Level.Zones[i];
                if (view.Right >= zone.Start && view.Left <= zone.End)
                    SectorArt(zone, floor, i, visible);
            }
        }
        else if (level.ArenaMap is { } map)
            ArenaArt(level, map);

        g.Frame(floor, new Color(45, 69, 86), 3);
        foreach (var cube in level.Obstacles)
            if (cube.Model is null && view.Intersects(cube.Bounds))
                DrawCubeFootprint(cube);

        foreach (var barrier in level.Barriers)
        {
            Rectangle bounds = barrier.Layout.Bounds;
            if (!view.Intersects(bounds))
                continue;
            g.Box(bounds, new Color(22, 29, 34));
            g.Frame(bounds, new Color(65, 75, 79), 2);
            if (barrier.Destroyed)
                for (int i = 0; i < 13; i++)
                {
                    var position = new Vector2(bounds.Left + (i + .5f) * bounds.Width / 13,
                        bounds.Center.Y + MathF.Sin(i * 5.3f) * bounds.Height * .42f);
                    g.Rect(position, new Vector2(6 + i % 4, 3 + i % 3), i * 1.33f, new Color(119, 106, 92));
                }
        }

        for (int i = 0; i < level.Gates.Length; i++)
        {
            var gate = level.Gates[i];
            if (!view.Intersects(gate))
                continue;
            float opening = level.GateTravel(i);
            Color light = Color.Lerp(Alert, Neon, opening);
            g.Box(gate, new Color(18, 30, 42));
            for (int y = gate.Top + 65; y < gate.Bottom - 55; y += 22)
            {
                var at = new Vector2(gate.Center.X, y);
                g.Line(at + new Vector2(-7, -5), at + new Vector2(5, 0), 2, light * .72f);
                g.Line(at + new Vector2(5, 0), at + new Vector2(-7, 5), 2, light * .72f);
            }
        }
    }

    private void DrawHordeDeck(Session run)
    {
        Vector2 supply = HordeLayout.Supply;
        Color supplyColor = run.HordeBreak > 0 ? Neon : Muted;
        var deck = new Rectangle((int)supply.X - 196, (int)supply.Y - 126, 392, 260);
        g.Box(deck, supplyColor * .06f);
        g.Frame(deck, supplyColor * .37f, 3);
        g.CenterText("NACHSCHUB", (int)supply.X, deck.Top + 16, 1, supplyColor);

        int entranceCount = run.HordeFront == HordeFront.East ? 1 : HordeLayout.Entrances.Length;
        for (int side = 0; side < entranceCount; side++)
        {
            Vector2 gate = HordeLayout.Entrances[side];
            Vector2 inward = Geometry.Unit(supply - gate);
            Vector2 across = new(-inward.Y, inward.X);
            Color signal = Alert * (run.HordeBreak > 3 ? .38f : .8f);
            g.Line(gate - across * 144, gate + across * 144, 3, signal);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 at = HordeLayout.Entry(side, i) + inward * 14;
                g.Line(at - across * 10, at + inward * 15, 3, signal);
                g.Line(at + across * 10, at + inward * 15, 3, signal);
            }
        }
    }

    private void DrawDoppelCoreDeck(Session run, Rectangle view)
    {
        Color accent = DoppelCoreLayout.Accent;
        var rim = run.Level.Floor;
        rim.Inflate(-27, -27);
        g.Frame(rim, accent * .47f, 5);
        g.Line(new Vector2(DoppelCoreLayout.CombatLine, rim.Top),
            new Vector2(DoppelCoreLayout.CombatLine, rim.Bottom), 3, accent * .72f);
        for (int y = 110; y < rim.Bottom; y += 84)
        {
            var at = new Vector2(DoppelCoreLayout.CombatLine - 21, y);
            if (view.Contains(at.ToPoint()))
                g.Polygon(at, 11, 3, 0, 3, accent * .84f);
        }
        DrawCoreSocket(DoppelCoreLayout.Bastion, new Color(255, 142, 65));
        DrawCoreSocket(DoppelCoreLayout.Prism, new Color(198, 102, 255));
        DrawArmoryPad(DoppelCoreLayout.ArmorySwitch, run.ArmoryProgress, "FUER WAFFENLAGER HALTEN");
        DrawArmoryPad(DoppelCoreLayout.ArmoryRelease, run.ArmoryReleaseProgress, "FUER AUSGANG HALTEN");
        if (run.ArmoryOpen && view.Contains(DoppelCoreLayout.ArmoryDoor.Center))
        {
            Vector2 at = DoppelCoreLayout.ArmoryDoor.Center.ToVector2();
            Color signal = run.ArmoryTimeLeft <= 2 ? Alert : new Color(120, 250, 174);
            g.CenterText($"{MathF.Ceiling(run.ArmoryTimeLeft):0}", (int)at.X, (int)at.Y - 14, 2, signal);
        }

        void DrawArmoryPad(Vector2 pad, float progress, string label)
        {
            if (!view.Contains(pad.ToPoint()))
                return;
            float radius = DoppelCoreLayout.SwitchRadius;
            Color signal = progress >= 1 ? new Color(120, 250, 174) : new Color(101, 231, 244);
            g.Disc(pad, radius * 2, signal * .25f);
            g.Polygon(pad, radius, 6, 0, 3, signal);
            if (progress > 0)
                DrawProgressRing(pad, radius + 7, progress, signal);
            g.CenterText(progress >= 1 ? "LAGER OFFEN" : label, (int)pad.X, (int)pad.Y - 10, 1, signal);
        }

        void DrawCoreSocket(Vector2 position, Color color)
        {
            var pad = new Rectangle((int)position.X - 118, (int)position.Y - 118, 236, 236);
            if (!view.Intersects(pad))
                return;
            g.Disc(position, 218, color * .16f);
            g.Polygon(position, 110, 8, MathHelper.PiOver4, 4, color * .63f);
            g.Polygon(position, 93, 8, MathHelper.PiOver4, 2, color * .42f);
        }
    }

    private void DrawLeviathanDeck(Session run, Rectangle visible)
    {
        Color accent = LeviathanLayout.Accent;
        int centerY = run.Level.Floor.Center.Y;
        for (int i = 0; i < LeviathanLayout.Decks.Length; i++)
        {
            var deck = LeviathanLayout.Decks[i];
            var gate = run.Level.Gates[i];
            Color signal = run.LeviathanDeckIndex == i && !run.LeviathanWaveActive ? Neon : accent;
            g.Line(new Vector2(gate.Left - 350, centerY - 240), new Vector2(gate.Right + 220, centerY - 240),
                3, signal * .47f);
            g.Line(new Vector2(gate.Left - 350, centerY + 240), new Vector2(gate.Right + 220, centerY + 240),
                3, signal * .47f);
            for (int x = gate.Left - 326; x < gate.Right + 224; x += 126)
            {
                if (!visible.Contains(x, centerY))
                    continue;
                var tip = new Vector2(x + 13, centerY);
                g.Line(tip + new Vector2(-19, -12), tip, 3, signal * .63f);
                g.Line(tip + new Vector2(-19, 12), tip, 3, signal * .63f);
            }
            if (visible.Contains(gate.Right + 250, centerY + 190))
                g.CenterText(deck.Name, gate.Right + 250, centerY + 190, 2, signal);
            foreach (var boss in deck.Bosses)
            {
                int radius = boss.Kind == AlienKind.Colossus ? 204 : 98;
                if (!visible.Intersects(new Rectangle((int)boss.Position.X - radius, (int)boss.Position.Y - radius,
                    radius * 2, radius * 2)))
                    continue;
                g.Disc(boss.Position, radius * 2, accent * .13f);
                g.Polygon(boss.Position, radius, 8, MathHelper.PiOver4, 4, accent * .55f);
                g.Polygon(boss.Position, radius * .85f, 8, MathHelper.PiOver4, 2, accent * .34f);
            }
        }
    }

    private void DrawCoreStrike(CoreStrike strike)
    {
        float progress = 1 - Math.Clamp(strike.Remaining / (CoreStrike.WarningSeconds + .25f), 0, 1);
        Color color = strike.BlastRadius > CoreStrike.Radius
            ? Color.Lerp(new Color(255, 132, 59), new Color(255, 232, 136), progress)
            : Color.Lerp(new Color(198, 102, 255), new Color(255, 187, 232), progress);
        float radius = strike.BlastRadius;
        g.Disc(strike.Position, radius * 2, color * (.15f + progress * .33f));
        g.Polygon(strike.Position, radius, 28, 0, 4, color);
        g.Polygon(strike.Position, MathHelper.Lerp(radius - 6, 9, progress), 18, 0, 2, color * .92f);
        g.Line(strike.Position - Vector2.UnitX * 13, strike.Position + Vector2.UnitX * 13, 3, color);
        g.Line(strike.Position - Vector2.UnitY * 13, strike.Position + Vector2.UnitY * 13, 3, color);
    }

    private void DrawDunkelzoneDeck(Session run, Rectangle view)
    {
        Color accent = DunkelzoneLayout.Accent;
        var rim = run.Level.Floor;
        rim.Inflate(-18, -18);
        g.Frame(rim, accent * .42f, 4);
        foreach (int y in new[] { 105, 715 })
        {
            g.Line(new Vector2(view.Left, y), new Vector2(view.Right, y), 3, accent * .42f);
            for (int x = Math.Max(0, view.Left / 96 * 96); x < view.Right; x += 96)
                g.Polygon(new Vector2(x, y), 9, 3, 0, 2, accent * .64f);
        }

        for (int i = 0; i < DunkelzoneLayout.Relays.Length; i++)
        {
            Vector2 pad = DunkelzoneLayout.Relays[i];
            if (!view.Intersects(new Rectangle((int)pad.X - 80, (int)pad.Y - 80, 160, 160)))
                continue;
            float progress = run.RelayProgress(i);
            bool ready = run.RelayReady(i);
            Color signal = progress >= 1 ? new Color(110, 251, 183) : ready ? accent : new Color(119, 133, 155);
            float radius = DunkelzoneLayout.RelayRadius;
            g.Disc(pad, radius * 2, signal * (ready ? .29f : .15f));
            g.Polygon(pad, radius, 6, 0, 3, signal);
            if (progress > 0)
                DrawProgressRing(pad, radius + 7, progress, signal);
            g.CenterText(progress >= 1 ? "ONLINE" : ready ? $"0{i + 1}" : "GESPERRT",
                (int)pad.X, (int)pad.Y - 11, 2, signal);
        }

        Vector2 core = DunkelzoneLayout.GuardianSpawn;
        if (view.Contains(core.ToPoint()))
        {
            g.Polygon(core, 108, 6, 0, 4, accent * .62f);
            g.Polygon(core, 89, 6, 0, 2, accent * .44f);
        }
    }

    private void DrawHubwerkDeck(Session run, Rectangle view)
    {
        Color accent = HubwerkLayout.Accent;
        var rim = HubwerkLayout.Floor;
        rim.Inflate(-18, -18);
        g.Frame(rim, accent * .36f, 3);
        foreach (int y in new[] { 214, 546 })
        {
            g.Line(new Vector2(view.Left, y), new Vector2(view.Right, y), 2, accent * .27f);
            for (int x = Math.Max(55, view.Left / 90 * 90); x < view.Right; x += 90)
            {
                var at = new Vector2(x, y);
                g.Line(at + new Vector2(-7, -5), at + new Vector2(6, 0), 2, accent * .48f);
                g.Line(at + new Vector2(6, 0), at + new Vector2(-7, 5), 2, accent * .48f);
            }
        }

        for (int i = 0; i < HubwerkLayout.PowerPads.Length; i++)
        {
            Vector2 pad = HubwerkLayout.PowerPads[i];
            if (!view.Contains(pad.ToPoint()))
                continue;
            float progress = run.PowerPadProgress(i);
            Color color = progress >= 1 ? new Color(121, 253, 135) : accent;
            float radius = HubwerkLayout.PadRadius;
            g.Disc(pad, radius * 2, color * .15f);
            g.Polygon(pad, radius, 8, MathHelper.PiOver4, 3, color * .7f);
            if (progress > 0)
                DrawShieldArc(pad, radius + 7, -MathHelper.PiOver2, MathHelper.TwoPi * progress, color, 3);
            g.CenterText($"0{i + 1}", (int)pad.X, (int)pad.Y - 12, 2, color);
        }

        if (view.Contains(HubwerkLayout.BossSpawn.ToPoint()))
        {
            g.Ring(HubwerkLayout.BossSpawn, 88, accent * .42f);
            g.Polygon(HubwerkLayout.BossSpawn, 62, 8, MathHelper.PiOver4, 3, accent * .26f);
        }
    }

    private void ArenaArt(Level level, ArenaLayout map)
    {
        Color accent = map.Accent;
        Rectangle rim = map.Floor;
        rim.Inflate(-12, -12);
        g.Frame(rim, accent * .29f, 3);

        foreach (DeckMarking deck in map.Decks)
        {
            Rectangle area = deck.Area;
            g.Box(area, accent * (deck.Hazard ? .065f : .042f));
            g.Frame(area, accent * (deck.Hazard ? .18f : .25f), 2);
            if (deck.Hazard)
            {
                for (int x = area.Left + 8; x + 17 < area.Right; x += 24)
                {
                    g.Line(new Vector2(x, area.Top + 10), new Vector2(x + 13, area.Top + 3), 3, accent * .43f);
                    g.Line(new Vector2(x, area.Bottom - 3), new Vector2(x + 13, area.Bottom - 10), 3, accent * .43f);
                }
            }
            else
            {
                foreach (int side in new[] { area.Left + 3, area.Right - 7 })
                    for (int y = area.Top + 12; y + 15 < area.Bottom; y += 42)
                        g.Box(new Rectangle(side, y, 4, 15), accent * .32f);
            }
        }

        Vector2 center = map.ControlPoints[0];
        int sides = level.Arena == ArenaKind.ReactorRing ? 16 : 8;
        g.Polygon(center, 95, sides, MathHelper.Pi / sides, 2, accent * .37f);
        g.Polygon(center, 107, sides, MathHelper.Pi / sides, 1, accent * .2f);
        foreach (var at in level.Spawns)
        {
            Color teamMark = Fighter.TeamColorFor(at.X < center.X ? 0 : 1);
            g.Polygon(at, 34, 8, MathHelper.Pi / 8, 2, teamMark * .42f);
            g.Polygon(at, 25, 8, MathHelper.Pi / 8, 1, teamMark * .25f);
        }
        g.CenterText(level.ArenaName, map.Floor.Center.X, map.Floor.Top + 28, 2, accent * .72f);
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
        Color body = cube.Kind switch
        {
            ObstacleKind.CargoContainer => new Color(41, 47, 53),
            ObstacleKind.ReinforcedWall => new Color(37, 43, 52),
            ObstacleKind.RelayStructure => new Color(19, 47, 58),
            _ => cube.BlocksProjectiles ? new Color(24, 37, 52) : new Color(24, 49, 57)
        };
        Color rim = cube.Kind switch
        {
            ObstacleKind.CargoContainer => new Color(145, 105, 72),
            ObstacleKind.ReinforcedWall => new Color(111, 130, 145),
            ObstacleKind.RelayStructure => new Color(66, 207, 220),
            _ => cube.BlocksProjectiles ? new Color(64, 88, 108) : new Color(67, 149, 157)
        };
        int detail = Math.Clamp(Math.Min(bounds.Width, bounds.Height) / 24, 2, 5);
        g.Box(bounds, body);
        g.Frame(bounds, rim, detail);
        g.Box(new Rectangle(bounds.X + detail + 4, bounds.Y + detail + 4,
            Math.Max(1, bounds.Width - (detail + 4) * 2), detail), rim * .82f);
        g.Box(new Rectangle(bounds.X + detail + 4, bounds.Bottom - detail - 5,
            Math.Max(1, bounds.Width - (detail + 4) * 2), detail), new Color(11, 20, 31));
        if (cube.Kind == ObstacleKind.CargoContainer && bounds.Width > 90)
        {
            for (int x = bounds.Left + 22; x < bounds.Right - 12; x += 38)
            {
                g.Box(new Rectangle(x, bounds.Top + detail + 5, 5, Math.Max(6, bounds.Height - (detail + 5) * 2)), rim * .8f);
                g.Box(new Rectangle(x - 2, bounds.Bottom - detail - 6, 9, 3), new Color(11, 20, 31));
            }
        }
        else if (cube.Kind == ObstacleKind.ReinforcedWall)
        {
            g.Box(new Rectangle(bounds.X + 8, bounds.Center.Y - 2, Math.Max(1, bounds.Width - 16), 4), rim * .85f);
            for (int x = bounds.Left + 18; x < bounds.Right - 8; x += 48)
                g.Box(new Rectangle(x, bounds.Top + 4, 5, bounds.Height - 8), new Color(13, 25, 37));
        }
        else if (cube.Kind == ObstacleKind.RelayStructure)
        {
            int coreW = Math.Max(12, bounds.Width / 3), coreH = Math.Max(12, bounds.Height / 3);
            var core = new Rectangle(bounds.Center.X - coreW / 2, bounds.Center.Y - coreH / 2, coreW, coreH);
            g.Box(core, new Color(11, 24, 37));
            g.Frame(core, rim, 3);
            g.Box(new Rectangle(core.Center.X - 3, core.Top + 4, 6, core.Height - 8), Neon * .7f);
        }
        else if (bounds.Width > 96)
        {
            int mid = bounds.Center.X;
            g.Line(new Vector2(mid, bounds.Top + detail + 5), new Vector2(mid, bounds.Bottom - detail - 5),
                2, cube.BlocksProjectiles ? Steel : new Color(40, 94, 100));
        }
        g.Box(new Rectangle(bounds.Center.X - 8, bounds.Top + detail + 5, 16, detail),
            cube.BlocksProjectiles ? Neon * .56f : new Color(104, 243, 222) * .72f);
    }

    private void DrawHazardFields(Session run, Rectangle view)
    {
        foreach (var field in run.HazardFields)
        {
            if (!view.Intersects(new Rectangle((int)(field.Position.X - field.Radius),
                    (int)(field.Position.Y - field.Radius), (int)(field.Radius * 2), (int)(field.Radius * 2))))
                continue;
            if (field.Puddle is { } puddle)
            {
                float fade = MathHelper.Lerp(.64f, 1, Math.Clamp(field.Life / .7f, 0, 1));
                float diameter = puddle.SurfaceRadius(field.Life) * AcidPuddle.TextureExtent * 2;
                g.Sprite("AcidPuddles", puddle.Variant, field.Position,
                    new Vector2(diameter), puddle.Rotation, Color.White * fade);
            }
            else
            {
                Color color = field.Ignited ? new Color(255, 131, 51) : new Color(176, 220, 123);
                for (int i = 0; i < 9; i++)
                {
                    float angle = i * 2.399f + run.Time * (field.Ignited ? .35f : .14f);
                    float distance = field.Radius * (.08f + .4f * ((i * 37 % 9) / 9f));
                    var at = field.Position + Geometry.Direction(angle) * distance;
                    float size = field.Radius * (.56f + .23f * MathF.Sin(run.Time * 1.8f + i) * (field.Ignited ? .2f : .34f));
                    var tint = PremultipliedTint(color, field.Ignited ? 62 : 33);
                    g.Sprite("SoftPuffs", i, at, new Vector2(size), run.Time * (i % 2 == 0 ? .12f : -.1f), tint);
                }
            }
        }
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
            var upgradeColor = pickup.ReservedSlot is int slot ? Fighter.ColorForSlot(slot) : new Color(255, 198, 93);
            g.Halo(at, 42, upgradeColor, .32f);
            g.Polygon(at, 19, 6, time * .35f, 2, upgradeColor * .8f);
            g.Sprite("Glitter", 4, at, new Vector2(24), -time * .24f, upgradeColor);
            g.CenterText("+", (int)at.X, (int)at.Y - 4, 2, Paper);
            if (pickup.ReservedSlot is int owner)
                g.CenterText($"P{owner + 1}", (int)at.X, (int)at.Y + 19, 1, upgradeColor);
            return;
        }
        if (pickup.Shield != ShieldKind.None)
        {
            Color shieldColor = Shields.Color(pickup.Shield);
            g.Halo(at, 42, shieldColor, .3f);
            g.Polygon(at, 20, 6, time * .24f, 2, shieldColor * .82f);
            switch (pickup.Shield)
            {
                case ShieldKind.Reflector:
                    g.Ring(at, 13, shieldColor);
                    g.Line(at - new Vector2(8, 0), at + new Vector2(8, 0), 2, shieldColor);
                    break;
                case ShieldKind.RotatingRing:
                    DrawShieldArc(at, 15, time * 1.4f, MathHelper.TwoPi, shieldColor, 3);
                    break;
                case ShieldKind.Buffer:
                    g.Box(new Rectangle((int)at.X - 7, (int)at.Y - 7, 14, 14), shieldColor * .9f);
                    g.Line(at - new Vector2(5, 0), at + new Vector2(5, 0), 2, Paper);
                    break;
                case ShieldKind.Directional:
                    g.Line(at + new Vector2(-10, 6), at + new Vector2(0, -11), 3, shieldColor);
                    g.Line(at + new Vector2(0, -11), at + new Vector2(10, 6), 3, shieldColor);
                    break;
            }
            return;
        }
        Color color = pickup.Team is int team ? Fighter.TeamColorFor(team) :
            pickup.Weapon is WeaponKind kind ? Weapons.Get(kind).Color : new Color(112, 255, 146);
        g.Halo(at, 46, color, .5f);
        g.Polygon(at, 28, 4, time * .6f, 1.5f, color * .43f);
        string sprite = pickup.Weapon is WeaponKind weapon ? WeaponSprite(weapon) : "Marine/MarineTorso.png";
        g.SpriteFile(sprite, at, pickup.Weapon.HasValue ? new Vector2(46, 38) : new Vector2(29),
            pickup.Weapon.HasValue ? MathHelper.PiOver2 + time * .12f : 0, Color.White);
    }

    internal static string WeaponSprite(WeaponKind kind) => kind switch
    {
        WeaponKind.Pulse => "Marine/PulsePistol.png",
        WeaponKind.Burst => "Marine/BurstSMG.png",
        WeaponKind.Scatter => "Marine/Scattergun.png",
        WeaponKind.Rail => "Marine/RailLance.png",
        WeaponKind.Flame => "Marine/FlameProjector.png",
        WeaponKind.Arc => "Marine/ArcCoil.png",
        WeaponKind.Rocket => "Marine/Starbreaker.png",
        WeaponKind.Grenade => "Marine/GrenadePistol.png",
        WeaponKind.LaserMinigun => "Marine/LaserMinigun.png",
        _ => "Marine/SporeLauncher.png"
    };

    private static int MuzzleVariant(WeaponKind weapon, int playerSlot)
    {
        var pair = weapon switch
        {
            WeaponKind.Pulse => (0, 5),
            WeaponKind.Burst or WeaponKind.Scatter or WeaponKind.Rocket => (1, 6),
            WeaponKind.Rail or WeaponKind.LaserMinigun or WeaponKind.Arc => (2, 7),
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

    private void DrawActiveShield(Fighter fighter, float time, Vector2 face)
    {
        Vector2 at = fighter.Position;
        float integrity = Shields.HasHealth(fighter.Shield)
            ? Math.Clamp(fighter.ShieldHealth / Shields.MaxHealth(fighter.Shield), 0, 1) : 1;
        float flicker = Shields.HasHealth(fighter.Shield) && integrity < .2f &&
            ((int)(time * 18 + fighter.Slot) & 1) == 0 ? .42f : 1;
        Color color = Shields.Color(fighter.Shield) * (.55f + .35f * integrity) * flicker;
        switch (fighter.Shield)
        {
            case ShieldKind.Reflector:
                DrawShieldArc(at, 33, Geometry.Angle(face) - MathHelper.PiOver2,
                    MathHelper.Pi, color, 3);
                break;
            case ShieldKind.RotatingRing:
                DrawRotatingShield(at, fighter, time, color, 40, 4);
                break;
            case ShieldKind.Buffer:
                DrawShieldArc(at, 34, -MathHelper.PiOver2, MathHelper.TwoPi * integrity, color, 4);
                break;
            case ShieldKind.Directional:
                float angle = Geometry.Angle(face);
                DrawShieldArc(at + face * 18, 54, angle - MathHelper.PiOver2,
                    MathHelper.Pi, color, 5);
                g.Line(at + face * 20 - new Vector2(-face.Y, face.X) * 54,
                    at + face * 20 + new Vector2(-face.Y, face.X) * 54, 2, color * .56f);
                break;
        }
    }

    private void DrawRotatingShield(Vector2 center, Fighter fighter, float time, Color color, float radius,
        float thickness)
    {
        const int segments = 96;
        float rotation = time * 3.125f + fighter.Slot * .73f;
        Vector2? previous = null;
        for (int i = 0; i <= segments; i++)
        {
            float angle = rotation + MathHelper.TwoPi * i / segments;
            bool gap = fighter.ShieldGaps.Any(localGap =>
                MathF.Abs(MathHelper.WrapAngle(angle - rotation - localGap)) < MathHelper.ToRadians(15));
            if (gap)
            {
                previous = null;
                continue;
            }
            Vector2 point = center + Geometry.Direction(angle) * radius;
            if (previous is Vector2 prior)
                g.Line(prior, point, thickness, color);
            previous = point;
        }
    }

    private void DrawShieldArc(Vector2 center, float radius, float start, float sweep, Color color, float thickness)
    {
        int segments = Math.Max(8, (int)(sweep * radius / 8));
        Vector2 previous = center + Geometry.Direction(start) * radius;
        for (int i = 1; i <= segments; i++)
        {
            float angle = start + sweep * i / segments;
            Vector2 next = center + Geometry.Direction(angle) * radius;
            g.Line(previous, next, thickness, color);
            previous = next;
        }
    }

    private void DrawMarker(Fighter fighter, Mode mode)
    {
        if (mode == Mode.Horde && !fighter.Alive)
        {
            Vector2 center = fighter.Position;
            g.Ring(center, 65, fighter.Color * .62f);
            if (fighter.Revive > 0)
                DrawProgressRing(center, 31, fighter.Revive / Session.ReviveTime, fighter.Color);
            g.CenterText("SOS", (int)center.X, (int)center.Y + 23, 1, Paper);
        }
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
        if (!fighter.Alive)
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

    private void DrawColossusTelegraph(Alien boss, Level level)
    {
        float charge = 1 - boss.Telegraph / Session.ColossusWarning(boss);
        float projectileRadius = Weapons.Get(WeaponKind.Spore).Radius;
        foreach (float shotAngle in Session.ColossusShotAngles(boss))
        {
            Vector2 direction = Geometry.Direction(shotAngle);
            Vector2 start = boss.Position + direction * (boss.Radius + 8);
            for (int step = 0; step < 48; step++)
            {
                Vector2 end = start + direction * ((step + 1) * 12);
                if (!level.ProjectileFree(end, projectileRadius))
                    break;
                if (step % 5 < 3)
                    g.Line(start + direction * (step * 12), end, 3 + 2 * charge,
                        boss.Color * ((.45f + .38f * charge) * (1 - step * .012f)));
            }
        }
    }

    private void DrawTelegraph(Alien boss, bool relayGuardian = false)
    {
        float duration = boss.Kind switch
        {
            AlienKind.Sentinel or AlienKind.Riftweaver => .69f,
            AlienKind.Titan => 1.15f,
            AlienKind.Nebelrochen => 1.02f,
            _ => .78f
        };
        if (boss.Kind == AlienKind.Bastion)
            duration = boss.Pattern % 2 == 0 ? .94f : .76f;
        if (relayGuardian)
            duration = boss.Pattern % 2 == 0 ? .8f : 1.1f;
        float windup = 1 - Math.Clamp(boss.Telegraph / duration, 0, 1);
        float pulse = .65f + MathF.Sin(boss.Animation * 23) * .15f + windup * .2f;
        Color color = boss.Color * pulse;
        if (boss.Kind != AlienKind.Bastion)
            g.Ring(boss.Position, boss.Radius + 14 + MathF.Sin(boss.Animation * 15) * 3, color * .9f);
        if (relayGuardian && boss.Pattern % 2 != 0)
        {
            float radius = MathHelper.Lerp(145, 215, windup);
            float opening = Geometry.Angle(boss.AttackDirection);
            DrawShieldArc(boss.Position, radius, opening + MathHelper.PiOver4, MathHelper.TwoPi - MathHelper.PiOver2,
                color, 5);
            return;
        }
        if (!ShowBossShotGuides)
            return;
        bool radialPattern = boss.Kind switch
        {
            AlienKind.Warden or AlienKind.Bastion or AlienKind.Nebelrochen => boss.Pattern % 2 == 0,
            AlienKind.Riftweaver => boss.Pattern % 2 != 0,
            _ => false
        };
        if (radialPattern)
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
        int pellets = relayGuardian ? 7 : boss.Kind switch
        {
            AlienKind.Sentinel => 5,
            AlienKind.Riftweaver => boss.Health < boss.MaxHealth * .45f ? 11 : 9,
            AlienKind.Nebelrochen => boss.Health < boss.MaxHealth * .4f ? 15 : 11,
            AlienKind.Bastion => 11,
            AlienKind.Titan => boss.Health <= boss.MaxHealth * .42f ? 13 : 9,
            _ => 7
        };
        float spread = relayGuardian ? .13f :
            boss.Kind switch
            {
                AlienKind.Sentinel => .1f,
                AlienKind.Riftweaver => .09f,
                AlienKind.Nebelrochen => .092f,
                AlienKind.Titan => .125f,
                AlienKind.Bastion => .108f,
                _ => .14f
            };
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

    private void DrawShot(Shot shot, float time, Camera camera)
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
            WeaponKind.Grenade => "Projectiles/Grenade-01.png",
            WeaponKind.LaserMinigun => "Projectiles/Rail-01.png",
            _ => "Projectiles/Spore-01.png"
        };
        Vector2 size = shot.Kind switch
        {
            WeaponKind.Rail => new Vector2(66, 15),
            WeaponKind.LaserMinigun => new Vector2(36, 12),
            WeaponKind.Rocket => new Vector2(31, 21),
            WeaponKind.Flame => new Vector2(41, 28),
            WeaponKind.Grenade => new Vector2(27, 24),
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
        {
            Vector2 at = shot.Kind == WeaponKind.Grenade
                ? camera.ProjectToGround(shot.Position, shot.Altitude) : shot.Position;
            if (shot.Kind == WeaponKind.Grenade)
            {
                float height = Math.Clamp(shot.Altitude / 135, 0, 1);
                g.Oval(shot.Position + new Vector2(6 + height * 10, 8 + height * 13),
                    new Vector2(22 - height * 9, 13 - height * 5), new Color(4, 8, 14, (int)(104 - height * 48)));
                g.Halo(at, 29 - height * 10, tint, .66f - height * .22f);
            }
            g.SpriteFile(sprite, at, size, Geometry.Angle(direction), tint * .95f);
        }
        if (shot.Kind is WeaponKind.Rocket or WeaponKind.Grenade or WeaponKind.Arc or WeaponKind.Rail or WeaponKind.LaserMinigun)
            g.Halo(shot.Kind == WeaponKind.Grenade ? camera.ProjectToGround(shot.Position, shot.Altitude) : shot.Position,
                shot.Kind is WeaponKind.Rail or WeaponKind.LaserMinigun ? 34 : shot.Kind == WeaponKind.Grenade ? 30 : 28,
                tint, .72f);
    }
    private void DrawEffects(Effects fx, Camera camera, float time)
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
            case ParticleKind.AcidBubble:
                DrawAcidBubble(p, camera, 1 - age);
                break;
            case ParticleKind.AcidMist:
                float drift = 1 - age;
                Vector2 mistAt = camera.ProjectToGround(p.Position, 5 + drift * 60);
                float mistSize = p.Size * (.55f + drift * 1.25f);
                int opacity = (int)(MathF.Sin(MathHelper.Pi * drift) * age * 122);
                g.Sprite("SoftPuffs", p.Variant, mistAt, new Vector2(mistSize * 1.35f, mistSize),
                    p.Rotation, PremultipliedTint(p.Color, opacity));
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
            if (arc.Style != ArcStyle.TeslaStrike)
                DrawLightning(arc, camera, time);
        }
    }

    private void DrawAcidSplash(AcidSplash splash, Camera camera)
    {
        float progress = splash.Progress;
        Vector2 ground = splash.PositionAt(progress);
        float height = splash.HeightAt(progress);
        Vector2 at = camera.ProjectToGround(ground, height);
        float tailProgress = Math.Max(0, progress - .19f);
        Vector2 tail = camera.ProjectToGround(splash.PositionAt(tailProgress), splash.HeightAt(tailProgress));
        float size = splash.Size * MathHelper.Lerp(1, .77f, progress);

        g.Oval(ground, new Vector2(size * .9f, size * .66f), Ink * .30f);
        g.Halo(at, size * 2.4f, new Color(139, 231, 74), .35f);
        g.Line(tail, at, size * .42f, new Color(112, 203, 54) * (.44f * progress));
        g.Oval(at, new Vector2(size, size * .86f), new Color(55, 121, 22));
        g.Oval(at - new Vector2(.08f, .12f) * size, new Vector2(size * .81f, size * .69f),
            new Color(143, 226, 64));
        g.Disc(at - new Vector2(.23f, .25f) * size, size * .29f, new Color(227, 255, 151));
    }

    private void DrawAcidBubble(Particle bubble, Camera camera, float progress)
    {
        const float Pop = .77f;
        if (progress < Pop)
        {
            float swell = progress / Pop;
            float size = bubble.Size * MathHelper.Lerp(.26f, 1, MathF.Sqrt(swell));
            Vector2 at = camera.ProjectToGround(bubble.Position, swell * 18);
            float fadeIn = Math.Clamp(swell * 6, 0, 1);
            g.Disc(at, size, new Color(44, 104, 22) * (.66f * fadeIn));
            g.Ring(at, size, bubble.Color * (.85f * fadeIn));
            g.Disc(at - new Vector2(.19f, .22f) * size, size * .29f,
                new Color(228, 255, 165) * (.95f * fadeIn));
        }
        else
        {
            float pop = (progress - Pop) / (1 - Pop);
            Vector2 at = camera.ProjectToGround(bubble.Position, 18);
            g.Ring(at, bubble.Size * (1 + pop), bubble.Color * ((1 - pop) * .8f));
        }
    }

    private void DrawLightning(Arc arc, Camera camera, float time)
    {
        float depthScale = 1 / MathF.Cos(WeaponRig.CameraTilt);
        const int segments = 11;
        float fade = Math.Clamp(arc.Life / arc.Duration, 0, 1);
        Vector2 axis = arc.To - arc.From;
        bool vertical = axis.LengthSquared() < 1 && arc.ToHeight > arc.FromHeight;
        Vector2 side = axis.LengthSquared() < 1 ? Vector2.UnitX : Vector2.Normalize(new Vector2(-axis.Y, axis.X));
        float jitter = vertical ? 32 : Math.Clamp(axis.Length() * .075f, 4, 24);

        Vector2 Project(Vector2 position, float height) => camera.ProjectToGround(
            new Vector3(position.X, height, position.Y * depthScale));
        Vector2 Point(int index)
        {
            float t = index / (float)segments;
            Vector2 p = Vector2.Lerp(arc.From, arc.To, t);
            if (index != 0 && index != segments)
            {
                float jag = MathF.Sin(index * 17.31f + time * 71 + arc.From.X * .037f + arc.To.Y * .019f);
                p += side * jag * jitter;
                if (vertical)
                    p.Y += MathF.Cos(index * 11.7f + time * 55) * jitter * .67f;
            }
            float height = MathHelper.Lerp(arc.FromHeight, arc.ToHeight, t);
            height += index == 0 || index == segments ? 0 : MathF.Sin(index * 8.7f + time * 53) * 4;
            return Project(p, height);
        }

        Vector2 prior = Point(0);
        for (int i = 1; i <= segments; i++)
        {
            Vector2 next = Point(i);
            g.Line(prior, next, 11, arc.Color * (fade * .38f));
            g.Line(prior, next, 4, arc.Color * (fade * .93f));
            g.Line(prior, next, 1.65f, Paper * fade);
            if (arc.Style == ArcStyle.SkyDischarge && i is 3 or 6 or 8)
            {
                Vector2 lateral = side * (i % 2 == 0 ? 26 : -22);
                Vector2 forward = (Point(i + 1) - next) * .46f;
                Vector2 bend = next + lateral * .55f + forward;
                Vector2 tip = next + lateral + forward * 1.8f;
                g.Line(next, bend, 5, arc.Color * (fade * .52f));
                g.Line(bend, tip, 3, arc.Color * (fade * .40f));
                g.Line(next, bend, 1.2f, Paper * (fade * .68f));
                g.Line(bend, tip, .8f, Paper * (fade * .45f));
            }
            prior = next;
        }
    }

    private void DrawAlienVents(Session run, Rectangle view, Camera camera)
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
                    alien.Position, alien.Aim, camera, scale, BlockbenchRenderer.AlienAnimationPhase(alien),
                    alien.MoveBlend, alien.AttackMotion, BlockbenchRenderer.AlienVisualTelegraph(alien));
                var position = anchor + new Vector2((vent == 0 ? -1 : 1) * puff * 3, -phase * 20);
                float size = (14 + phase * 19) * scale / WeaponRig.ModelScale;
                int variant = (int)(alien.Animation * 3 + vent * 3 + puff) & 7;
                var tint = alien.Color * ((1 - phase) * .66f);
                g.Sprite("SoftPuffs", variant, position, new Vector2(size), run.Time * (vent == 0 ? .24f : -.24f) + puff,
                    PremultipliedTint(tint, (int)(80 * (1 - phase))));
            }
        }
    }

    private void DrawEnvironmentEffects(Session run, Rectangle view, Camera camera)
    {
        float groundDepthScale = 1 / MathF.Cos(WeaponRig.CameraTilt);
        Vector2 AtHeight(Vector2 position, float height) => camera.ProjectToGround(
            new Vector3(position.X, height, position.Y * groundDepthScale));

        foreach (EnvironmentVent vent in run.Level.Vents)
        {
            bool warning = vent.Warning(vent.PhaseAt(run.Time));
            Color color = vent.Kind == VentKind.Steam ? new Color(166, 218, 241) : new Color(132, 235, 109);
            Vector2 start = AtHeight(vent.Position, vent.Height);
            if (!view.Contains(vent.Position.ToPoint()) && !view.Contains(start.ToPoint())) continue;
            g.Disc(start, 10, color * (warning ? .95f : .8f));
            if (warning)
                g.Ring(start, 19 + MathF.Sin(run.Time * 11) * 2, color * .82f);
        }

        foreach (var particle in run.VentParticles)
        {
            Vector2 position = AtHeight(particle.Position, particle.Height);
            if (!view.Contains(position.ToPoint()))
                continue;

            bool toxic = particle.Kind == VentKind.Toxic;
            Color color = toxic
                ? Color.Lerp(new Color(112, 165, 67), new Color(181, 222, 97), particle.Variant / 7f)
                : new Color(196, 224, 240);
            float size = particle.Size;
            g.Sprite("SoftPuffs", particle.Variant, position, new Vector2(size, size * particle.Aspect),
                particle.Rotation, PremultipliedTint(color, (int)(particle.Opacity * (toxic ? 168 : 117))));
        }

        foreach (PipeRoute pipe in run.Level.PipeRoutes)
        {
            Vector2 direction = Geometry.Unit(pipe.Direction);
            Vector2 endGround = pipe.FloorStart + direction * pipe.Span;
            Vector2 bottomStart = AtHeight(pipe.FloorStart, 0);
            Vector2 topStart = AtHeight(pipe.FloorStart, pipe.Height);
            Vector2 topEnd = AtHeight(endGround, pipe.Height);
            Vector2 bottomEnd = AtHeight(endGround, 0);
            if (!view.Contains(pipe.FloorStart.ToPoint()) && !view.Contains(endGround.ToPoint())) continue;

            // One continuous run rises from the deck, crosses six floor tiles overhead,
            // and drops back down. Its projected pipe geometry is visual only.
            PipeSegment(bottomStart, topStart);
            PipeSegment(topStart, topEnd);
            PipeSegment(topEnd, bottomEnd);
            g.Disc(bottomStart, 10, new Color(42, 59, 73));
            g.Disc(bottomStart, 6, new Color(123, 154, 174));
            g.Disc(bottomEnd, 10, new Color(42, 59, 73));
            g.Disc(bottomEnd, 6, new Color(123, 154, 174));
            for (float distance = 90; distance < pipe.Span; distance += 110)
            {
                Vector2 supportGround = pipe.FloorStart + direction * distance;
                Vector2 supportTop = AtHeight(supportGround, pipe.Height + 26);
                Vector2 supportBottom = AtHeight(supportGround, pipe.Height - 8);
                g.Line(supportTop, supportBottom, 4, new Color(33, 48, 62));
                g.Line(supportTop, supportBottom, 1.5f, new Color(122, 147, 164) * .78f);
            }
        }

        void PipeSegment(Vector2 from, Vector2 to)
        {
            g.Line(from, to, 16, new Color(18, 30, 43) * .98f);
            g.Line(from, to, 11, new Color(79, 101, 120));
            g.Line(from + new Vector2(0, -2), to + new Vector2(0, -2), 3, new Color(150, 178, 193) * .85f);
            g.Line(from + new Vector2(0, 4), to + new Vector2(0, 4), 2, new Color(35, 54, 71));
        }

        for (int i = 0; i < run.Level.ReactorPulses.Length; i++)
        {
            ReactorPulse reactor = run.Level.ReactorPulses[i];
            var (stage, progress) = run.ReactorVisual(i);
            if (stage is ReactorStage.Charging or ReactorStage.Armed)
            {
                bool armed = stage == ReactorStage.Armed;
                Color color = armed ? new Color(157, 202, 255) : new Color(165, 133, 255);
                float radius = 55 + progress * reactor.Radius * .43f;
                float strength = armed ? .66f + .21f * MathF.Abs(MathF.Sin(run.Time * 22)) : .17f + .33f * progress;
                g.Ring(reactor.Position, radius, color * strength);
                g.Ring(reactor.Position, radius * .71f, color * (strength * .64f));
            }
            else if (stage == ReactorStage.Flash)
            {
                g.Ring(reactor.Position, 40 + progress * 130, new Color(159, 211, 255) * ((1 - progress) * .92f));
            }
        }

        foreach (var barrier in run.Level.Barriers)
        {
            Rectangle bounds = barrier.Layout.Bounds;
            if (!view.Intersects(bounds))
                continue;
            if (barrier.Warning)
            {
                float blink = .47f + .43f * MathF.Abs(MathF.Sin(run.Time * 11));
                bounds.Inflate(4, 5);
                g.Frame(bounds, new Color(255, 167, 49) * blink, 3);
            }
            if (barrier.Destructible && !barrier.Destroyed && barrier.Integrity < 1)
            {
                var at = AtHeight(bounds.Center.ToVector2(), barrier.Height + 7);
                var left = at - new Vector2(25, 0);
                g.Line(left, at + new Vector2(25, 0), 5, Ink);
                g.Line(left, left + new Vector2(50 * barrier.Integrity, 0), 3, new Color(255, 175, 70));
            }
        }

        for (int i = 0; i < run.Level.Gates.Length; i++)
        {
            if (!run.Level.GateWarning(i)) continue;
            Rectangle gate = run.Level.Gates[i];
            float blink = .42f + .58f * MathF.Abs(MathF.Sin(run.Time * 11));
            g.Frame(gate, Alert * blink, 4);
            g.Ring(gate.Center.ToVector2(), 34 + blink * 6, Alert * (blink * .6f));
        }
    }

    private void DrawLighting(Session run, Rectangle view, Camera camera)
    {
        foreach (var obstacle in run.Level.Obstacles)
        {
            if (obstacle.Model is not EnvironmentProp prop || !view.Intersects(obstacle.Bounds) ||
                !models.TryProjectEnvironmentGlow(obstacle, prop, camera, out Vector2 at))
                continue;
            Color color = prop switch
            {
                EnvironmentProp.Core => new Color(155, 110, 255),
                _ => Neon
            };
            float pulse = .20f + MathF.Sin(run.Time * 2 + obstacle.Bounds.X * .021f) * .045f;
            g.Halo(at, 52, color, pulse);
        }
        foreach (EnvironmentVent vent in run.Level.Vents)
        {
            float phase = vent.PhaseAt(run.Time);
            bool active = vent.Venting(phase);
            bool warning = vent.Warning(phase);
            if (active || warning)
                g.Halo(vent.Position, active ? 72 : 42,
                    vent.Kind == VentKind.Steam ? new Color(130, 212, 255) : new Color(132, 244, 101),
                    active ? .22f : .1f);
        }
        for (int i = 0; i < run.Level.ReactorPulses.Length; i++)
        {
            ReactorPulse reactor = run.Level.ReactorPulses[i];
            var (stage, progress) = run.ReactorVisual(i);
            float pulse = stage switch
            {
                ReactorStage.Charging => .14f + .38f * progress,
                ReactorStage.Armed => .62f + MathF.Abs(MathF.Sin(run.Time * 22)) * .2f,
                ReactorStage.Flash => .88f * (1 - progress),
                _ => .1f
            };
            Color color = stage is ReactorStage.Armed or ReactorStage.Flash
                ? new Color(173, 210, 255) : new Color(168, 121, 255);
            Vector2 core = camera.ProjectToGround(reactor.Position, ReactorPulse.EmitterHeight);
            g.Halo(core, 90 + 55 * pulse, color, pulse);
        }
        foreach (var barrel in run.Level.Barrels)
            if (barrel.Active && view.Contains(barrel.Position.ToPoint()))
                g.Halo(barrel.Position, 74, BarrelColor(barrel.Kind), barrel.HitFlash > 0 ? .72f : .18f);
        foreach (var field in run.HazardFields)
            if (field.Kind == HazardFieldKind.Gas && view.Contains(field.Position.ToPoint()))
                g.Halo(field.Position, field.Radius * 1.5f,
                    field.Ignited ? new Color(255, 113, 45) : new Color(169, 219, 108),
                    field.Ignited ? .46f : .13f);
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
                        alien.Position, alien.Aim, camera, scale, BlockbenchRenderer.AlienAnimationPhase(alien),
                        alien.MoveBlend, alien.AttackMotion, BlockbenchRenderer.AlienVisualTelegraph(alien));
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
        {
            Vector2 shotPosition = camera.ProjectToGround(shot.Position, shot.Altitude);
            if (view.Contains(shotPosition.ToPoint()))
                g.Halo(shotPosition, shot.Kind == WeaponKind.Flame ? 72 : shot.Radius * 9 + 23,
                    Weapons.Get(shot.Kind).Color, .49f);
        }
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

    private static Color BarrelColor(BarrelKind kind) => kind switch
    {
        BarrelKind.Acid => new Color(139, 255, 77),
        BarrelKind.Gas => new Color(238, 208, 91),
        _ => new Color(255, 139, 61)
    };
}
