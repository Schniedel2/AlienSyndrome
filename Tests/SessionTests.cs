using System.Text.Json;
using Microsoft.Xna.Framework;
using VoidRelay;
using Xunit;

namespace VoidRelay.Tests;

public sealed class SessionTests
{
    [Fact]
    public void HordeRecordCountsOnlyImprovementsForTheSamePartyAndFront()
    {
        var preferences = JsonSerializer.Deserialize<DisplayPreferences>("""{"HordeBots":2}""")!;
        Assert.False(preferences.TrySetHordeRecord(HordeFront.East, 1, 2, 0));
        Assert.True(preferences.TrySetHordeRecord(HordeFront.East, 1, 2, 6));
        Assert.False(preferences.TrySetHordeRecord(HordeFront.East, 1, 2, 6));
        Assert.False(preferences.TrySetHordeRecord(HordeFront.East, 1, 2, 4));
        Assert.True(preferences.TrySetHordeRecord(HordeFront.East, 1, 2, 8));
        Assert.True(preferences.TrySetHordeRecord(HordeFront.Surround, 1, 2, 4));
        Assert.True(preferences.TrySetHordeRecord(HordeFront.East, 2, 1, 3));

        var loaded = JsonSerializer.Deserialize<DisplayPreferences>(JsonSerializer.Serialize(preferences))!;
        Assert.Equal(8, loaded.BestHordeWave(HordeFront.East, 1, 2));
        Assert.Equal(4, loaded.BestHordeWave(HordeFront.Surround, 1, 2));
        Assert.Equal(3, loaded.BestHordeWave(HordeFront.East, 2, 1));
        Assert.Equal(0, loaded.BestHordeWave(HordeFront.East, 3, 0));
    }

    [Fact]
    public void APlayerRevivesTheirTeammateByStayingNearbyInHorde()
    {
        var run = new Session(new MatchStart.Horde(2, 0, HordeFront.East));
        var down = run.Players[0];
        down.Health = 0;
        run.Players[1].Position = down.Position + new Vector2(32, 0);

        for (int i = 0; i < 80; i++)
            run.Update(.02f, new Controls[2]);

        Assert.Equal(60f, down.Health);
        Assert.Equal(0f, down.Revive);
    }

    [Fact]
    public void SwitchRaidOnlyAwardsAPointToRedAndRespectsCooldown()
    {
        var run = new Session(ResolveArena(4, DeathmatchMode.SwitchRaid, 6, [0, 0, 1, 1, 1, 1]));
        var blue = run.Players[0];
        var red = run.Players[2];
        blue.Position = red.Position = run.RaidSwitchPosition;
        var controls = new Controls[4];
        controls[0] = controls[2] = new Controls(default, default, false, 0, false, Interact: true);

        run.Update(.02f, controls);
        run.Update(.02f, controls);

        Assert.Equal(0, blue.Points);
        Assert.Equal(1, red.Points);
        Assert.True(run.RaidSwitchCooldown > 0);
    }

    [Fact]
    public void ArenaCompatibilityOnlyRestrictsSwitchRaid()
    {
        Assert.Equal(ArenaKind.DockingBay, ArenaRules.Normalize(ArenaKind.Foundry, DeathmatchMode.SwitchRaid));
        Assert.Equal(ArenaKind.CargoMaze, ArenaRules.Cycle(ArenaKind.DockingBay, -1, DeathmatchMode.SwitchRaid));
        Assert.Equal(ArenaKind.Foundry, ArenaRules.Normalize(ArenaKind.Foundry, DeathmatchMode.TeamDeathmatch));
    }

    [Fact]
    public void ArenaStartRejectsAnInvalidTeamAndSnapshotsAValidRoster()
    {
        Assert.Null(MatchStart.Arena.Resolve(2, DeathmatchMode.SwitchRaid, ArenaKind.Foundry, 8,
            [0, 1, 0, 1, 0, 1, 0, 1]));
        Assert.Null(MatchStart.Arena.Resolve(2, DeathmatchMode.Team, ArenaKind.DockingBay, 4, [0, 2, 1, 1]));
        int[] assignment = [0, 0, 1, 1, 1, 1, 1, 1];
        var start = ResolveArena(2, DeathmatchMode.SwitchRaid, 8, assignment, ArenaKind.Foundry);
        assignment[0] = 1;

        var run = new Session(start);
        Assert.Equal(ArenaKind.DockingBay, run.Level.Arena);
        Assert.Equal(2, run.Players.Count(fighter => !fighter.Bot));
        Assert.Equal(2, run.Players.Count(fighter => fighter.Team == 0));
        Assert.Equal(6, run.Players.Count(fighter => fighter.Team == 1));
    }

    [Fact]
    public void SparePadReplacesOnlyTheMissingHumanSlot()
    {
        List<int> devices = [-1, 1, 2];
        bool Connected(int pad) => pad is 0 or 2;

        Assert.Equal(1, ControllerSlots.FirstMissing(devices, Connected));
        Assert.False(ControllerSlots.TryTakeOver(devices, 2, Connected));
        Assert.False(ControllerSlots.TryTakeOver(devices, 3, Connected));
        Assert.True(ControllerSlots.TryTakeOver(devices, 0, Connected));
        Assert.Equal(new[] { -1, 0, 2 }, devices);
        Assert.Equal(-1, ControllerSlots.FirstMissing(devices, Connected));
    }

    [Theory]
    [InlineData(120f, false)]
    [InlineData(28f, true)]
    public void GrenadesRespectShieldHeightAndKeepTheFuse(float altitude, bool hitsShield)
    {
        var run = new Session(ResolveArena(2, DeathmatchMode.FragLimit, 2, []));
        var shooter = run.Players[0];
        var defender = run.Players[1];
        defender.Position = new Vector2(630, 400);
        defender.Aim = Vector2.UnitX;
        defender.Shield = ShieldKind.Directional;
        defender.ShieldHealth = 100;
        defender.ShieldTime = 3;
        var shot = new Shot(shooter, WeaponKind.Grenade, defender.Position + new Vector2(27, 0), -Vector2.UnitX, 1, 1, 0)
        {
            Fresh = false,
            Altitude = altitude,
            VerticalVelocity = 0
        };
        run.Shots.Add(shot);
        float life = shot.Life;

        run.Update(.025f, new Controls[2]);

        Assert.Contains(shot, run.Shots);
        Assert.Equal(life - .025f, shot.Life, 4);
        Assert.Equal(hitsShield, shot.Grounded);
        Assert.Equal(hitsShield, defender.ShieldFlash > 0);
    }

    [Fact]
    public void DeflectedGrenadeKeepsItsFuseAndNewOwner()
    {
        var run = new Session(ResolveArena(2, DeathmatchMode.FragLimit, 2, []));
        var shooter = run.Players[0];
        var defender = run.Players[1];
        defender.Position = new Vector2(630, 400);
        defender.Aim = Vector2.UnitX;
        defender.Shield = ShieldKind.Reflector;
        defender.ShieldHealth = 100;
        defender.ShieldTime = 3;
        var shot = new Shot(shooter, WeaponKind.Grenade, defender.Position + new Vector2(37, 0), -Vector2.UnitX, 1, 1, 0)
            { Fresh = false, Altitude = 35, VerticalVelocity = 10 };
        run.Shots.Add(shot);
        float life = shot.Life;

        run.Update(.025f, new Controls[2]);

        Assert.Contains(shot, run.Shots);
        Assert.Same(defender, shot.Owner);
        Assert.True(shot.Velocity.X > 0);
        Assert.False(shot.Grounded);
        Assert.Equal(life - .025f, shot.Life, 4);
    }

    [Fact]
    public void ATriggeredExplosiveBarrelCanHurtTheOpposingTeamButNotItsOwn()
    {
        var run = new Session(ResolveArena(4, DeathmatchMode.Team, 4, [0, 0, 1, 1]));
        var barrel = run.Level.Barrels.First(barrel => barrel.Kind == BarrelKind.Explosive);
        barrel.Health = 1;
        var attacker = run.Players[0];
        var ally = run.Players[1];
        var opponent = run.Players[2];
        ally.Position = barrel.Position + new Vector2(70, 0);
        opponent.Position = barrel.Position + new Vector2(-60, 0);
        run.Shots.Add(new Shot(attacker, WeaponKind.Pulse, barrel.Position + new Vector2(0, 28), -Vector2.UnitY, 1, 1, 0)
            { Fresh = false });

        run.Update(.02f, new Controls[4]);

        Assert.False(barrel.Active);
        Assert.Equal(100, ally.Health);
        Assert.True(opponent.Health < 100);
    }

    [Fact]
    public void IgnitedGasIsAThreatToBothSidesInHorde()
    {
        var run = new Session(new MatchStart.Horde(1, 0, HordeFront.East));
        var player = run.Players[0];
        player.Position = new Vector2(680, 403);
        var alien = new Alien(AlienKind.Drone, new Vector2(780, 403), 48);
        run.Aliens.Add(alien);
        Vector2 center = new(730, 403);
        var gas = new HazardField(HazardFieldKind.Gas, center, 130, 5);
        run.HazardFields.Add(gas);
        run.Shots.Add(new Shot(player, WeaponKind.Flame, center, Vector2.UnitX, 1, 1, 0) { Fresh = false });

        run.Update(.02f, new Controls[1]);

        Assert.True(gas.Ignited);
        Assert.True(player.Health < 100);
        Assert.True(alien.Health < 48);
    }

    private static MatchStart.Arena ResolveArena(int humans, DeathmatchMode rules, int fighters,
        int[] teams, ArenaKind map = ArenaKind.DockingBay) =>
        Assert.IsType<MatchStart.Arena>(MatchStart.Arena.Resolve(humans, rules, map, fighters, teams));
}
