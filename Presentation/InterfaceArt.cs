using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static VoidRelay.WorldArt;

namespace VoidRelay;

internal enum SettingsRow { Resolution, Fullscreen, PlayerNames, CameraAngle, MusicVolume, BossShotGuides, Apply, Back }

internal sealed class InterfaceArt(Canvas g)
{
    private readonly float[] teamCardX = Enumerable.Repeat(float.NaN, DeathmatchRules.MaxPlayers).ToArray();
    private static readonly Color Faint = new(61, 90, 110);
    private static readonly Color Panel = new(11, 20, 33);
    private static readonly Color PanelLight = new(15, 32, 45);
    private static readonly Color Gold = new(255, 198, 93);
    public const int LobbyItemCount = 7;
    public static Rectangle LobbyMenuItem(int index) => new(64, 252 + index * 53, 496, 46);
    public static readonly Rectangle DeathmatchStartButton = new(750, 610, 278, 58);
    public static readonly Rectangle DeathmatchBackButton = new(454, 610, 278, 58);
    public static readonly Rectangle CoopMissionPrevious = new(352, 338, 64, 86);
    public static readonly Rectangle CoopMissionNext = new(1024, 338, 64, 86);
    public static readonly Rectangle CoopBackButton = new(444, 612, 258, 58);
    public static readonly Rectangle CoopStartButton = new(722, 612, 300, 58);
    public static readonly Rectangle DeathmatchTeamButton = new(350, 452, 740, 56);
    public static readonly Rectangle TeamConfirmButton = new(750, 610, 278, 58);
    public static readonly Rectangle TeamBackButton = new(454, 610, 278, 58);
    public static Rectangle TeamCard(int slot, int team) =>
        new(team == 0 ? 390 : 785, 195 + slot * 48, 265, 42);
    public static Rectangle ModalRow(int index) => new(449, 383 + index * 62, 542, 49);
    public static Rectangle DisplayOptionRow(SettingsRow row) => new(270, 192 + (int)row * 58, 900, 52);
    public static Rectangle DeathmatchOptionRow(int index) => new(350, 198 + index * 82, 740, 66);
    public static Rectangle HordeMenuRow(int index) => index switch
    {
        2 => DeathmatchStartButton,
        3 => DeathmatchBackButton,
        _ => DeathmatchOptionRow(index)
    };
    public static Rectangle PlayerNameRow(int index) => new(310, 226 + index * 76, 820, 58);
    public static Rectangle NameKey(int index) => new(180 + index % 8 * 134, 270 + index / 8 * 66, 126, 58);

    public void Lobby(Mode mode, IReadOnlyList<int> devices, DeathmatchMode arenaMode, int arenaPlayers,
        ArenaKind arena, int selectedMenu, int hordeBots, double time)
    {
        g.Batch.Begin(samplerState: SamplerState.LinearClamp);
        g.Box(new Rectangle(0, 0, Camera.Width, Camera.Height), Ink);
        g.SpriteFile("UI/TitleScreen.png", new Vector2(Camera.Width / 2f, Camera.Height / 2f),
            new Vector2(Camera.Width, Camera.Height), 0, Color.White);
        g.Box(new Rectangle(0, 0, Camera.Width, Camera.Height), new Color(4, 10, 21, 86));
        for (int x = 0; x < 640; x += 8)
            g.Box(new Rectangle(x, 0, 8, Camera.Height), new Color(5, 10, 20, Math.Clamp(238 - x / 3, 80, 238)));
        g.Box(new Rectangle(42, 34, 548, 742), new Color(5, 11, 22, 185));
        g.Box(new Rectangle(42, 34, 4, 742), Neon);
        g.Text("VOID", 76, 66, 8, Paper);
        g.Text("RELAY", 76, 132, 7, Neon);
        g.Text("LOCAL CO-OP  /  ARENA COMBAT", 82, 202, 1, Muted);
        g.Box(new Rectangle(82, 238, 470, 1), Faint);

        string[] labels = ["SPRACHE", "KOOP-MISSION", "DEATHMATCH", "HORDE", "EINSTELLUNGEN", "ANLEITUNG", "SPIEL BEENDEN"];
        string[] details = ["DEUTSCH / ENGLISH", "Kampagne und Einzelbereiche", "Arenen, Modi und Teams", "Gemeinsam gegen Alienwellen",
            "Aufloesung und Spielernamen", "HUD, Steuerung, Waffen und Schilde", "Void Relay schliessen"];
        for (int i = 0; i < labels.Length; i++)
        {
            Rectangle row = LobbyMenuItem(i);
            bool selected = i == selectedMenu;
            Color accent = i switch { 1 => Neon, 2 => Alert, 3 => Gold, _ => new Color(88, 194, 214) };
            g.Box(row, selected ? new Color(13, 37, 54, 232) : new Color(4, 10, 19, 170));
            g.Frame(row, selected ? accent : new Color(53, 78, 96, 188), selected ? 2 : 1);
            if (selected)
            {
                g.Box(new Rectangle(row.X, row.Y, 5, row.Height), accent);
                g.Halo(new Vector2(row.X + 5, row.Center.Y), 82, accent, .18f);
            }
            g.Text($"{i + 1:00}", row.X + 17, row.Y + 12, 2, selected ? accent : Muted);
            g.Text(labels[i], row.X + 62, row.Y + 6, 2, selected ? Paper : Muted);
            g.Text(details[i], row.X + 62, row.Y + 29, 1, selected ? accent : Faint);
            if (i == 0)
            {
                int atlasX = g.Language == GameLanguage.German ? 322 : 354;
                const int scale = 4;
                g.SpriteFileRegion("UI/LanguageFlags.png",
                    new Rectangle(atlasX * scale, 7 * scale, 28 * scale, 18 * scale),
                    new Rectangle(row.Right - 54, row.Y + 15, 28, 18), Color.White);
            }
            if (selected)
                g.Text(">", row.Right - 30, row.Y + 21, 2, accent);
        }

        int configuredPlayers = DeathmatchRules.FighterCount(arenaMode, arenaPlayers, devices.Count);
        int bots = mode == Mode.Arena ? Math.Max(0, configuredPlayers - devices.Count) :
            mode == Mode.Horde ? HordeLayout.BotCount(hordeBots, devices.Count) : 0;
        string playerSummary = $"{devices.Count} LOKALE SPIELER  +  {bots} BOTS";
        g.Box(new Rectangle(64, 645, 496, 74), new Color(4, 10, 19, 210));
        g.Frame(new Rectangle(64, 645, 496, 74), Faint);
        g.Text("SPIELER", 82, 658, 1, Neon);
        g.Text(playerSummary, 192, 658, 1, Paper);
        string[] devicesText = devices.Select(device => device == Input.KeyboardDevice ? "TASTATUR" : $"PAD {device + 1}").ToArray();
        g.Text(devicesText.Length == 0 ? "PAD A / LEERTASTE ZUM BEITRETEN" : string.Join("  /  ", devicesText),
            82, 687, 1, Muted);
        g.Text("PFEILE: MENUE   A / ENTER: AUSWAEHLEN   START: SPIEL STARTEN", 64, 746, 1, Paper);
        g.Batch.End();

        g.Batch.Begin(blendState: BlendState.Additive, samplerState: SamplerState.LinearClamp);
        g.Halo(new Vector2(1087, 344), 360, new Color(68, 221, 255), .22f);
        g.Halo(new Vector2(1011, 268), 128, Alert, .19f);
        for (int i = 0; i < 9; i++)
        {
            float phase = (float)time * (.23f + i * .013f) + i * 1.91f;
            Vector2 at = new(1050 + MathF.Sin(phase) * 190, 245 + (i * 61 % 390) + MathF.Cos(phase * 1.3f) * 12);
            Color tint = i % 3 == 0 ? Alert : Neon;
            g.Sprite("Glitter", i + (int)(time * 1.4f), at, new Vector2(10 + i % 3 * 3), phase, tint * .42f);
            g.Halo(at, 30 + i % 4 * 8, tint, .18f);
        }
        g.Batch.End();
    }

    public void HordeSettings(IReadOnlyList<int> devices, int bots, HordeFront front, int selected, int record)
    {
        g.Batch.Begin(samplerState: SamplerState.LinearClamp);
        Grid();
        Rectangle panel = new(302, 70, 836, 666);
        g.Box(panel, Panel);
        g.Frame(panel, Faint, 2);
        g.Box(new Rectangle(panel.X, panel.Y, 6, panel.Height), Gold);
        g.Text("HORDE", 350, 104, 4, Paper);
        g.Text(HordeLayout.Title, 350, 158, 2, Gold);
        DeathmatchOption(HordeMenuRow(0), "ANGRIFFSRICHTUNG", front == HordeFront.East ? "NUR VON OSTEN" : "AUS ALLEN RICHTUNGEN", selected == 0);
        DeathmatchOption(HordeMenuRow(1), "KI-TEAMKAMERADEN", bots.ToString(), selected == 1);

        g.Text($"{devices.Count} LOKALE SPIELER  +  {bots} BOTS", 350, 399, 2, Neon);
        string[] slots = devices.Select(device => device == Input.KeyboardDevice ? "TASTATUR" : $"PAD {device + 1}").ToArray();
        g.Text(slots.Length > 0 ? string.Join("  /  ", slots) : "PAD A / LEERTASTE ZUM BEITRETEN", 350, 439, 1, Paper);
        g.Text(HordeRecordLabel(record), 350, 470, 1, Gold);
        g.Text("VERTEIDIGT DAS DECK. JEDE DRITTE WELLE BRINGT EINEN BOSS.", 350, 501, 1, Muted);
        g.Text("ZWISCHEN DEN WELLEN LIEGT NACHSCHUB IN DER MITTE.", 350, 532, 1, Muted);

        Rectangle start = HordeMenuRow(2), back = HordeMenuRow(3);
        g.Box(back, PanelLight);
        g.Frame(back, selected == 3 ? Gold : Faint, selected == 3 ? 2 : 1);
        g.CenterText("ZURUECK", back.Center.X, back.Y + 20, 2, Paper);
        g.Box(start, selected == 2 ? Gold : Neon);
        g.CenterText("HORDE STARTEN", start.Center.X, start.Y + 20, 2, Ink);
        g.Text("PFEILE / STEUERKREUZ   ·   ENTER / A   ·   START: SPIEL STARTEN", 350, 699, 1, Muted);
        g.Batch.End();
    }

    private static string HordeRecordLabel(int waves, bool improved = false) => waves == 0 ? "NOCH KEIN REKORD" :
        $"{(improved ? "NEUER REKORD" : "REKORD")} / {waves} {(waves == 1 ? "WELLE" : "WELLEN")}";

    public void Guide(int page)
    {
        g.Batch.Begin(samplerState: SamplerState.LinearClamp);
        Grid();
        Rectangle panel = new(150, 73, 1140, 666);
        g.Box(panel, Panel);
        g.Frame(panel, new Color(38, 61, 78), 2);
        g.Box(new Rectangle(panel.X, panel.Y, 7, panel.Height), Neon);
        page = Math.Clamp(page, 0, 2);
        string title = page switch { 0 => "KURZANLEITUNG", 1 => "WAFFEN", _ => "SCHILDE" };
        g.Text(title, panel.X + 38, panel.Y + 25, 4, Paper);
        g.Text($"{page + 1} / 3", panel.Right - 100, panel.Y + 39, 2, Neon);
        if (page == 0)
        {
            g.Text("SPIELER-HUD", panel.X + 42, 153, 2, Neon);
            g.Text("OBEN LINKS  /  Mission oder Modus, Welle, Ziel und Timer.", panel.X + 42, 187, 1, Paper);
            g.Text("SPIELERKARTE  /  Name, HP, Waffe, Upgradestufe und aktiver Schild.", panel.X + 42, 212, 1, Paper);
            g.Text("SCHILD  /  Pickups aktivieren sofort; aktiver Schild blockiert neue.", panel.X + 42, 237, 1, Paper);
            g.Text("TEAMMODUS  /  Team-Punktzahlen stehen oben im Bildschirm.", panel.X + 42, 262, 1, Paper);
            g.Text("UNTEN  /  Koop: Zoom und Alienzahl. Deathmatch: Modusziel oder Punktestand.", panel.X + 42, 287, 1, Paper);
            g.Text("SPIELER FINDEN  /  H oder Gamepad-Y sendet einen kurzen Ping in deiner Spielerfarbe.",
                panel.X + 42, 312, 1, new Color(93, 235, 255));

            g.Box(new Rectangle(panel.X + 38, 351, panel.Width - 76, 1), Faint);
            g.Text("STEUERUNG IM SPIEL", panel.X + 42, 371, 2, Neon);
            g.Text("AKTION", panel.X + 42, 407, 1, Muted);
            g.Text("TASTATUR / MAUS", panel.X + 280, 407, 1, Muted);
            g.Text("GAMEPAD", panel.X + 720, 407, 1, Muted);
            string[,] rows =
            {
                { "Laufen", "W A S D", "Linker Stick" },
                { "Zielen", "Maus", "Rechter Stick" },
                { "Schießen", "Linke Maustaste / linke Strg", "RT / RB" },
                { "Spieler-Ping", "H", "Y" },
                { "Schalter im Schaltersturm", "E", "A" },
                { "Kamera-Zoom (Koop)", "E / Q", "LB / LT" },
                { "Pause / fortsetzen", "Esc / P", "Start" }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                int y = 434 + i * 28;
                g.Text(rows[i, 0], panel.X + 42, y, 1, Paper);
                g.Text(rows[i, 1], panel.X + 280, y, 1, Muted);
                g.Text(rows[i, 2], panel.X + 720, y, 1, Muted);
            }
            g.Box(new Rectangle(panel.X + 38, 644, panel.Width - 76, 1), Faint);
            g.Text("Y in der Lobby oeffnet Anzeigeeinstellungen; im Spiel ist Y der Spieler-Ping.",
                panel.X + 42, 661, 1, new Color(93, 235, 255));
        }
        else if (page == 1)
        {
            g.Text("PICKUPS UND INDIVIDUELLE UPGRADES", panel.X + 42, 145, 1, Muted);
            int rowsPerColumn = (Weapons.All.Count + 1) / 2;
            int rowHeight = Math.Min(92, 472 / Math.Max(1, rowsPerColumn));
            int top = 164;
            for (int i = 0; i < Weapons.All.Count; i++)
            {
                WeaponKind kind = Weapons.All[i];
                Weapon weapon = Weapons.Get(kind);
                int column = i / rowsPerColumn;
                int row = i % rowsPerColumn;
                int x = panel.X + 32 + column * 540;
                int y = top + row * rowHeight;
                int width = 514;
                Rectangle card = new(x, y, width, rowHeight - 8);
                g.Box(card, Ink * .72f);
                g.Frame(card, Faint);
                DrawWeaponPickupIcon(new Vector2(x + 38, y + 35), kind, weapon.Color);
                g.Text(weapon.Name, x + 80, y + 8, 1, weapon.Color);
                DrawWrappedText(weapon.Description, x + 80, y + 27, width - 94, 1, Paper, 15, 2);
                g.Text($"UPGRADE / {Weapons.UpgradeEffect(kind)}", x + 80, y + rowHeight - 28, 1, Gold);
            }
            g.Box(new Rectangle(panel.X + 570, 157, 1, 474), Faint);
            g.Box(new Rectangle(panel.X + 38, 644, panel.Width - 76, 1), Faint);
            g.Text("JEDES PICKUP GIBT DIE WAFFE; UPGRADES WIRKEN AUF DIE AKTUELLE WAFFE.",
                panel.X + 42, 665, 1, Muted);
        }
        else
        {
            g.Text("AUTOMATISCHE AKTIVIERUNG BEIM AUFNEHMEN", panel.X + 42, 145, 1, Muted);
            const int cardWidth = 520;
            const int cardHeight = 208;
            for (int i = 0; i < Shields.All.Count; i++)
            {
                ShieldKind kind = Shields.All[i];
                ShieldInfo shield = Shields.Get(kind);
                int column = i % 2;
                int row = i / 2;
                int x = panel.X + 38 + column * 538;
                int y = 166 + row * 226;
                Rectangle card = new(x, y, cardWidth, cardHeight);
                g.Box(card, Ink * .72f);
                g.Frame(card, Faint);
                DrawShieldPickupIcon(new Vector2(x + 48, y + 62), kind, shield.Color);
                g.Text(shield.Name, x + 100, y + 25, 1, shield.Color);
                string capacity = Shields.HasHealth(kind)
                    ? $"{shield.Duration:0.0}s  /  {shield.MaxHealth:0} HP"
                    : $"{shield.Duration:0.0}s";
                g.Text(capacity, x + 100, y + 49, 1, Paper);
                DrawWrappedText(shield.Description, x + 100, y + 77, cardWidth - 122, 1, Muted, 17, 4);
            }
            g.Box(new Rectangle(panel.X + 38, 644, panel.Width - 76, 1), Faint);
            g.Text("EIN AKTIVER SCHILD VERHINDERT DIE AUFNAHME EINES WEITEREN SCHILDS.",
                panel.X + 42, 665, 1, Muted);
        }
        g.Text("LINKS/RECHTS: SEITE   A: WEITER   B: ZURUECK   START: SPIEL STARTEN",
            panel.X + 42, 696, 1, Paper);
        g.Batch.End();
    }

    private void DrawWrappedText(string text, int x, int y, int width, int scale, Color color,
        int lineHeight, int maxLines)
    {
        string line = "";
        int lines = 0;
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate = line.Length == 0 ? word : $"{line} {word}";
            if (g.TextWidth(candidate, scale) <= width)
            {
                line = candidate;
                continue;
            }
            if (line.Length > 0)
            {
                g.Text(line, x, y + lines * lineHeight, scale, color);
                lines++;
                if (lines >= maxLines)
                    return;
            }
            line = word;
        }
        if (line.Length > 0 && lines < maxLines)
            g.Text(line, x, y + lines * lineHeight, scale, color);
    }

    private void DrawWeaponPickupIcon(Vector2 center, WeaponKind kind, Color color)
    {
        g.Halo(center, 42, color, .2f);
        g.Polygon(center, 19, 4, 0, 1.2f, color * .43f);
        g.SpriteFile(WorldArt.WeaponSprite(kind), center, new Vector2(34, 28), MathHelper.PiOver2, Color.White);
    }

    private void DrawShieldPickupIcon(Vector2 center, ShieldKind kind, Color color)
    {
        g.Halo(center, 30, color, .16f);
        g.Polygon(center, 14, 6, 0, 1.5f, color * .82f);
        switch (kind)
        {
            case ShieldKind.Reflector:
                g.Ring(center, 10, color);
                g.Line(center - new Vector2(6, 0), center + new Vector2(6, 0), 2, color);
                break;
            case ShieldKind.RotatingRing:
                g.Ring(center, 11, color);
                break;
            case ShieldKind.Buffer:
                g.Box(new Rectangle((int)center.X - 6, (int)center.Y - 6, 12, 12), color * .9f);
                g.Line(center - new Vector2(4, 0), center + new Vector2(4, 0), 2, Paper);
                break;
            case ShieldKind.Directional:
                g.Line(center + new Vector2(-8, 5), center + new Vector2(0, -9), 2, color);
                g.Line(center + new Vector2(0, -9), center + new Vector2(8, 5), 2, color);
                break;
        }
    }

    public void CoopSettings(int mission)
    {
        g.Batch.Begin(samplerState: SamplerState.LinearClamp);
        Grid();
        Rectangle panel = new(270, 104, 900, 600);
        g.Box(panel, Panel);
        g.Frame(panel, new Color(38, 61, 78), 2);
        g.Box(new Rectangle(panel.X, panel.Y, 7, panel.Height), Neon);
        g.Text("KOOP-KAMPAGNE WAEHLEN", panel.X + 42, panel.Y + 31, 4, Paper);
        g.Text("KAMPAGNE WAEHLEN UND AM ERSTEN ABSCHNITT STARTEN", panel.X + 44, panel.Y + 80, 1, Muted);

        bool hubwerk = mission == CoopCampaigns.Hubwerk;
        bool shadow = mission == CoopCampaigns.ShadowProtocol;
        bool dunkelzone = mission == CoopCampaigns.Dunkelzone;
        bool core = mission == CoopCampaigns.Doppelkern;
        bool leviathan = mission == CoopCampaigns.Leviathan;
        string title = CoopCampaigns.Title(mission);
        Color accent = leviathan ? LeviathanLayout.Accent : core ? DoppelCoreLayout.Accent :
            dunkelzone ? DunkelzoneLayout.Accent : hubwerk ? HubwerkLayout.Accent :
            shadow ? ShadowProtocolLayout.Accent : Neon;
        g.Box(new Rectangle(428, 216, 584, 264), PanelLight);
        g.Frame(new Rectangle(428, 216, 584, 264), accent, 2);
        g.Polygon(new Vector2(720, 329), mission == CoopCampaigns.DockingRing ? 69 : 61,
            mission == CoopCampaigns.DockingRing ? 8 : 6, mission * .11f, 3, accent * .7f);
        g.Halo(new Vector2(720, 329), 137, accent, .2f);
        g.CenterText(title, 720, 411, 3, Paper);
        string detail = leviathan ? "3 BOSSWELLEN / RIESENBOSS / SCHWER" : core ? "BOSSDUO / GROSSE HALLE / WAFFENLAGER" :
            dunkelzone ? "DREI RELAIS / ALIENWELLEN / ANALOGER SYNTH-SOUND" :
            hubwerk ? "EIGENSTAENDIGE MISSION / SCHOTTS / TITAN" :
            shadow ? "VIER ABSCHNITTE / QUARANTAENE / REAKTOR / TITAN" :
            "VIER ABSCHNITTE / ALLE WELLEN UND BOSSE";
        g.CenterText(detail, 720, 449, 1, accent);

        g.Box(CoopMissionPrevious, PanelLight);
        g.Frame(CoopMissionPrevious, Faint);
        g.CenterText("<", CoopMissionPrevious.Center.X, CoopMissionPrevious.Center.Y - 9, 3, Neon);
        g.Box(CoopMissionNext, PanelLight);
        g.Frame(CoopMissionNext, Faint);
        g.CenterText(">", CoopMissionNext.Center.X, CoopMissionNext.Center.Y - 9, 3, Neon);
        for (int i = 0; i < CoopCampaigns.Count; i++)
        {
            int x = 720 + (2 * i - (CoopCampaigns.Count - 1)) * 23;
            g.Disc(new Vector2(x, 530), i == mission ? 9 : 5, i == mission ? accent : Faint);
        }

        g.Box(CoopBackButton, PanelLight);
        g.Frame(CoopBackButton, Faint);
        g.CenterText("ZURUECK", CoopBackButton.Center.X, CoopBackButton.Y + 20, 2, Paper);
        g.Box(CoopStartButton, Neon);
        g.CenterText("KAMPAGNE STARTEN", CoopStartButton.Center.X, CoopStartButton.Y + 20, 2, Ink);
        g.Text("LINKS/RECHTS: MISSION   /   A ODER START: LOS   /   B: ZURUECK",
            panel.X + 44, panel.Bottom - 19, 1, Muted);
        g.Batch.End();
    }

    public void DeathmatchSettings(DeathmatchMode mode, int players, ArenaKind arena, int selected)
    {
        g.Batch.Begin(samplerState: SamplerState.LinearClamp);
        Grid();
        Rectangle panel = new(270, 93, 900, 615);
        g.Box(panel, Panel);
        g.Frame(panel, new Color(38, 61, 78), 2);
        g.Box(new Rectangle(panel.X, panel.Y, 7, panel.Height), Neon);
        g.Text("DEATHMATCH EINSTELLEN", panel.X + 42, panel.Y + 31, 4, Paper);
        g.Text("MODUS, ARENA, TEILNEHMER UND TEAMS VOR DEM START FESTLEGEN", panel.X + 44, panel.Y + 79, 1, Muted);

        int blue = DeathmatchRules.BlueTeamSize(mode, players);
        string playerValue = DeathmatchRules.IsTeamMode(mode) ? $"{blue} GEGEN {players - blue}  /  {players} GESAMT" :
            $"{players} KAEMPFER";
        DeathmatchOption(DeathmatchOptionRow(0), "SPIELMODUS", DeathmatchRules.Name(mode), selected == 0);
        DeathmatchOption(DeathmatchOptionRow(1), "ARENA", ArenaRules.Name(arena), selected == 1);
        DeathmatchOption(DeathmatchOptionRow(2), "TEILNEHMER", playerValue, selected == 2);
        bool teamMode = DeathmatchRules.IsTeamMode(mode);
        g.Box(DeathmatchTeamButton, selected == 3 && teamMode ? PanelLight : Ink);
        g.Frame(DeathmatchTeamButton, selected == 3 && teamMode ? Neon : Faint, selected == 3 && teamMode ? 2 : 1);
        string teamLabel = teamMode ? "TEAMZUTEILUNG  ·  SPIELER AUF SEITE 1 ODER 2 VERTEILEN" : "KEIN TEAMMODUS";
        g.Text(teamLabel, DeathmatchTeamButton.X + 19, DeathmatchTeamButton.Y + 20, 2,
            teamMode ? (selected == 3 ? Neon : Paper) : Muted);
        g.Text(ModeDescription(mode), panel.X + 44, 526, 1, Muted);

        g.Box(DeathmatchBackButton, PanelLight);
        g.Frame(DeathmatchBackButton, selected == 5 ? Neon : Faint, selected == 5 ? 2 : 1);
        g.CenterText("ZURUECK", DeathmatchBackButton.Center.X, DeathmatchBackButton.Y + 21, 2,
            selected == 5 ? Neon : Paper);
        g.Box(DeathmatchStartButton, selected == 4 ? Gold : Neon);
        g.CenterText("MATCH STARTEN", DeathmatchStartButton.Center.X, DeathmatchStartButton.Y + 21, 2, Ink);
        g.Text("PFEILE / STEUERKREUZ: NAVIGIEREN   LINKS/RECHTS: AENDERN   ENTER / A: AUSWAEHLEN",
            panel.X + 44, panel.Bottom - 19, 1, Muted);
        g.Batch.End();
    }

    public void TeamSetup(DeathmatchMode mode, IReadOnlyList<int> devices, int playerCount, IReadOnlyList<int> teams, int selected,
        bool startAfterConfirm, bool valid, float deltaSeconds)
    {
        g.Batch.Begin(samplerState: SamplerState.LinearClamp);
        Grid();
        Rectangle panel = new(250, 76, 940, 630);
        g.Box(panel, Panel);
        g.Frame(panel, new Color(38, 61, 78), 2);
        g.Box(new Rectangle(panel.X, panel.Y, 7, panel.Height), Neon);
        g.Text("TEAMS AUFTEILEN", panel.X + 42, panel.Y + 31, 4, Paper);
        g.Text("MIT LINKS / RECHTS TEAM WAEHLEN", panel.X + 44, panel.Y + 82, 1, Muted);

        Color teamOne = Fighter.TeamColorFor(0), teamTwo = Fighter.TeamColorFor(1);
        int teamOneCount = Enumerable.Range(0, playerCount).Count(slot => teams[slot] == 0);
        int teamTwoCount = Enumerable.Range(0, playerCount).Count(slot => teams[slot] == 1);
        int teamOneLimit = DeathmatchRules.BlueTeamSize(mode, playerCount);
        int teamTwoLimit = playerCount - teamOneLimit;
        g.Text($"{Fighter.TeamName(0)} | {teamOneCount} ({teamOneLimit})", 390, 166, 2, valid ? teamOne : Alert);
        g.Text($"{Fighter.TeamName(1)} | {teamTwoCount} ({teamTwoLimit})", 785, 166, 2, valid ? teamTwo : Alert);
        g.Box(new Rectangle(390, 190, 265, 2), teamOne * .7f);
        g.Box(new Rectangle(785, 190, 265, 2), teamTwo * .7f);
        for (int slot = 0; slot < playerCount; slot++)
        {
            int team = teams[slot];
            Rectangle target = TeamCard(slot, team);
            float targetX = target.X;
            if (float.IsNaN(teamCardX[slot]))
                teamCardX[slot] = targetX;
            else
            {
                float smoothing = 1 - MathF.Exp(-Math.Max(0, deltaSeconds) * 15f);
                teamCardX[slot] += (targetX - teamCardX[slot]) * smoothing;
                if (MathF.Abs(targetX - teamCardX[slot]) < .5f)
                    teamCardX[slot] = targetX;
            }
            Rectangle bounds = new((int)MathF.Round(teamCardX[slot]), target.Y, target.Width, target.Height);
            Color teamColor = Fighter.TeamColorFor(team);
            Color slotColor = Fighter.ColorForSlot(slot);
            bool focus = selected == slot;
            g.Box(bounds, focus ? PanelLight : Ink);
            g.Frame(bounds, focus ? Paper : teamColor, focus ? 3 : 2);
            g.Box(new Rectangle(bounds.X + 8, bounds.Y + 7, 8, bounds.Height - 14), teamColor);
            if (slot < devices.Count)
            {
                g.Text($"P{slot + 1}", bounds.X + 25, bounds.Y + 7, 1, slotColor);
                string device = devices[slot] == Input.KeyboardDevice ? "TASTATUR" : $"PAD {devices[slot] + 1}";
                g.Text(device, bounds.X + 25, bounds.Y + 25, 1, teamColor);
            }
            else
            {
                BotCharacter bot = BotCharacter.ForSlot(slot);
                g.Text(bot.Name, bounds.X + 25, bounds.Y + 7, 1, slotColor);
                g.Text($"BOT  /  STAERKE {bot.Strength}/5", bounds.X + 25, bounds.Y + 25, 1, teamColor);
            }
            if (focus)
                g.Text(team == 0 ? "<" : ">", team == 0 ? bounds.Right - 20 : bounds.X + 4, bounds.Y + 13, 1, Paper);
        }

        if (playerCount == 0)
            g.CenterText("KEIN SPIELER ANGEMELDET", Camera.Width / 2, 402, 2, Muted);
        int confirmSelection = playerCount;
        g.Box(TeamBackButton, PanelLight);
        g.Frame(TeamBackButton, selected == confirmSelection + 1 ? Neon : Faint,
            selected == confirmSelection + 1 ? 2 : 1);
        g.CenterText("ZURUECK", TeamBackButton.Center.X, TeamBackButton.Y + 21, 2,
            selected == confirmSelection + 1 ? Neon : Paper);
        g.Box(TeamConfirmButton, valid ? selected == confirmSelection ? Gold : Neon : PanelLight);
        g.Frame(TeamConfirmButton, valid ? Neon : Alert, selected == confirmSelection ? 2 : 1);
        g.CenterText(startAfterConfirm ? "MATCH STARTEN" : "TEAMS BESTAETIGEN",
            TeamConfirmButton.Center.X, TeamConfirmButton.Y + 21, 2, valid ? Ink : Muted);
        g.Text(valid ? "TEAMFARBE = SEITE   /   SPIELERFARBE = PLATZ" :
            mode == DeathmatchMode.SwitchRaid ? "BRINGT BLAU UND ROT AUF DIE ANGEZEIGTEN TEAMGROESSEN" :
            "TEAMS AUSGLEICHEN, UM DAS MATCH ZU STARTEN",
            panel.X + 44, panel.Bottom - 19, 1, valid ? Muted : Alert);
        g.Batch.End();
    }

    private static string ModeDescription(DeathmatchMode mode) => mode switch
    {
        DeathmatchMode.TimeLimit => "3 MINUTEN / DIE MEISTEN ABSCHUESSE GEWINNEN",
        DeathmatchMode.Elimination => "KEINE RESPAWNS / LETZTER UEBERLEBENDER GEWINNT",
        DeathmatchMode.Team => "ZWEI TEAMS / 20 TEAM-ABSCHUESSE ZUM SIEG",
        DeathmatchMode.TeamDeathmatch => "ZWEI TEAMS / 3 MINUTEN TEAMWERTUNG",
        DeathmatchMode.KingOfHill => "KONTROLLPUNKT WECHSELT ALLE 36 SEKUNDEN",
        DeathmatchMode.Juggernaut => "DER JUGGERNAUT WECHSELT NACH EINEM ABSCHUSS",
        DeathmatchMode.JuggernautDrop => "MINIGUN FALLENLASSEN UND ALS ERSTER AUFHEBEN",
        DeathmatchMode.SwitchRaid => "BLAU VERTEIDIGT MIT MINIGUNS / ROT PUNKTET AM SCHALTER",
        _ => "10 ABSCHUESSE ZUM SIEG"
    };

    private void DeathmatchOption(Rectangle bounds, string label, string value, bool selected, bool locked = false)
    {
        g.Box(bounds, selected ? PanelLight : Ink);
        g.Frame(bounds, selected ? Neon : Faint, selected ? 2 : 1);
        g.Text(label, bounds.X + 22, bounds.Y + 11, 1, selected ? Neon : Muted);
        g.Text(value, bounds.X + 22, bounds.Y + 34, 2, locked ? Muted : Paper);
        if (selected && !locked)
            g.Text("<      >", bounds.Right - 112, bounds.Y + 29, 2, Neon);
        else if (locked)
            g.Text("FIX", bounds.Right - 66, bounds.Y + 34, 1, Muted);
    }

    public void DisplaySettings(DisplayResolution resolution, bool fullscreen, IReadOnlyList<string> playerNames,
        int cameraAngle, int musicVolume, bool bossShotGuides, SettingsRow selected, bool saveFailed, bool displayPending)
    {
        g.Batch.Begin(samplerState: SamplerState.LinearClamp);
        Grid();
        var panel = new Rectangle(220, 82, 1000, 688);
        g.Box(panel, Panel);
        g.Frame(panel, new Color(38, 61, 78), 2);
        g.Box(new Rectangle(panel.X, panel.Y, 7, panel.Height), Neon);
        g.Text("ANZEIGEEINSTELLUNGEN", panel.X + 42, panel.Y + 40, 4, Paper);
        g.Text("AUFLOESUNG UND MODUS MIT ANWENDEN UEBERNEHMEN", panel.X + 44, panel.Y + 94, 1, Muted);
        Option(SettingsRow.Resolution, "AUFLOESUNG", resolution.Label);
        Option(SettingsRow.Fullscreen, "ANZEIGEMODUS", fullscreen ? "VOLLBILD" : "FENSTER");
        Option(SettingsRow.PlayerNames, "SPIELERNAMEN", string.Join(" / ", playerNames));
        Option(SettingsRow.CameraAngle, "KAMERAWINKEL", $"{cameraAngle} GRAD");
        Option(SettingsRow.MusicVolume, "MUSIKLAUTSTAERKE", $"{musicVolume}%");
        Option(SettingsRow.BossShotGuides, "BOSS-SCHUSSLINIEN", bossShotGuides ? "AN" : "AUS");
        Option(SettingsRow.Apply, "ANWENDEN", displayPending ? "A / ENTER" : "BEREITS AKTUELL");
        Option(SettingsRow.Back, "ZURUECK ZUR LOBBY", "ESC / B");
        g.Text("PFEILE / STEUERKREUZ: AUSWAHL   LINKS/RECHTS: AENDERN   ENTER / A: AUSWAHL ODER ANWENDEN",
            panel.X + 44, panel.Bottom - 91, 1, Neon);
        if (saveFailed)
            g.Text("ANZEIGEEINSTELLUNG KONNTE NICHT ANGEWENDET / GESPEICHERT WERDEN", panel.X + 44, panel.Bottom - 52, 1, Gold);
        else
            g.Text("F11 SCHALTET VOLLBILD AUCH DIREKT UM", panel.X + 44, panel.Bottom - 52, 1, Muted);
        g.Batch.End();

        void Option(SettingsRow row, string label, string value) =>
            DisplayOption(DisplayOptionRow(row), label, value, selected == row);
    }

    public void PlayerNames(IReadOnlyList<string> playerNames, int selected, bool saveFailed)
    {
        g.Batch.Begin(samplerState: SamplerState.LinearClamp);
        Grid();
        var panel = new Rectangle(250, 135, 940, 520);
        g.Box(panel, Panel);
        g.Frame(panel, new Color(38, 61, 78), 2);
        g.Box(new Rectangle(panel.X, panel.Y, 7, panel.Height), Neon);
        g.Text("FESTE SPIELERNAMEN", panel.X + 42, panel.Y + 35, 4, Paper);
        g.Text("DIE NAMEN BLEIBEN AN SPIELERPLATZ 1-4 GEBUNDEN", panel.X + 44, panel.Y + 88, 1, Muted);
        for (int slot = 0; slot < 4; slot++)
            DisplayOption(PlayerNameRow(slot), $"SPIELER {slot + 1}", playerNames[slot], selected == slot);
        DisplayOption(PlayerNameRow(4), "ZURUECK", "ANZEIGEEINSTELLUNGEN", selected == 4);
        g.Text(saveFailed ? "NAMEN KONNTEN NICHT GESPEICHERT WERDEN" : "ENTER / A ODER MAUS: NAMEN BEARBEITEN",
            panel.X + 44, panel.Bottom - 38, 1, saveFailed ? Gold : Neon);
        g.Batch.End();
    }

    public void PlayerNameEditor(int slot, string name, IReadOnlyList<string> keys, int selected)
    {
        g.Batch.Begin(samplerState: SamplerState.LinearClamp);
        Grid();
        var panel = new Rectangle(140, 80, 1160, 650);
        g.Box(panel, Panel);
        g.Frame(panel, new Color(38, 61, 78), 2);
        g.Box(new Rectangle(panel.X, panel.Y, 7, panel.Height), Neon);
        g.Text($"SPIELER {slot + 1} BENENNEN", panel.X + 38, panel.Y + 30, 4, Paper);
        g.Text("BIS ZU 10 ZEICHEN / A-Z, 0-9, LEERZEICHEN UND BINDESTRICH", panel.X + 42, panel.Y + 82, 1, Muted);
        var nameBox = new Rectangle(panel.X + 42, panel.Y + 122, panel.Width - 84, 55);
        g.Box(nameBox, Ink);
        g.Frame(nameBox, Neon);
        g.Text(name.Length == 0 ? "_" : name, nameBox.X + 18, nameBox.Y + 17, 2, Paper);
        for (int index = 0; index < keys.Count; index++)
        {
            Rectangle bounds = NameKey(index);
            bool focus = index == selected;
            g.Box(bounds, focus ? PanelLight : Ink);
            g.Frame(bounds, focus ? Neon : Faint, focus ? 2 : 1);
            g.CenterText(keys[index], bounds.Center.X, bounds.Y + 23, 1, focus ? Neon : Paper);
        }
        g.Text("PFEILE / STICK: AUSWAHL   ENTER / A: ZEICHEN   DEL: LOESCHEN   SAVE: UEBERNEHMEN",
            panel.X + 42, panel.Bottom - 55, 1, Neon);
        g.Text("TASTATUR: DIREKT SCHREIBEN   ESC / B: ABBRECHEN", panel.X + 42, panel.Bottom - 28, 1, Muted);
        g.Batch.End();
    }

    private void DisplayOption(Rectangle bounds, string label, string value, bool selected)
    {
        g.Box(bounds, selected ? PanelLight : Ink);
        g.Frame(bounds, selected ? Neon : Faint, selected ? 2 : 1);
        g.Text(label, bounds.X + 22, bounds.Y + 10, 1, selected ? Neon : Muted);
        g.Text(value, bounds.X + 22, bounds.Y + 31, 2, Paper);
        if (selected)
            g.Text("<      >", bounds.Right - 112, bounds.Y + 23, 2, Neon);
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
        g.Batch.Begin(samplerState: SamplerState.LinearClamp);
        bool horde = run.Level.Mode == Mode.Horde;
        bool coop = run.Level.FightsAliens;
        g.Box(new Rectangle(0, 0, Camera.Width, Camera.HudBottom), Ink * .96f);
        g.Box(new Rectangle(0, Camera.HudBottom - 1, Camera.Width, 2), Neon * .65f);
        bool teamMode = !coop && DeathmatchRules.IsTeamMode(run.ArenaMode);
        if (teamMode)
        {
            g.Text(Fighter.TeamName(0), 34, 21, 2, Fighter.TeamColorFor(0));
            g.Text($"{TeamScore(run, 0):00}", 112, 13, 4, Paper);
            g.Text(":", 169, 22, 2, Muted);
            g.Text($"{TeamScore(run, 1):00}", 194, 13, 4, Paper);
            g.Text(Fighter.TeamName(1), 250, 21, 2, Fighter.TeamColorFor(1));
        }
        else
            g.Text(horde ? "HORDE" : run.IsLeviathan ? $"KOOP / DECK {run.LeviathanDeckIndex + 1}/{LeviathanLayout.Decks.Length}" :
                run.IsHubwerk || run.IsDunkelzone || run.IsDoppelCore ? "KOOP / SONDERMISSION" : coop ? $"KOOP / 0{run.Sector + 1}" :
                $"DEATHMATCH / {run.Players.Count:00}", 34, 24, 2, Neon);
        string arenaTitle = DeathmatchRules.Name(run.ArenaMode);
        g.Text(horde ? HordeLayout.Title : run.IsLeviathan ? LeviathanLayout.Title : run.IsDoppelCore ? DoppelCoreLayout.Title : run.IsDunkelzone ? DunkelzoneLayout.Title :
            run.IsHubwerk ? HubwerkLayout.Title : run.IsShadowProtocol ? run.CurrentSectorName :
            coop ? Level.Zones[run.Sector].Name : arenaTitle,
            34, 53, run.IsHubwerk || run.IsDunkelzone ? 2 : 3, Paper);
        string objective = horde ? run.HordeBreak > 0
            ? $"WELLE {run.Wave + 1} IN {MathF.Ceiling(run.HordeBreak):0} S"
            : $"WELLE {run.Wave} / KONTAKTE {run.HordeEnemiesLeft}" : run.IsLeviathan ? run.LeviathanObjective :
            run.IsDoppelCore ? run.DoppelCoreObjective : run.IsDunkelzone ? run.DunkelzoneObjective :
            run.IsHubwerk ? run.HubwerkObjective : !coop ? run.ArenaMode switch
            {
                DeathmatchMode.TimeLimit => $"RESTZEIT {TimeText(run.RoundTimeRemaining)}",
                DeathmatchMode.Elimination => "KEIN RESPAWN",
                DeathmatchMode.Team => $"ZIEL / {DeathmatchRules.ScoreLimit(run.ArenaMode)} TEAM-FRAGS",
                DeathmatchMode.TeamDeathmatch => $"RESTZEIT {TimeText(run.RoundTimeRemaining)}   /   ZIEL {DeathmatchRules.ScoreLimit(run.ArenaMode)} TEAM-FRAGS",
                DeathmatchMode.SwitchRaid => $"RESTZEIT {TimeText(run.RoundTimeRemaining)}",
                DeathmatchMode.KingOfHill => run.HillContested ? $"PUNKT UMKÄMPFT / ZEIT {TimeText(run.RoundTimeRemaining)}" :
                    run.HillCapturingTeam >= 0 ? $"{Fighter.TeamName(run.HillCapturingTeam)} EROBERT {(int)(run.HillCaptureProgress * 100):00}%" :
                    run.HillHeld && run.HillOwner >= 0 ? $"{Fighter.TeamName(run.HillOwner)} HAELT DEN PUNKT" :
                    run.HillOwner >= 0 ? $"{Fighter.TeamName(run.HillOwner)} / PUNKT UNBESETZT" : "KONTROLLPUNKT UNBESETZT",
                DeathmatchMode.Juggernaut => $"JAGT / {run.Players.FirstOrDefault(player => player.Juggernaut)?.Name ?? "NIEMAND"}",
                DeathmatchMode.JuggernautDrop => $"MINIGUN / {run.Players.FirstOrDefault(player => player.Juggernaut)?.Name ?? "PICKUP IN DER ARENA"}",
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
                g.Text(status, x + cardWidth - 12 - g.TextWidth(status, 1), 29, 1, player.Alive ? Paper : Alert);
                g.Box(new Rectangle(x + 12, 51, cardWidth - 24, 5), Faint * .49f);
                if (player.Alive)
                    g.Box(new Rectangle(x + 12, 51, (int)((cardWidth - 24) * player.Health / player.MaxHealth), 5), color);
                var weapon = Weapons.Get(player.Weapon);
                g.Text($"{weapon.Name}  {Weapons.Tier(player.UpgradeLevel(player.Weapon))}", x + 12, 70, 1, weapon.Color);
                if (!coop)
                {
                    string points = $"{player.Points:00}";
                    g.Text(points, x + cardWidth - 12 - g.TextWidth(points, 2), 68, 2, Paper);
                }
                if (player.ShieldTime > 0)
                    g.Text(ShieldStatus(player), x + 12, 84, 1, Shields.Color(player.Shield));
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
                g.Text(status, x + 250 - 9 - g.TextWidth(status, 1), y + 4, 1,
                    player.Alive ? Paper : Alert);
                g.Box(new Rectangle(x + 9, y + 18, 232, 4), Faint * .49f);
                if (player.Alive)
                    g.Box(new Rectangle(x + 9, y + 18, (int)(232 * player.Health / player.MaxHealth), 4), color);
                var weapon = Weapons.Get(player.Weapon);
                g.Text(weapon.Name, x + 9, y + 26, 1, weapon.Color);
                string score = $"{player.Points:00}";
                g.Text(score, x + 250 - 9 - g.TextWidth(score, 1), y + 26, 1, Paper);
                if (player.ShieldTime > 0)
                {
                    string shield = ShieldStatus(player, compact: true);
                    g.Text(shield, x + 94, y + 26, 1, Shields.Color(player.Shield));
                }
            }
        }

        g.Box(new Rectangle(0, Camera.FooterTop, Camera.Width, Camera.Height - Camera.FooterTop), Ink * .96f);
        g.Box(new Rectangle(0, Camera.FooterTop, Camera.Width, 1), Faint);
        if (horde)
        {
            g.Text(run.HordeBreak > 0 ? "NACHSCHUB IN DER MITTE" : "ZUSAMMENHALTEN UND GEFALLENE WIEDERBELEBEN", 34, 786, 2, Muted);
            g.Text($"ALIENS {run.Eliminations:00}", 1200, 786, 2, Neon);
        }
        else if (coop)
        {
            g.Text(run.Camera.AtLimit ? "TEAM ZU WEIT AUSEINANDER" : $"ZOOM {run.Camera.Zoom * 100:0}%  /  LB ODER E: RAUS",
                34, 786, 2, run.Camera.AtLimit ? Gold : Muted);
            g.Text(run.IsLeviathan ? $"BOSSE {run.Eliminations}/{LeviathanLayout.BossCount}" :
                run.IsDoppelCore ? $"BOSSE {run.Eliminations}/2" : $"ALIENS {run.Eliminations:00}", 1200, 786, 2, Neon);
        }
        else
        {
            string footer = run.ArenaMode == DeathmatchMode.Team
                ? $"BLAU {TeamScore(run, 0):00}   /   ROT {TeamScore(run, 1):00}   /   ZIEL {DeathmatchRules.ScoreLimit(run.ArenaMode)}"
                : run.ArenaMode == DeathmatchMode.TeamDeathmatch
                    ? $"BLAU {TeamScore(run, 0):00}   /   ROT {TeamScore(run, 1):00}   /   ZEIT {TimeText(run.RoundTimeRemaining)}"
                : run.ArenaMode == DeathmatchMode.SwitchRaid
                    ? "BLAU: ABSCHUESSE   /   ROT: SCHALTER MIT E ODER A DRUECKEN"
                : run.ArenaMode == DeathmatchMode.KingOfHill
                    ? $"HUEGEL / BLAU {TeamScore(run, 0):00}   :   ROT {TeamScore(run, 1):00}   /   ZEIT {TimeText(run.RoundTimeRemaining)}"
                : run.ArenaMode == DeathmatchMode.Juggernaut
                    ? $"JUGGERNAUT {run.Players.FirstOrDefault(player => player.Juggernaut)?.Name ?? "-"}   /   ZEIT {TimeText(run.RoundTimeRemaining)}"
                : run.ArenaMode == DeathmatchMode.JuggernautDrop
                    ? $"WAFFENABWURF {run.Players.FirstOrDefault(player => player.Juggernaut)?.Name ?? "-"}   /   ZEIT {TimeText(run.RoundTimeRemaining)}"
                : run.ArenaMode == DeathmatchMode.TimeLimit ? "MEISTE FRAGS BEI ZEITABLAUF GEWINNT" :
                run.ArenaMode == DeathmatchMode.Elimination ? "LETZTER UEBERLEBENDER GEWINNT" :
                "SCORE PRO ABSCHUSS   /   WAFFEN SPAWNEN NACH";
            g.Text(footer, 34, 786, 2, Muted);
            g.Text("ESC / P / START: PAUSE", 1130, 786, 2, Neon);
        }
        if (run.MessageTime > 0)
            Banner(run.Message, 140, run.Sector == 3 ? Alert : Neon);
        if (run.IsLeviathan)
        {
            var bosses = run.Aliens.Where(alien => alien.IsBoss && alien.Alive)
                .OrderBy(alien => alien.Kind).ToArray();
            const int barWidth = 316;
            const int gap = 8;
            int left = (Camera.Width - bosses.Length * (barWidth + gap) + gap) / 2;
            foreach (var leviathanBoss in bosses)
            {
                BossBar(leviathanBoss, leviathanBoss.Name, left, barWidth);
                DrawBossBearing(run.Camera, leviathanBoss);
                left += barWidth + gap;
            }
        }
        else if (run.IsDoppelCore)
        {
            foreach (var coreBoss in run.Aliens)
                if (coreBoss.IsBoss && coreBoss.Alive)
                    BossBar(coreBoss, coreBoss.Name, coreBoss.Kind == AlienKind.Bastion ? 401 : 723, 316);
        }
        else if (run.Boss is { Alive: true } boss)
            BossBar(boss, run.IsDunkelzone ? "RELAISWAECHTER" : boss.Name, 401, 638);
        if (reticle is Vector2 aim && aim.X >= 5 && aim.X < Camera.Width - 5 && aim.Y > 119 && aim.Y < 768)
        {
            g.Polygon(aim, 8, 4, MathHelper.PiOver4, 1.5f, Paper);
            g.Disc(aim, 3, Neon);
        }
        g.Batch.End();
    }

    private void BossBar(Alien boss, string name, int left, int width)
    {
        g.Box(new Rectangle(left, 719, width, 38), Ink * .90f);
        g.Text(name, left + 14, 732, 2, boss.Color);
        int barStart = Math.Max(left + 115, left + 29 + g.TextWidth(name, 2));
        int barWidth = left + width - 26 - barStart;
        g.Box(new Rectangle(barStart, 733, barWidth, 8), Faint);
        g.Box(new Rectangle(barStart, 733, (int)(barWidth * boss.Health / boss.MaxHealth), 8), boss.Color);
    }

    private void DrawBossBearing(Camera camera, Alien boss)
    {
        var playable = new Rectangle(36, Camera.HudBottom + 66, Camera.Width - 72, 507);
        Vector2 screen = camera.ToScreen(boss.Position);
        if (playable.Contains(screen.ToPoint()))
            return;
        Vector2 center = playable.Center.ToVector2();
        Vector2 offset = screen - center;
        float distance = Math.Max(Math.Abs(offset.X) / (playable.Width * .5f),
            Math.Abs(offset.Y) / (playable.Height * .5f));
        Vector2 arrow = center + offset / distance;
        Vector2 direction = Geometry.Unit(offset);
        Vector2 side = new(-direction.Y, direction.X);
        g.Disc(arrow, 34, Ink * .95f);
        g.Line(arrow - direction * 7 + side * 8, arrow + direction * 7, 3, boss.Color);
        g.Line(arrow - direction * 7 - side * 8, arrow + direction * 7, 3, boss.Color);
    }

    private void Banner(string message, int y, Color color)
    {
        int width = g.TextWidth(message, 2) + 36;
        g.Box(new Rectangle((Camera.Width - width) / 2, y - 9, width, 32), Ink * .93f);
        g.Box(new Rectangle((Camera.Width - width) / 2, y - 9, 3, 32), color);
        g.CenterText(message, Camera.Width / 2, y, 2, color);
    }

    private static string PlayerLabel(Fighter player, DeathmatchMode mode) => player.Juggernaut
        ? $"{player.Name} / JUGG" : DeathmatchRules.IsTeamMode(mode)
                ? $"{player.Name} / {Fighter.TeamName(player.Team)}" : player.Name;

    private static string ShieldShortName(ShieldKind kind) => kind switch
    {
        ShieldKind.Reflector => "REFL",
        ShieldKind.RotatingRing => "RING",
        ShieldKind.Buffer => "HP",
        ShieldKind.Directional => "FRONT",
        _ => ""
    };

    private static string ShieldStatus(Fighter player, bool compact = false)
    {
        string name = compact ? ShieldShortName(player.Shield) : Shields.Name(player.Shield);
        return player.Shield == ShieldKind.RotatingRing
            ? $"{name} {MathF.Ceiling(player.ShieldTime):0}s"
            : $"{name} {player.ShieldHealth:0}HP";
    }

    private static int TeamScore(Session run, int team) =>
        run.Players.Where(player => player.Team == team).Sum(player => player.Points);

    private static string TimeText(float seconds)
    {
        int total = Math.Max(0, (int)MathF.Ceiling(seconds));
        return $"{total / 60:00}:{total % 60:00}";
    }

    public void Overlay(Session run, bool paused, int selected, int disconnectedSlot,
        int? nextMission, float secondsRemaining, int hordeRecordAtStart, bool hordeRecordSaveFailed)
    {
        g.Batch.Begin(samplerState: SamplerState.LinearClamp);
        g.Box(new Rectangle(0, 0, Camera.Width, Camera.Height), Ink * .79f);
        var rect = new Rectangle(419, 215, 602, 378);
        g.Box(rect, Panel);
        g.Frame(rect, Faint, 2);
        g.Box(new Rectangle(rect.X, rect.Y, 6, rect.Height), Neon);
        string title = paused ? "PAUSE" : run.Result switch
        {
            Result.Cleared => "MISSION ERFUELLT",
            Result.ArenaWinner => DeathmatchRules.IsTeamMode(run.ArenaMode)
                ? $"{Fighter.TeamName(run.WinningTeam)} GEWINNT" : $"{run.Winner!.Name} GEWINNT",
            Result.ArenaTie => "UNENTSCHIEDEN",
            _ => "TEAM GEFALLEN"
        };
        g.CenterText(title, Camera.Width / 2, 259, 5, Paper);
        bool disconnected = disconnectedSlot >= 0;
        string info = paused ? "START / ESC / P: WEITER" :
            nextMission.HasValue ? "NAECHSTER EINSATZ IN" :
            run.Result == Result.Cleared ? "MISSION GESICHERT" :
                run.Result == Result.ArenaWinner ? DeathmatchRules.IsTeamMode(run.ArenaMode)
                    ? $"TEAM-SCORE {TeamScore(run, run.WinningTeam)}" : $"{run.Winner!.Points} ABSCHUESSE" :
                run.Result == Result.ArenaTie ? "MEHRERE SPIELER SIND GLEICH AUF" :
                run.Level.Mode == Mode.Horde ? $"WELLEN GESCHAFFT {run.HordeWavesCleared}   /   ALIENS {run.Eliminations}" :
                "KEIN SPIELER KANN WIEDERBELEBEN";
        if (disconnected)
        {
            string slot = $"P{disconnectedSlot + 1}";
            string name = run.Players[disconnectedSlot].Name;
            info = name.Equals(slot, StringComparison.OrdinalIgnoreCase)
                ? $"{slot} / CONTROLLER GETRENNT" : $"{slot} / {name} / CONTROLLER GETRENNT";
            g.CenterText("FREIES GAMEPAD / A: PLATZ UEBERNEHMEN", Camera.Width / 2, 350, 1, Gold);
        }
        else if (nextMission is int mission)
        {
            info += $" {Math.Max(1, (int)MathF.Ceiling(secondsRemaining))} S";
            g.CenterText(CoopCampaigns.Title(mission), Camera.Width / 2, 348, 2, Paper);
        }
        else if (!paused && run.Level.Mode == Mode.Horde)
        {
            bool improved = run.HordeWavesCleared > hordeRecordAtStart;
            string record = HordeRecordLabel(Math.Max(hordeRecordAtStart, run.HordeWavesCleared), improved);
            if (hordeRecordSaveFailed)
                record += " / NUR IN DIESER SITZUNG";
            g.CenterText(record, Camera.Width / 2, 350, 2, improved ? Gold : Muted);
        }
        g.CenterText(info, Camera.Width / 2, 323, 2, disconnected ? Gold : Muted);
        string[] items = paused ? ["WEITERSPIELEN", "NEU STARTEN", "ZUR LOBBY"] :
            nextMission.HasValue ? ["NAECHSTE MISSION", "ZUR LOBBY"] : ["ERNEUT SPIELEN", "ZUR LOBBY"];
        for (int i = 0; i < items.Length; i++)
        {
            var button = ModalRow(i);
            bool enabled = !disconnected || i == items.Length - 1;
            g.Box(button, enabled && i == selected ? PanelLight : Ink);
            g.Frame(button, i == selected ? Neon : Faint);
            g.Text(items[i], button.X + 17, button.Y + 17, 2, !enabled ? Muted : i == selected ? Neon : Paper);
            if (enabled && i == selected)
                g.Text("ENTER / A", button.Right - 124, button.Y + 17, 2, Neon);
        }
        g.Batch.End();
    }
}
