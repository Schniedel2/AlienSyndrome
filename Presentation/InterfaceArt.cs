using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static VoidRelay.WorldArt;

namespace VoidRelay;

internal sealed class InterfaceArt(Canvas g)
{
    private static readonly Color Faint = new(61, 90, 110);
    private static readonly Color Panel = new(11, 20, 33);
    private static readonly Color PanelLight = new(15, 32, 45);
    private static readonly Color Gold = new(255, 198, 93);
    public static readonly Rectangle CoopCard = new(74, 402, 416, 80);
    public static readonly Rectangle ArenaCard = new(74, 496, 416, 80);
    public static readonly Rectangle StartButton = new(74, 695, 416, 59);
    public static Rectangle ModalRow(int index) => new(449, 383 + index * 62, 542, 49);

    public void Lobby(Mode mode, IReadOnlyList<int> devices, DeathmatchMode arenaMode, int arenaPlayers,
        double time, bool muted)
    {
        g.Batch.Begin(samplerState: SamplerState.PointClamp);
        Grid();
        g.Box(new Rectangle(44, 44, 1352, 722), Panel);
        g.Frame(new Rectangle(44, 44, 1352, 722), new Color(38, 61, 78), 2);
        g.Box(new Rectangle(45, 45, 9, 88), Neon);
        g.Box(new Rectangle(45, 752, 9, 13), Neon);
        g.Text("VOID RELAY   /   LOCAL PLAY", 74, 75, 2, Neon);
        g.Text("VOID", 68, 126, 15, Paper);
        g.Text("RELAY", 68, 246, 15, Neon);
        g.Box(new Rectangle(76, 368, 414, 2), Faint);

        Card(CoopCard, "KOOP-MISSION", "ALIENWELLEN / 1-4 SPIELER", mode == Mode.Coop, "01");
        int configuredPlayers = Math.Max(devices.Count, DeathmatchRules.NormalizePlayers(arenaMode, arenaPlayers));
        Card(ArenaCard, "DEATHMATCH", $"{DeathmatchRules.Name(arenaMode)} / {configuredPlayers} KAEMPFER",
            mode == Mode.Arena, "02");
        g.Text(mode == Mode.Arena
            ? $"TEILNEHMER  {devices.Count} EINGABEN + {Math.Max(0, configuredPlayers - devices.Count)} BOTS"
            : "LOKALE EINGABEGERAETE", 74, 600, 2, Muted);
        for (int i = 0; i < 4; i++)
        {
            int x = 74 + i * 106;
            bool active = i < devices.Count;
            g.Box(new Rectangle(x, 629, 98, 37), active ? PanelLight : Ink);
            g.Frame(new Rectangle(x, 629, 98, 37), active ? Neon * .63f : Faint, 1);
            string tag = active ? devices[i] == Input.KeyboardDevice ? "TASTATUR" : $"PAD {devices[i] + 1}" : "-";
            g.CenterText(tag, x + 49, 643, 1, active ? Neon : Muted);
        }
        g.Box(StartButton, Neon);
        g.Text("STARTEN", 93, 714, 3, Ink);
        g.Text("ENTER / START", 320, 718, 2, Ink);

        Poster((float)time);
        g.Box(new Rectangle(539, 680, 803, 1), Faint);
        g.Text("PAD A: BEITRETEN   B: VERLASSEN   /   LEERTASTE: TASTATUR", 559, 705, 2, Paper);
        g.Text(mode == Mode.Arena
            ? $"OBEN/UNTEN: SPIELMODUS   LINKS/RECHTS: REGEL   PGUP/DN ODER LB/RB: ANZAHL   F/X: TON"
            : $"OBEN/UNTEN: SPIELMODUS   /   F ODER X: TON {(muted ? "AUS" : "AN")}", 559, 733, 1, Muted);
        g.Batch.End();

        g.Batch.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp);
        g.Halo(new Vector2(933, 346), 570, new Color(68, 221, 255), .27f);
        g.Halo(new Vector2(980, 390), 220, Alert, .27f);
        g.Halo(new Vector2(933, 346), 105, Neon, .6f);
        g.Batch.End();
    }

    private void Grid()
    {
        g.Box(new Rectangle(0, 0, Camera.Width, Camera.Height), Ink);
        for (int x = 16; x < Camera.Width; x += 44)
        for (int y = 11; y < Camera.Height; y += 44)
            g.Box(new Rectangle(x, y, 2, 2), new Color(27, 50, 68));
    }

    private void Card(Rectangle bounds, string name, string subtitle, bool selected, string index)
    {
        Color accent = selected ? Neon : Faint;
        g.Box(bounds, selected ? new Color(14, 45, 55) : Ink);
        g.Frame(bounds, accent * .85f, selected ? 2 : 1);
        if (selected)
            g.Box(new Rectangle(bounds.Left, bounds.Top, 5, bounds.Height), Neon);
        g.Text(index, bounds.X + 18, bounds.Y + 20, 2, selected ? Neon : Muted);
        g.Text(name, bounds.X + 60, bounds.Y + 16, 3, Paper);
        g.Text(subtitle, bounds.X + 60, bounds.Y + 51, 1, selected ? Neon : Muted);
        if (selected)
            g.Text(">", bounds.Right - 32, bounds.Y + 31, 2, Neon);
    }

    private void Poster(float time)
    {
        var plate = new Rectangle(539, 67, 803, 583);
        g.Box(plate, new Color(7, 14, 26));
        g.Frame(plate, new Color(38, 72, 90), 2);
        for (int y = plate.Y + 22; y < plate.Bottom - 12; y += 12)
            g.Box(new Rectangle(plate.X + 2, y, plate.Width - 4, 1), new Color(13, 28, 42));
        g.Text("TELEMETRIE / BRUTKERN", 559, 89, 2, Muted);
        g.Text("SIGNAL LIVE", 1188, 89, 2, Neon);
        g.Text("WARDEN", 559, 581, 5, Paper);
        g.Text("BIO-SIGNATUR ERKANNT", 1073, 614, 2, Alert);
        var center = new Vector2(933, 346);
        var drift = MathF.Sin(time * .83f) * .04f;
        g.Polygon(center, 222, 8, MathHelper.Pi / 8, 1, Faint);
        g.Polygon(center, 207, 8, MathHelper.Pi / 8, 2, Neon * .36f);
        g.Polygon(center, 181, 8, time * .13f, 1, Neon * .44f);
        g.Polygon(center, 159, 6, MathHelper.PiOver2, 3, Faint);
        for (int i = 0; i < 40; i++)
        {
            float angle = i * MathHelper.TwoPi / 40 + time * .05f;
            Vector2 direction = Geometry.Direction(angle);
            g.Line(center + direction * 193, center + direction * (i % 5 == 0 ? 205 : 198), 2, Neon * .6f);
        }
        for (int i = 0; i < 6; i++)
        {
            float angle = i * MathHelper.TwoPi / 6 + MathHelper.Pi / 6 + drift;
            Vector2 arm = Geometry.Direction(angle);
            Vector2 side = new(-arm.Y, arm.X);
            Vector2 root = center + arm * 70;
            Vector2 elbow = center + arm * 124 + side * 30;
            Vector2 tip = center + arm * 171;
            g.Line(root, elbow, 35, new Color(19, 46, 61));
            g.Line(elbow, tip, 19, new Color(26, 68, 81));
            g.Line(root, elbow, 4, Neon * .94f);
            g.Line(elbow, tip, 2, Neon * .71f);
            g.Polygon(elbow, 17, 4, angle, 2, Alert * .82f);
            g.Diamond(tip, 9, Alert, angle);
        }
        g.Disc(center, 186, new Color(7, 14, 26));
        g.Polygon(center, 88, 6, MathHelper.PiOver2 + drift, 4, Neon);
        g.Polygon(center, 71, 6, MathHelper.PiOver2 + drift, 2, Faint);
        g.Diamond(center, 39 + MathF.Sin(time * 1.8f) * 6, Alert);
        g.Diamond(center, 24, new Color(255, 156, 186));
        g.Diamond(center, 11, Paper);
        g.Line(new Vector2(557, 332), new Vector2(681, 332), 2, Neon * .38f);
        g.Line(new Vector2(1185, 361), new Vector2(1323, 361), 2, Neon * .38f);
    }

    public void Hud(Session run, Vector2? reticle)
    {
        g.Batch.Begin(samplerState: SamplerState.PointClamp);
        bool coop = run.Level.Mode == Mode.Coop;
        g.Box(new Rectangle(0, 0, Camera.Width, Camera.HudBottom), Ink * .96f);
        g.Box(new Rectangle(0, Camera.HudBottom - 1, Camera.Width, 2), Neon * .65f);
        g.Text(coop ? $"KOOP / 0{run.Sector + 1}" : $"DEATHMATCH / {run.Players.Count:00}", 34, 24, 2, Neon);
        string arenaTitle = run.ArenaMode switch
        {
            DeathmatchMode.TimeLimit => "ZEITLIMIT",
            DeathmatchMode.Elimination => "LETZTER UEBERLEBT",
            DeathmatchMode.Team => "TEAMKAMPF",
            _ => "FRAG-LIMIT"
        };
        g.Text(coop ? Level.Zones[run.Sector].Name : arenaTitle, 34, 53, 3, Paper);
        string objective = !coop ? run.ArenaMode switch
            {
                DeathmatchMode.TimeLimit => $"RESTZEIT {TimeText(run.RoundTimeRemaining)}",
                DeathmatchMode.Elimination => "KEIN RESPAWN",
                DeathmatchMode.Team => $"ZIEL / {DeathmatchRules.ScoreLimit(run.ArenaMode)} TEAM-FRAGS",
                _ => $"ZIEL / {DeathmatchRules.ScoreLimit(run.ArenaMode)} FRAGS"
            } : run.SectorCleared ? "SEKTOR GESICHERT" :
            run.Started ? $"WELLE {run.Wave}/{run.WaveCount}   KONTAKTE {run.Aliens.Count + run.Arrivals.Count}" : "SEKTOR BETRETEN";
        g.Text(objective, 34, 87, 1, Muted);

        if (run.Players.Count <= 4)
        {
            const int cardWidth = 248;
            const int startX = 364;
            foreach (var player in run.Players)
            {
                int x = startX + player.Slot * (cardWidth + 12);
                Color color = player.Color;
                g.Box(new Rectangle(x, 18, cardWidth, 83), Panel);
                g.Box(new Rectangle(x, 18, 3, 83), color);
                g.Text(PlayerLabel(player, run.ArenaMode), x + 12, 27, 2, color);
                string status = player.Alive ? $"{(int)MathF.Ceiling(player.Health)} HP" :
                    coop ? "SOS" : run.ArenaMode == DeathmatchMode.Elimination ? "ELIMINIERT" :
                    $"RESPAWN {Math.Max(1, (int)MathF.Ceiling(player.Respawn))}";
                g.Text(status, x + cardWidth - 12 - Canvas.TextWidth(status, 1), 29, 1, player.Alive ? Paper : Alert);
                g.Box(new Rectangle(x + 12, 51, cardWidth - 24, 5), Faint * .49f);
                if (player.Alive)
                    g.Box(new Rectangle(x + 12, 51, (int)((cardWidth - 24) * player.Health / 100), 5), color);
                var weapon = Weapons.Get(player.Weapon);
                g.Text($"{weapon.Name}  {Weapons.Tier(player.UpgradeLevel(player.Weapon))}", x + 12, 70, 1, weapon.Color);
                if (!coop)
                {
                    string points = $"{player.Points:00}";
                    g.Text(points, x + cardWidth - 12 - Canvas.TextWidth(points, 2), 68, 2, Paper);
                }
            }
        }
        else
        {
            foreach (var player in run.Players)
            {
                int column = player.Slot % 4;
                int row = player.Slot / 4;
                int x = 364 + column * 256;
                int y = 12 + row * 45;
                Color color = player.Color;
                g.Box(new Rectangle(x, y, 250, 40), Panel);
                g.Box(new Rectangle(x, y, 3, 40), color);
                g.Text(PlayerLabel(player, run.ArenaMode), x + 9, y + 4, 1, color);
                string status = player.Alive ? $"{(int)MathF.Ceiling(player.Health)} HP" :
                    run.ArenaMode == DeathmatchMode.Elimination ? "ELIMINIERT" :
                    $"R {Math.Max(1, (int)MathF.Ceiling(player.Respawn))}";
                g.Text(status, x + 250 - 9 - Canvas.TextWidth(status, 1), y + 4, 1,
                    player.Alive ? Paper : Alert);
                g.Box(new Rectangle(x + 9, y + 18, 232, 4), Faint * .49f);
                if (player.Alive)
                    g.Box(new Rectangle(x + 9, y + 18, (int)(232 * player.Health / 100), 4), color);
                var weapon = Weapons.Get(player.Weapon);
                g.Text(weapon.Name, x + 9, y + 26, 1, weapon.Color);
                string score = $"{player.Points:00}";
                g.Text(score, x + 250 - 9 - Canvas.TextWidth(score, 1), y + 26, 1, Paper);
            }
        }

        g.Box(new Rectangle(0, Camera.FooterTop, Camera.Width, Camera.Height - Camera.FooterTop), Ink * .96f);
        g.Box(new Rectangle(0, Camera.FooterTop, Camera.Width, 1), Faint);
        if (coop)
        {
            g.Text(run.Camera.AtLimit ? "TEAM ZU WEIT AUSEINANDER" : $"ZOOM {run.Camera.Zoom * 100:0}%  /  LB ODER E: RAUS",
                34, 786, 2, run.Camera.AtLimit ? Gold : Muted);
            g.Text($"ALIENS {run.Eliminations:00}", 1200, 786, 2, Neon);
        }
        else
        {
            string footer = run.ArenaMode == DeathmatchMode.Team
                ? $"TEAM A {TeamScore(run, 0):00}   /   TEAM B {TeamScore(run, 1):00}   /   ZIEL {DeathmatchRules.ScoreLimit(run.ArenaMode)}"
                : run.ArenaMode == DeathmatchMode.TimeLimit ? "MEISTE FRAGS BEI ZEITABLAUF GEWINNT" :
                run.ArenaMode == DeathmatchMode.Elimination ? "LETZTER UEBERLEBENDER GEWINNT" :
                "SCORE PRO ABSCHUSS   /   WAFFEN SPAWNEN NACH";
            g.Text(footer, 34, 786, 2, Muted);
            g.Text("ESC / START: PAUSE", 1190, 786, 2, Neon);
        }
        if (run.MessageTime > 0)
            Banner(run.Message, 140, run.Sector == 3 ? Alert : Neon);
        if (run.Boss is { Alive: true } boss)
        {
            g.Box(new Rectangle(401, 719, 638, 38), Ink * .96f);
            g.Text(boss.Name, 415, 732, 2, boss.Color);
            g.Box(new Rectangle(516, 733, 497, 8), Faint);
            g.Box(new Rectangle(516, 733, (int)(497 * boss.Health / boss.MaxHealth), 8), boss.Color);
        }
        if (reticle is Vector2 aim && aim.X >= 5 && aim.X < Camera.Width - 5 && aim.Y > 119 && aim.Y < 768)
        {
            g.Polygon(aim, 8, 4, MathHelper.PiOver4, 1.5f, Paper);
            g.Disc(aim, 3, Neon);
        }
        g.Batch.End();
    }

    private void Banner(string message, int y, Color color)
    {
        int width = Canvas.TextWidth(message, 2) + 36;
        g.Box(new Rectangle((Camera.Width - width) / 2, y - 9, width, 32), Ink * .93f);
        g.Box(new Rectangle((Camera.Width - width) / 2, y - 9, 3, 32), color);
        g.CenterText(message, Camera.Width / 2, y, 2, color);
    }

    private static string PlayerLabel(Fighter player, DeathmatchMode mode) => mode == DeathmatchMode.Team
        ? $"{player.Name} / T{player.Team + 1}" : player.Name;

    private static int TeamScore(Session run, int team) =>
        run.Players.Where(player => player.Team == team).Sum(player => player.Points);

    private static string TimeText(float seconds)
    {
        int total = Math.Max(0, (int)MathF.Ceiling(seconds));
        return $"{total / 60:00}:{total % 60:00}";
    }

    public void Overlay(Session run, bool paused, int selected, bool muted, bool disconnected)
    {
        g.Batch.Begin(samplerState: SamplerState.PointClamp);
        g.Box(new Rectangle(0, 0, Camera.Width, Camera.Height), Ink * .79f);
        var rect = new Rectangle(419, 215, 602, 378);
        g.Box(rect, Panel);
        g.Frame(rect, Faint, 2);
        g.Box(new Rectangle(rect.X, rect.Y, 6, rect.Height), Neon);
        string title = paused ? "PAUSE" : run.Result switch
        {
            Result.Cleared => "MISSION ERFUELLT",
            Result.ArenaWinner => run.ArenaMode == DeathmatchMode.Team
                ? $"TEAM {run.WinningTeam + 1} GEWINNT" : $"{run.Winner!.Name} GEWINNT",
            Result.ArenaTie => "UNENTSCHIEDEN",
            _ => "TEAM GEFALLEN"
        };
        g.CenterText(title, Camera.Width / 2, 259, 5, Paper);
        string info = paused ? disconnected ? "CONTROLLER WIEDER VERBINDEN" :
                $"F ODER X: TON {(muted ? "AUS" : "AN")}" : run.Result == Result.Cleared ? "BRUTKERN GESICHERT" :
                run.Result == Result.ArenaWinner ? run.ArenaMode == DeathmatchMode.Team
                    ? $"TEAM-SCORE {TeamScore(run, run.WinningTeam)}" : $"{run.Winner!.Points} ABSCHUESSE" :
                run.Result == Result.ArenaTie ? "MEHRERE SPIELER SIND GLEICH AUF" :
                "KEIN SPIELER KANN WIEDERBELEBEN";
        g.CenterText(info, Camera.Width / 2, 323, 2, disconnected ? Gold : Muted);
        string[] items = paused ? ["WEITERSPIELEN", "NEU STARTEN", "ZUR LOBBY"] : ["ERNEUT SPIELEN", "ZUR LOBBY"];
        for (int i = 0; i < items.Length; i++)
        {
            var button = ModalRow(i);
            g.Box(button, i == selected ? PanelLight : Ink);
            g.Frame(button, i == selected ? Neon : Faint);
            g.Text(items[i], button.X + 17, button.Y + 17, 2, i == selected ? Neon : Paper);
            if (i == selected)
                g.Text("ENTER / A", button.Right - 124, button.Y + 17, 2, Neon);
        }
        g.Batch.End();
    }
}
