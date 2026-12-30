using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace VoidRelay;

internal sealed class RelayGame : Game
{
    private readonly GraphicsDeviceManager graphics;
    private readonly Input input = new();
    private readonly List<int> devices = [];
    private readonly DisplayPreferences displayPreferences = DisplayPreferences.Load();
    private DisplayResolution[] displayResolutions = [];
    private Canvas canvas = null!;
    private ArcadeAudio audio = null!;
    private readonly MissionScore hubwerkScore = new("Hubwerk");
    private readonly MissionScore dunkelzoneScore = new("Dunkelzone");
    private readonly RandomCombatScore deathmatchScore = new();
    private readonly MenuScore menuScore = new();
    private WorldArt world = null!;
    private BlockbenchRenderer models = null!;
    private InterfaceArt ui = null!;
    private RenderTarget2D screen = null!;
    private Mode mode;
    private DeathmatchMode deathmatchMode;
    private ArenaKind arena = ArenaKind.DockingBay;
    private int arenaPlayers = 4;
    private Session? run;
    private bool paused;
    private bool disconnected;
    private int disconnectedSlot = -1;
    private int selected;
    private bool displaySettingsOpen;
    private bool guideOpen;
    private int guidePage;
    private int mainMenuSelection = 1;
    private bool coopSettingsOpen;
    private int coopMission;
    private bool hordeSettingsOpen;
    private int hordeSelection;
    private int hordeRecordAtStart;
    private bool hordeRecordSaveFailed;
    private const float CoopTransitionDuration = 5;
    private float coopTransitionRemaining;
    private bool deathmatchSettingsOpen;
    private int deathmatchSelection;
    private bool teamSetupOpen;
    private bool teamSetupLaunchPending;
    private int teamSetupSelection;
    private readonly int[] standardTeamAssignments = Enumerable.Range(0, DeathmatchRules.MaxPlayers)
        .Select(slot => slot % 2).ToArray();
    private readonly int[] raidTeamAssignments = [0, 1, 1, 0, 1, 1, 1, 1];
    private int[] TeamAssignments => deathmatchMode == DeathmatchMode.SwitchRaid ? raidTeamAssignments : standardTeamAssignments;
    private bool displaySaveFailed;
    private static readonly SettingsRow[] SettingsRows = Enum.GetValues<SettingsRow>();
    private SettingsRow displaySelection;
    private int displayResolutionIndex;
    private int appliedResolutionIndex;
    private bool draftFullscreen;
    private bool playerNamesOpen;
    private bool playerNameEditorOpen;
    private int playerNameSelection;
    private int editingNameSlot;
    private int nameKeyboardSelection;
    private string editingName = "";
    private static readonly string[] NameKeyboardKeys =
        ["A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P",
         "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z", "0", "1", "2", "3", "4", "5",
         "6", "7", "8", "9", "-", "SPACE", "DEL", "SAVE"];

    public RelayGame()
    {
        mode = (Mode)displayPreferences.LastMode;
        mainMenuSelection = mode switch { Mode.Arena => 2, Mode.Horde => 3, _ => 1 };
        deathmatchMode = (DeathmatchMode)displayPreferences.LastDeathmatchMode;
        arena = ArenaRules.Normalize((ArenaKind)displayPreferences.LastArena, deathmatchMode);
        arenaPlayers = DeathmatchRules.NormalizePlayers(deathmatchMode, displayPreferences.LastArenaPlayers);
        coopMission = displayPreferences.LastCoopMission;
        WeaponRig.CameraAngleDegrees = displayPreferences.CameraAngleDegrees;
        displayResolutions = DisplayPreferences.AvailableResolutions(GraphicsAdapter.DefaultAdapter);
        displayResolutionIndex = Array.FindIndex(displayResolutions, size =>
            size.Width == displayPreferences.Width && size.Height == displayPreferences.Height);
        if (displayResolutionIndex < 0)
            displayResolutionIndex = Math.Max(0, Array.FindLastIndex(displayResolutions, size =>
                size.Width <= displayPreferences.Width && size.Height <= displayPreferences.Height));
        displayPreferences.Width = displayResolutions[displayResolutionIndex].Width;
        displayPreferences.Height = displayResolutions[displayResolutionIndex].Height;
        appliedResolutionIndex = displayResolutionIndex;
        draftFullscreen = displayPreferences.Fullscreen;
        graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = displayPreferences.Width,
            PreferredBackBufferHeight = displayPreferences.Height,
            IsFullScreen = displayPreferences.Fullscreen,
            HardwareModeSwitch = false,
            GraphicsProfile = GraphicsProfile.Reach
        };
        Window.Title = "Void Relay";
        Window.TextInput += HandleTextInput;
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1d / 60);
    }

    protected override void LoadContent()
    {
        canvas = new Canvas(GraphicsDevice);
        canvas.Language = displayPreferences.Language;
        audio = new ArcadeAudio();
        models = new BlockbenchRenderer(GraphicsDevice);
        world = new WorldArt(canvas, models) { ShowBossShotGuides = displayPreferences.ShowBossShotGuides };
        ui = new InterfaceArt(canvas);
        screen = new RenderTarget2D(GraphicsDevice, Camera.Width, Camera.Height, false,
            SurfaceFormat.Color, DepthFormat.Depth24Stencil8, 0, RenderTargetUsage.PreserveContents);
    }

    protected override void UnloadContent()
    {
        screen.Dispose();
        models.Dispose();
        audio.Dispose();
        hubwerkScore.Dispose();
        dunkelzoneScore.Dispose();
        deathmatchScore.Dispose();
        menuScore.Dispose();
        canvas.Dispose();
    }

    protected override void Update(GameTime gameTime)
    {
        input.Poll();
        bool playScore = !paused && IsActive && audio.Available && !audio.Muted;
        float scoreStep = (float)gameTime.ElapsedGameTime.TotalSeconds;
        bool synth = run is not null && (run.Level.Mode == Mode.Horde || CoopCampaigns.UsesSynthScore(run.CoopMission));
        ScoreCue? cue = playScore && run is { Result: Result.Playing } ? run.GameplayScoreCue : null;
        float musicVolume = displayPreferences.MusicVolumePercent / 100f;
        hubwerkScore.Update(synth ? null : cue, scoreStep, musicVolume);
        dunkelzoneScore.Update(synth ? cue : null, scoreStep, musicVolume);
        deathmatchScore.Update(playScore && run is { Level.Mode: Mode.Arena, Result: Result.Playing },
            scoreStep, musicVolume);
        menuScore.Update(run is null && IsActive && audio.Available && !audio.Muted, scoreStep, musicVolume);
        if (input.Press(Keys.F11))
            ChangeFullscreen(!displayPreferences.Fullscreen);
        if (run is null)
        {
            UpdateLobby();
            return;
        }

        disconnectedSlot = ControllerSlots.FirstMissing(devices, input.Connected);
        bool missingPad = disconnectedSlot >= 0;
        if (missingPad && !disconnected && run.Result == Result.Playing)
        {
            paused = true;
            selected = 0;
            IsMouseVisible = true;
        }
        disconnected = missingPad;

        if (disconnected)
        {
            for (int pad = 0; pad < Input.PadCount; pad++)
            {
                if (!input.Press(pad, Buttons.A) || !ControllerSlots.TryTakeOver(devices, pad, input.Connected))
                    continue;
                disconnectedSlot = ControllerSlots.FirstMissing(devices, input.Connected);
                disconnected = disconnectedSlot >= 0;
                return; // A belongs to the reassignment, not to the pause menu.
            }
        }

        if (run.Result != Result.Playing || paused)
        {
            Session finishedRun = run;
            UpdateOverlay();
            if (ReferenceEquals(run, finishedRun) && NextCoopMission is int nextMission && IsActive && !disconnected)
            {
                coopTransitionRemaining = Math.Max(0, coopTransitionRemaining - scoreStep);
                if (coopTransitionRemaining <= 0)
                    StartRun(nextMission);
            }
            return;
        }
        if (input.Pause || !IsActive)
        {
            paused = true;
            selected = 0;
            IsMouseVisible = true;
            return;
        }

        Span<Controls> controls = stackalloc Controls[DeathmatchRules.MaxPlayers];
        Vector2 mouseWorld = run.Camera.ToWorld(MouseOnScreen());
        foreach (var player in run.Players)
            if (!player.Bot)
                controls[player.Slot] = input.Read(devices[player.Slot], mouseWorld, player.Position);

        int previousHordeWaves = run.HordeWavesCleared;
        run.Update((float)gameTime.ElapsedGameTime.TotalSeconds, controls);
        if (run.Level.Mode == Mode.Horde && run.HordeWavesCleared > previousHordeWaves)
        {
            int humans = run.Players.Count(player => !player.Bot);
            if (displayPreferences.TrySetHordeRecord(run.HordeFront, humans, run.Players.Count - humans, run.HordeWavesCleared))
                hordeRecordSaveFailed = !displayPreferences.Save();
        }
        audio.Play(run.Fx.Sounds, gameTime.TotalGameTime.TotalSeconds, run.Camera);
        run.Fx.Sounds.Clear();
        if (run.Result != Result.Playing)
        {
            coopTransitionRemaining = CoopTransitionDuration;
            selected = 0;
            IsMouseVisible = true;
        }
    }

    private void UpdateLobby()
    {
        devices.RemoveAll(device => device >= 0 && !input.Connected(device));
        if (guideOpen)
        {
            if (input.Any(Buttons.Start))
            {
                guideOpen = false;
                StartFromGuide();
            }
            else if (input.Press(Keys.Left) || input.Any(Buttons.DPadLeft))
                guidePage = (guidePage + 2) % 3;
            else if (input.Press(Keys.Right) || input.Any(Buttons.DPadRight))
                guidePage = (guidePage + 1) % 3;
            else if (input.Any(Buttons.A))
                guidePage = (guidePage + 1) % 3;
            else if (input.Press(Keys.Escape) || input.Press(Keys.F1) || input.Any(Buttons.B) ||
                input.Any(Buttons.LeftShoulder))
                guideOpen = false;
            return;
        }
        if (displaySettingsOpen && input.Any(Buttons.Start))
        {
            playerNameEditorOpen = false;
            playerNamesOpen = false;
            displaySettingsOpen = false;
            OpenSelectedMode();
            return;
        }
        if (displaySettingsOpen)
        {
            UpdateDisplaySettings();
            return;
        }
        if (input.Press(Keys.F1) || input.Any(Buttons.LeftShoulder))
        {
            guideOpen = true;
            guidePage = 0;
            return;
        }
        if (coopSettingsOpen)
        {
            UpdateCoopSettings();
            return;
        }
        if (hordeSettingsOpen)
        {
            UpdateHordeSettings();
            return;
        }
        if (deathmatchSettingsOpen)
        {
            if (teamSetupOpen)
            {
                UpdateTeamSetup();
                return;
            }
            UpdateDeathmatchSettings();
            return;
        }
        if (input.Press(Keys.Escape))
        {
            Exit();
            return;
        }
        if (input.Press(Keys.F2) || input.Any(Buttons.Y))
        {
            ResetDisplayDraft();
            displaySettingsOpen = true;
            displaySelection = SettingsRow.Resolution;
            return;
        }
        if (mode == Mode.Arena && (input.Press(Keys.Tab) || input.Any(Buttons.RightStick)))
        {
            deathmatchSettingsOpen = true;
            deathmatchSelection = 0;
            return;
        }
        int startPad = -1;
        bool activateMenuWithPad = false;
        for (int pad = 0; pad < Input.PadCount; pad++)
        {
            if (input.Press(pad, Buttons.A))
            {
                if (devices.Contains(pad))
                    activateMenuWithPad = true;
                else
                    AddDevice(pad);
            }
            if (input.Press(pad, Buttons.B)) devices.Remove(pad);
            if (input.Press(pad, Buttons.Start)) startPad = pad;
        }
        if (input.Press(Keys.Space) && !devices.Remove(Input.KeyboardDevice))
            AddDevice(Input.KeyboardDevice);
        var pointer = MouseOnScreen().ToPoint();
        if (input.Click)
        {
            for (int item = 0; item < InterfaceArt.LobbyItemCount; item++)
            {
                if (!InterfaceArt.LobbyMenuItem(item).Contains(pointer))
                    continue;
                mainMenuSelection = item;
                ActivateMainMenuItem();
                return;
            }
        }
        int vertical = MenuDirection();
        if (vertical != 0)
        {
            mainMenuSelection = (mainMenuSelection + vertical + InterfaceArt.LobbyItemCount) % InterfaceArt.LobbyItemCount;
            if (mainMenuSelection == 1) mode = Mode.Coop;
            else if (mainMenuSelection == 2) mode = Mode.Arena;
            else if (mainMenuSelection == 3) mode = Mode.Horde;
            SaveGameSelection();
        }
        if (mainMenuSelection == 0 && (input.Press(Keys.Left) || input.Press(Keys.Right) ||
            input.Any(Buttons.DPadLeft) || input.Any(Buttons.DPadRight)))
            ToggleLanguage();
        if (input.Press(Keys.Enter) || activateMenuWithPad)
        {
            ActivateMainMenuItem();
            return;
        }
        if (startPad >= 0)
        {
            AddDevice(startPad);
            OpenSelectedMode();
        }
    }

    private void ActivateMainMenuItem()
    {
        switch (mainMenuSelection)
        {
            case 0:
                ToggleLanguage();
                break;
            case 1:
                mode = Mode.Coop;
                SaveGameSelection();
                OpenSelectedMode();
                break;
            case 2:
                mode = Mode.Arena;
                SaveGameSelection();
                deathmatchSettingsOpen = true;
                deathmatchSelection = 0;
                break;
            case 3:
                mode = Mode.Horde;
                SaveGameSelection();
                OpenSelectedMode();
                break;
            case 4:
                ResetDisplayDraft();
                displaySettingsOpen = true;
                displaySelection = SettingsRow.Resolution;
                break;
            case 5:
                guideOpen = true;
                guidePage = 0;
                break;
            case 6:
                Exit();
                break;
        }
    }

    private void ToggleLanguage()
    {
        displayPreferences.Language = displayPreferences.Language == GameLanguage.German
            ? GameLanguage.English : GameLanguage.German;
        canvas.Language = displayPreferences.Language;
        displayPreferences.Save();
    }

    private void OpenSelectedMode()
    {
        if (mode == Mode.Horde)
        {
            hordeSettingsOpen = true;
            hordeSelection = 0;
            return;
        }
        if (devices.Count == 0)
            AddDevice(Input.KeyboardDevice);
        if (mode == Mode.Coop)
        {
            coopSettingsOpen = true;
            return;
        }
        if (DeathmatchRules.IsTeamMode(deathmatchMode))
        {
            deathmatchSettingsOpen = true;
            deathmatchSelection = 4;
            return;
        }
        StartConfiguredDeathmatch();
    }

    private void StartFromGuide()
    {
        if (playerNameEditorOpen || playerNamesOpen || displaySettingsOpen)
        {
            playerNameEditorOpen = false;
            playerNamesOpen = false;
            displaySettingsOpen = false;
        }
        if (coopSettingsOpen)
        {
            StartConfiguredCoop();
            return;
        }
        if (hordeSettingsOpen)
        {
            StartConfiguredHorde();
            return;
        }
        if (deathmatchSettingsOpen && teamSetupOpen)
        {
            if (TeamAssignmentsValid())
            {
                teamSetupLaunchPending = true;
                ConfirmTeamSetup();
            }
            return;
        }
        if (deathmatchSettingsOpen)
        {
            StartConfiguredDeathmatch();
            return;
        }
        OpenSelectedMode();
    }

    private void UpdateCoopSettings()
    {
        if (input.Press(Keys.Escape) || input.Press(Keys.Back) || input.Any(Buttons.B))
        {
            coopSettingsOpen = false;
            return;
        }
        int horizontal = input.Press(Keys.Right) || input.Any(Buttons.DPadRight) ? 1 :
            input.Press(Keys.Left) || input.Any(Buttons.DPadLeft) ? -1 : 0;
        if (horizontal != 0)
        {
            coopMission = (coopMission + horizontal + CoopCampaigns.Count) % CoopCampaigns.Count;
            SaveGameSelection();
        }

        var pointer = MouseOnScreen().ToPoint();
        if (input.Click)
        {
            if (InterfaceArt.CoopMissionPrevious.Contains(pointer))
            {
                coopMission = (coopMission + CoopCampaigns.Count - 1) % CoopCampaigns.Count;
                SaveGameSelection();
                return;
            }
            if (InterfaceArt.CoopMissionNext.Contains(pointer))
            {
                coopMission = (coopMission + 1) % CoopCampaigns.Count;
                SaveGameSelection();
                return;
            }
            if (InterfaceArt.CoopStartButton.Contains(pointer))
            {
                StartConfiguredCoop();
                return;
            }
            if (InterfaceArt.CoopBackButton.Contains(pointer))
            {
                coopSettingsOpen = false;
                return;
            }
        }
        if (input.Press(Keys.Enter) || input.Any(Buttons.A) || input.Any(Buttons.Start))
            StartConfiguredCoop();
    }

    private void StartConfiguredCoop()
    {
        if (devices.Count == 0)
            AddDevice(Input.KeyboardDevice);
        coopSettingsOpen = false;
        StartRun();
    }

    private void UpdateHordeSettings()
    {
        if (input.Press(Keys.Escape) || input.Press(Keys.Back) || input.Any(Buttons.B))
        {
            hordeSettingsOpen = false;
            return;
        }

        bool confirm = input.Press(Keys.Enter);
        for (int pad = 0; pad < Input.PadCount; pad++)
        {
            if (input.Press(pad, Buttons.Start))
            {
                AddDevice(pad);
                StartConfiguredHorde();
                return;
            }
            if (!input.Press(pad, Buttons.A))
                continue;
            if (devices.Contains(pad))
                confirm = true;
            else
                AddDevice(pad);
        }
        if (input.Press(Keys.Space) && !devices.Remove(Input.KeyboardDevice))
            AddDevice(Input.KeyboardDevice);

        hordeSelection = (hordeSelection + MenuDirection() + 4) % 4;
        int direction = input.Press(Keys.Left) || input.Any(Buttons.DPadLeft) ? -1 :
            input.Press(Keys.Right) || input.Any(Buttons.DPadRight) ? 1 : 0;
        if (input.Click)
        {
            var pointer = MouseOnScreen().ToPoint();
            for (int i = 0; i < 4; i++)
                if (InterfaceArt.HordeMenuRow(i).Contains(pointer))
                {
                    hordeSelection = i;
                    confirm = true;
                    if (i < 2)
                        direction = pointer.X < InterfaceArt.HordeMenuRow(i).Right - 90 ? -1 : 1;
                    break;
                }
        }
        if (hordeSelection < 2 && (direction != 0 || confirm))
        {
            if (hordeSelection == 0)
                displayPreferences.HordeFront = displayPreferences.HordeFront == HordeFront.East ? HordeFront.Surround : HordeFront.East;
            else
            {
                int limit = HordeLayout.MaxFighters - Math.Max(1, devices.Count);
                int current = HordeLayout.BotCount(displayPreferences.HordeBots, devices.Count);
                displayPreferences.HordeBots = direction == 0
                    ? (current + 1) % (limit + 1)
                    : Math.Clamp(current + direction, 0, limit);
            }
            displayPreferences.Save();
        }
        else if (confirm && hordeSelection == 2)
            StartConfiguredHorde();
        else if (confirm && hordeSelection == 3)
            hordeSettingsOpen = false;
    }

    private void StartConfiguredHorde()
    {
        mode = Mode.Horde;
        hordeSettingsOpen = false;
        SaveGameSelection();
        StartRun();
    }

    private void UpdateDeathmatchSettings()
    {
        if (input.Any(Buttons.Start))
        {
            StartConfiguredDeathmatch();
            return;
        }
        if (input.Press(Keys.Escape) || input.Press(Keys.Back) || input.Any(Buttons.B))
        {
            deathmatchSettingsOpen = false;
            return;
        }
        int vertical = MenuDirection();
        if (vertical != 0)
            deathmatchSelection = (deathmatchSelection + vertical + 6) % 6;

        var pointer = MouseOnScreen().ToPoint();
        if (input.Click)
        {
            for (int i = 0; i < 3; i++)
                if (InterfaceArt.DeathmatchOptionRow(i).Contains(pointer))
                    deathmatchSelection = i;
            if (InterfaceArt.DeathmatchBackButton.Contains(pointer))
            {
                deathmatchSettingsOpen = false;
                return;
            }
            if (InterfaceArt.DeathmatchStartButton.Contains(pointer))
            {
                StartConfiguredDeathmatch();
                return;
            }
            if (InterfaceArt.DeathmatchTeamButton.Contains(pointer) &&
                DeathmatchRules.IsTeamMode(deathmatchMode))
            {
                OpenTeamSetup(false);
                return;
            }
            int clickedRow = Array.FindIndex(Enumerable.Range(0, 3).ToArray(), i =>
                InterfaceArt.DeathmatchOptionRow(i).Contains(pointer));
            if (clickedRow >= 0)
            {
                deathmatchSelection = clickedRow;
                Rectangle row = InterfaceArt.DeathmatchOptionRow(clickedRow);
                if (pointer.X < row.Center.X - 80)
                    ChangeDeathmatchSetting(clickedRow, -1);
                else if (pointer.X > row.Center.X + 80)
                    ChangeDeathmatchSetting(clickedRow, 1);
                return;
            }
        }

        int horizontal = input.Press(Keys.Right) || input.Any(Buttons.DPadRight) ? 1 :
            input.Press(Keys.Left) || input.Any(Buttons.DPadLeft) ? -1 : 0;
        if (horizontal != 0 && deathmatchSelection < 3)
            ChangeDeathmatchSetting(deathmatchSelection, horizontal);

        if (input.Press(Keys.Enter) || input.Any(Buttons.A))
        {
            if (deathmatchSelection < 3)
                ChangeDeathmatchSetting(deathmatchSelection, 1);
            else if (deathmatchSelection == 3 && DeathmatchRules.IsTeamMode(deathmatchMode))
                OpenTeamSetup(false);
            else if (deathmatchSelection == 4)
                StartConfiguredDeathmatch();
            else if (deathmatchSelection == 5)
                deathmatchSettingsOpen = false;
        }
    }

    private void UpdateTeamSetup()
    {
        int playerCount = ArenaFighterCount;
        int actionCount = playerCount + 2;
        if (input.Any(Buttons.Start))
        {
            if (TeamAssignmentsValid())
            {
                teamSetupLaunchPending = true;
                ConfirmTeamSetup();
            }
            return;
        }
        if (input.Press(Keys.Escape) || input.Press(Keys.Back) || input.Any(Buttons.B))
        {
            teamSetupOpen = false;
            teamSetupLaunchPending = false;
            return;
        }
        int vertical = MenuDirection();
        if (vertical != 0)
            teamSetupSelection = (teamSetupSelection + vertical + actionCount) % actionCount;

        var pointer = MouseOnScreen().ToPoint();
        if (input.Click)
        {
            for (int slot = 0; slot < playerCount; slot++)
                for (int team = 0; team < 2; team++)
                    if (InterfaceArt.TeamCard(slot, team).Contains(pointer))
                {
                    teamSetupSelection = slot;
                    SetTeamAssignment(slot, team, playerCount);
                    return;
                }
            if (InterfaceArt.TeamConfirmButton.Contains(pointer))
            {
                ConfirmTeamSetup();
                return;
            }
            if (InterfaceArt.TeamBackButton.Contains(pointer))
            {
                teamSetupOpen = false;
                teamSetupLaunchPending = false;
                return;
            }
        }

        int horizontal = input.Press(Keys.Right) || input.Any(Buttons.DPadRight) ? 1 :
            input.Press(Keys.Left) || input.Any(Buttons.DPadLeft) ? -1 : 0;
        if (horizontal != 0 && teamSetupSelection < playerCount)
            SetTeamAssignment(teamSetupSelection, horizontal > 0 ? 1 : 0, playerCount);
        if (input.Press(Keys.Enter) || input.Any(Buttons.A))
        {
            if (teamSetupSelection < playerCount)
            {
                ToggleTeamAssignment(teamSetupSelection, playerCount);
            }
            else if (teamSetupSelection == playerCount)
                ConfirmTeamSetup();
            else
            {
                teamSetupOpen = false;
                teamSetupLaunchPending = false;
            }
        }
    }

    private void ConfirmTeamSetup()
    {
        if (teamSetupLaunchPending && !TeamAssignmentsValid())
            return;
        teamSetupOpen = false;
        if (teamSetupLaunchPending)
        {
            teamSetupLaunchPending = false;
            StartRun();
        }
        else
            deathmatchSelection = 3;
    }

    private void ToggleTeamAssignment(int slot, int playerCount)
    {
        int currentTeam = TeamAssignments[slot];
        if (Enumerable.Range(0, playerCount).Count(index => TeamAssignments[index] == currentTeam) <= 1)
            return;
        TeamAssignments[slot] = 1 - currentTeam;
    }

    private void SetTeamAssignment(int slot, int team, int playerCount)
    {
        int currentTeam = TeamAssignments[slot];
        if (currentTeam == team ||
            Enumerable.Range(0, playerCount).Count(index => TeamAssignments[index] == currentTeam) <= 1)
            return;
        TeamAssignments[slot] = team;
    }

    private void OpenTeamSetup(bool launchAfterConfirm)
    {
        if (devices.Count == 0)
            AddDevice(Input.KeyboardDevice);
        teamSetupOpen = true;
        teamSetupLaunchPending = launchAfterConfirm;
        teamSetupSelection = 0;
    }

    private MatchStart.Arena? ResolveArenaStart() =>
        MatchStart.Arena.Resolve(Math.Max(1, devices.Count), deathmatchMode, arena, arenaPlayers, TeamAssignments);

    private int ArenaFighterCount => DeathmatchRules.FighterCount(deathmatchMode, arenaPlayers, devices.Count);

    private bool TeamAssignmentsValid() => ResolveArenaStart() is not null;

    private void ChangeDeathmatchSetting(int setting, int direction)
    {
        if (setting == 0)
        {
            deathmatchMode = (DeathmatchMode)(((int)deathmatchMode + direction + Enum.GetValues<DeathmatchMode>().Length) %
                Enum.GetValues<DeathmatchMode>().Length);
            arenaPlayers = DeathmatchRules.NormalizePlayers(deathmatchMode, arenaPlayers);
            arena = ArenaRules.Normalize(arena, deathmatchMode);
        }
        else if (setting == 1)
            arena = ArenaRules.Cycle(arena, direction, deathmatchMode);
        else if (setting == 2)
            arenaPlayers = DeathmatchRules.NormalizePlayers(deathmatchMode,
                arenaPlayers + direction * (DeathmatchRules.IsTeamMode(deathmatchMode) ? 2 : 1));
        SaveGameSelection();
    }

    private void StartConfiguredDeathmatch()
    {
        if (devices.Count == 0) AddDevice(Input.KeyboardDevice);
        if (DeathmatchRules.IsTeamMode(deathmatchMode))
        {
            OpenTeamSetup(true);
            return;
        }
        deathmatchSettingsOpen = false;
        StartRun();
    }

    private void UpdateDisplaySettings()
    {
        if (playerNameEditorOpen)
        {
            UpdatePlayerNameEditor();
            return;
        }
        if (playerNamesOpen)
        {
            UpdatePlayerNames();
            return;
        }
        if (input.Press(Keys.Escape) || input.Any(Buttons.B))
        {
            ResetDisplayDraft();
            displaySettingsOpen = false;
            return;
        }

        int vertical = MenuDirection();
        if (vertical != 0)
            displaySelection = SettingsRows[((int)displaySelection + vertical + SettingsRows.Length) % SettingsRows.Length];

        int horizontal = input.Press(Keys.Right) || input.Any(Buttons.DPadRight) ? 1 :
            input.Press(Keys.Left) || input.Any(Buttons.DPadLeft) ? -1 : 0;
        if (horizontal != 0)
            ChangeSettingsRow(horizontal, activate: false);

        var pointer = MouseOnScreen().ToPoint();
        if (input.Click)
        {
            foreach (SettingsRow row in SettingsRows)
            {
                Rectangle bounds = InterfaceArt.DisplayOptionRow(row);
                if (!bounds.Contains(pointer))
                    continue;
                displaySelection = row;
                ChangeSettingsRow(pointer.X < bounds.Center.X ? -1 : 1, activate: true);
                return;
            }
        }

        if (horizontal == 0 && (input.Press(Keys.Enter) || input.Any(Buttons.A)))
            ChangeSettingsRow(1, activate: true);
    }

    private void ChangeSettingsRow(int direction, bool activate)
    {
        switch (displaySelection)
        {
            case SettingsRow.Resolution:
                SelectResolution(direction);
                break;
            case SettingsRow.Fullscreen:
                draftFullscreen = !draftFullscreen;
                break;
            case SettingsRow.PlayerNames when activate:
                playerNamesOpen = true;
                playerNameSelection = 0;
                break;
            case SettingsRow.CameraAngle:
                ChangeCameraAngle(direction * 5);
                break;
            case SettingsRow.MusicVolume:
                ChangeMusicVolume(direction * 5);
                break;
            case SettingsRow.BossShotGuides:
                displayPreferences.ShowBossShotGuides = !displayPreferences.ShowBossShotGuides;
                world.ShowBossShotGuides = displayPreferences.ShowBossShotGuides;
                displaySaveFailed = !displayPreferences.Save();
                break;
            case SettingsRow.Apply when activate:
                ApplyDisplayDraft();
                break;
            case SettingsRow.Back when activate:
                ResetDisplayDraft();
                displaySettingsOpen = false;
                break;
        }
    }

    private void ChangeCameraAngle(int delta)
    {
        int angle = Math.Clamp(displayPreferences.CameraAngleDegrees + delta, 45, 90);
        if (angle == displayPreferences.CameraAngleDegrees)
            return;
        displayPreferences.CameraAngleDegrees = angle;
        WeaponRig.CameraAngleDegrees = angle;
        displaySaveFailed = !displayPreferences.Save();
    }

    private void ChangeMusicVolume(int delta)
    {
        int volume = Math.Clamp(displayPreferences.MusicVolumePercent + delta, 0, 100);
        if (volume == displayPreferences.MusicVolumePercent)
            return;
        displayPreferences.MusicVolumePercent = volume;
        displaySaveFailed = !displayPreferences.Save();
    }

    private void SaveGameSelection()
    {
        displayPreferences.LastMode = (int)mode;
        displayPreferences.LastDeathmatchMode = (int)deathmatchMode;
        displayPreferences.LastArena = (int)arena;
        displayPreferences.LastArenaPlayers = arenaPlayers;
        displayPreferences.LastCoopMission = coopMission;
        displaySaveFailed = !displayPreferences.Save();
    }

    private void UpdatePlayerNames()
    {
        if (input.Press(Keys.Escape) || input.Any(Buttons.B))
        {
            playerNamesOpen = false;
            return;
        }
        int vertical = MenuDirection();
        if (vertical != 0)
            playerNameSelection = (playerNameSelection + vertical + 5) % 5;

        var pointer = MouseOnScreen().ToPoint();
        if (input.Click)
        {
            for (int row = 0; row < 5; row++)
            {
                if (!InterfaceArt.PlayerNameRow(row).Contains(pointer))
                    continue;
                playerNameSelection = row;
                if (row < 4)
                    OpenPlayerNameEditor(row);
                else
                    playerNamesOpen = false;
                break;
            }
        }

        if (!input.Press(Keys.Enter) && !input.Any(Buttons.A))
            return;
        if (playerNameSelection < 4)
            OpenPlayerNameEditor(playerNameSelection);
        else
            playerNamesOpen = false;
    }

    private void OpenPlayerNameEditor(int slot)
    {
        editingNameSlot = slot;
        editingName = displayPreferences.PlayerName(slot);
        nameKeyboardSelection = NameKeyboardKeys.Length - 1;
        playerNameEditorOpen = true;
    }

    private void HandleTextInput(object? sender, TextInputEventArgs args)
    {
        if (!playerNameEditorOpen || editingName.Length >= 10)
            return;
        char character = char.ToUpperInvariant(args.Character);
        if (character is >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or ' ')
            editingName += character;
    }

    private void UpdatePlayerNameEditor()
    {
        if (input.Press(Keys.Escape) || input.Any(Buttons.B))
        {
            playerNameEditorOpen = false;
            return;
        }
        if (input.Press(Keys.Back) && editingName.Length > 0)
            editingName = editingName[..^1];

        int horizontal = input.Press(Keys.Right) || input.Any(Buttons.DPadRight) ? 1 :
            input.Press(Keys.Left) || input.Any(Buttons.DPadLeft) ? -1 : 0;
        int vertical = input.Press(Keys.Down) || input.Any(Buttons.DPadDown) ? 1 :
            input.Press(Keys.Up) || input.Any(Buttons.DPadUp) ? -1 : 0;
        if (horizontal != 0)
            nameKeyboardSelection = (nameKeyboardSelection + horizontal + NameKeyboardKeys.Length) % NameKeyboardKeys.Length;
        if (vertical != 0)
            nameKeyboardSelection = (nameKeyboardSelection + vertical * 8 + NameKeyboardKeys.Length) % NameKeyboardKeys.Length;

        var pointer = MouseOnScreen().ToPoint();
        if (input.Click)
        {
            for (int index = 0; index < NameKeyboardKeys.Length; index++)
            {
                if (!InterfaceArt.NameKey(index).Contains(pointer))
                    continue;
                nameKeyboardSelection = index;
                ActivateNameKey();
                return;
            }
        }

        if (input.Press(Keys.Enter) || input.Any(Buttons.A))
            ActivateNameKey();
    }

    private void ActivateNameKey()
    {
        string key = NameKeyboardKeys[nameKeyboardSelection];
        if (key == "SAVE")
        {
            displayPreferences.SetPlayerName(editingNameSlot, editingName);
            displaySaveFailed = !displayPreferences.Save();
            playerNameEditorOpen = false;
        }
        else if (key == "DEL")
        {
            if (editingName.Length > 0)
                editingName = editingName[..^1];
        }
        else if (editingName.Length < 10)
            editingName += key == "SPACE" ? " " : key;
    }

    private void SelectResolution(int direction)
    {
        int next = (displayResolutionIndex + direction + displayResolutions.Length) % displayResolutions.Length;
        displayResolutionIndex = next;
    }

    private void ChangeFullscreen(bool fullscreen)
    {
        if (displayPreferences.Fullscreen == fullscreen)
            return;
        var previous = CopyDisplayPreferences();
        displayPreferences.Fullscreen = fullscreen;
        if (ApplyDisplayChange(previous))
        {
            appliedResolutionIndex = displayResolutionIndex;
            draftFullscreen = fullscreen;
        }
    }

    private void ApplyDisplayDraft()
    {
        if (displaySelectionIsApplied())
            return;
        var previous = CopyDisplayPreferences();
        DisplayResolution selectedResolution = displayResolutions[displayResolutionIndex];
        displayPreferences.Width = selectedResolution.Width;
        displayPreferences.Height = selectedResolution.Height;
        displayPreferences.Fullscreen = draftFullscreen;
        if (ApplyDisplayChange(previous))
            appliedResolutionIndex = displayResolutionIndex;
        else
            ResetDisplayDraft();
    }

    private bool displaySelectionIsApplied() =>
        displayResolutionIndex == appliedResolutionIndex && draftFullscreen == displayPreferences.Fullscreen;

    private void ResetDisplayDraft()
    {
        displayResolutionIndex = appliedResolutionIndex;
        draftFullscreen = displayPreferences.Fullscreen;
    }

    private DisplayPreferences CopyDisplayPreferences() => new()
    {
        Width = displayPreferences.Width,
        Height = displayPreferences.Height,
        Fullscreen = displayPreferences.Fullscreen
    };

    private bool ApplyDisplayChange(DisplayPreferences previous)
    {
        try
        {
            graphics.PreferredBackBufferWidth = displayPreferences.Width;
            graphics.PreferredBackBufferHeight = displayPreferences.Height;
            graphics.IsFullScreen = displayPreferences.Fullscreen;
            graphics.ApplyChanges();
            displaySaveFailed = !displayPreferences.Save();
            return true;
        }
        catch (Exception)
        {
            displayPreferences.Width = previous.Width;
            displayPreferences.Height = previous.Height;
            displayPreferences.Fullscreen = previous.Fullscreen;
            displayResolutionIndex = Array.FindIndex(displayResolutions, size =>
                size.Width == previous.Width && size.Height == previous.Height);
            appliedResolutionIndex = displayResolutionIndex;
            draftFullscreen = previous.Fullscreen;
            graphics.PreferredBackBufferWidth = previous.Width;
            graphics.PreferredBackBufferHeight = previous.Height;
            graphics.IsFullScreen = previous.Fullscreen;
            try { graphics.ApplyChanges(); }
            catch (Exception) { }
            displaySaveFailed = true;
            return false;
        }
    }

    private void AddDevice(int device)
    {
        if (devices.Count < Input.PadCount && !devices.Contains(device))
            devices.Add(device);
    }

    private int? NextCoopMission => run is { Level.Mode: Mode.Coop, Result: Result.Cleared } && !paused
        ? CoopCampaigns.Next(run.CoopMission) : null;

    private void StartRun(int? mission = null)
    {
        MatchStart? setup = run?.Setup;
        if (setup is null)
        {
            devices.RemoveAll(device => device >= 0 && !input.Connected(device));
            if (devices.Count == 0)
                devices.Add(Input.KeyboardDevice);
            setup = mode switch
            {
                Mode.Arena => ResolveArenaStart(),
                Mode.Horde => new MatchStart.Horde(devices.Count, displayPreferences.HordeBots, displayPreferences.HordeFront),
                _ => new MatchStart.Campaign(devices.Count, coopMission)
            };
            if (setup is null)
            {
                deathmatchSettingsOpen = true;
                OpenTeamSetup(true);
                return;
            }
        }
        else if (ControllerSlots.FirstMissing(devices, input.Connected) >= 0)
            return;

        if (mission is int next && setup is MatchStart.Campaign campaign)
            setup = campaign with { Mission = next };
        run = new Session(setup);
        if (setup is MatchStart.Arena)
            deathmatchScore.BeginMatch();
        if (setup is MatchStart.Horde)
        {
            hordeRecordAtStart = displayPreferences.BestHordeWave(run.HordeFront, devices.Count, run.Players.Count - devices.Count);
            hordeRecordSaveFailed = false;
        }
        coopTransitionRemaining = 0;
        foreach (var player in run.Players.Where(player => !player.Bot && player.Slot < 4))
            player.Name = displayPreferences.PlayerName(player.Slot);
        run.MuzzleLocator = models.LocateWeaponMuzzle;
        Resume();
    }


    private void Resume()
    {
        paused = false;
        disconnected = false;
        disconnectedSlot = -1;
        IsMouseVisible = false;
    }

    private void UpdateOverlay()
    {
        int items = paused ? 3 : 2;
        selected = (selected + MenuDirection() + items) % items;
        if (paused && input.Pause)
        {
            if (!disconnected) Resume();
            return;
        }
        if (input.Any(Buttons.B) || (!paused && input.Press(Keys.Escape)))
        {
            if (paused && !disconnected)
                Resume();
            else
                ReturnToLobby();
            return;
        }

        bool confirm = input.Press(Keys.Enter) || input.Any(Buttons.A) || (!paused && input.Any(Buttons.Start));
        if (input.Click)
        {
            var pointer = MouseOnScreen().ToPoint();
            for (int i = 0; i < items; i++)
                if (InterfaceArt.ModalRow(i).Contains(pointer))
                {
                    selected = i;
                    confirm = true;
                    break;
                }
        }
        if (!confirm)
            return;

        if (paused && selected == 0)
        {
            if (!disconnected) Resume();
        }
        else if (selected == items - 1)
            ReturnToLobby();
        else if (NextCoopMission is int nextMission)
        {
            if (!disconnected) StartRun(nextMission);
        }
        else
            StartRun();
    }

    private void ReturnToLobby()
    {
        bool wasDeathmatch = run?.Level.Mode == Mode.Arena;
        bool wasHorde = run?.Level.Mode == Mode.Horde;
        run = null;
        paused = false;
        IsMouseVisible = true;
        if (wasDeathmatch)
        {
            mode = Mode.Arena;
            deathmatchSettingsOpen = true;
            teamSetupOpen = false;
            teamSetupLaunchPending = false;
            deathmatchSelection = 0;
        }
        if (wasHorde)
        {
            mode = Mode.Horde;
            hordeSettingsOpen = true;
            hordeSelection = 2;
        }
    }

    private int MenuDirection()
    {
        if (input.Press(Keys.Down) || input.Press(Keys.S) || input.Any(Buttons.DPadDown)) return 1;
        if (input.Press(Keys.Up) || input.Press(Keys.W) || input.Any(Buttons.DPadUp)) return -1;
        return 0;
    }

    private Rectangle PresentationBounds()
    {
        var size = GraphicsDevice.PresentationParameters;
        float scale = Math.Min(size.BackBufferWidth / (float)Camera.Width, size.BackBufferHeight / (float)Camera.Height);
        int width = Math.Max(1, (int)(Camera.Width * scale));
        int height = Math.Max(1, (int)(Camera.Height * scale));
        return new Rectangle((size.BackBufferWidth - width) / 2, (size.BackBufferHeight - height) / 2, width, height);
    }

    [DllImport("SDL2", EntryPoint = "SDL_GL_GetDrawableSize", CallingConvention = CallingConvention.Cdecl)]
    private static extern void GetDrawableSize(IntPtr window, out int width, out int height);

    private void SyncFullscreenBackBuffer()
    {
        var buffer = GraphicsDevice.PresentationParameters;
        if (!OperatingSystem.IsWindows() || !buffer.IsFullScreen)
            return;

        // DesktopGL can keep the requested size after ApplyChanges even though
        // the borderless OpenGL surface still has the monitor's native size.
        GetDrawableSize(Window.Handle, out int width, out int height);
        if (width > 0 && height > 0)
        {
            buffer.BackBufferWidth = width;
            buffer.BackBufferHeight = height;
        }
    }

    private Vector2 MouseOnScreen()
    {
        var output = PresentationBounds();
        var window = Window.ClientBounds;
        var buffer = GraphicsDevice.PresentationParameters;
        Vector2 display = input.MousePosition * new Vector2(buffer.BackBufferWidth / (float)Math.Max(1, window.Width),
            buffer.BackBufferHeight / (float)Math.Max(1, window.Height));
        return (display - output.Location.ToVector2()) * new Vector2(Camera.Width / (float)output.Width,
            Camera.Height / (float)output.Height);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(screen);
        GraphicsDevice.Clear(run is null ? WorldArt.Ink : new Color(40, 51, 63));
        if (run is null)
        {
            if (playerNameEditorOpen)
                ui.PlayerNameEditor(editingNameSlot, editingName, NameKeyboardKeys, nameKeyboardSelection);
            else if (playerNamesOpen)
                ui.PlayerNames(displayPreferences.PlayerNames, playerNameSelection, displaySaveFailed);
            else if (displaySettingsOpen)
                ui.DisplaySettings(displayResolutions[displayResolutionIndex], draftFullscreen,
                    displayPreferences.PlayerNames, displayPreferences.CameraAngleDegrees,
                    displayPreferences.MusicVolumePercent, displayPreferences.ShowBossShotGuides,
                    displaySelection, displaySaveFailed, !displaySelectionIsApplied());
            else if (deathmatchSettingsOpen && teamSetupOpen)
                ui.TeamSetup(deathmatchMode, devices,
                    ArenaFighterCount,
                    TeamAssignments, teamSetupSelection, teamSetupLaunchPending, TeamAssignmentsValid(),
                    (float)gameTime.ElapsedGameTime.TotalSeconds);
            else if (deathmatchSettingsOpen)
                ui.DeathmatchSettings(deathmatchMode, ArenaFighterCount, arena, deathmatchSelection);
            else if (coopSettingsOpen)
                ui.CoopSettings(coopMission);
            else if (hordeSettingsOpen)
            {
                int bots = HordeLayout.BotCount(displayPreferences.HordeBots, devices.Count);
                int record = displayPreferences.BestHordeWave(displayPreferences.HordeFront, Math.Max(1, devices.Count), bots);
                ui.HordeSettings(devices, bots, displayPreferences.HordeFront, hordeSelection, record);
            }
            else if (guideOpen)
                ui.Guide(guidePage);
            else
                ui.Lobby(mode, devices, deathmatchMode, arenaPlayers, arena, mainMenuSelection, displayPreferences.HordeBots,
                    gameTime.TotalGameTime.TotalSeconds);
        }
        else
        {
            world.Draw(run, devices);
            bool overlay = paused || run.Result != Result.Playing;
            ui.Hud(run, !overlay && devices.Contains(Input.KeyboardDevice) ? MouseOnScreen() : null);
            if (overlay)
                ui.Overlay(run, paused, selected, disconnectedSlot, NextCoopMission, coopTransitionRemaining,
                    hordeRecordAtStart, hordeRecordSaveFailed);
        }
        SyncFullscreenBackBuffer();
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        canvas.Batch.Begin(samplerState: SamplerState.LinearClamp);
        canvas.Batch.Draw(screen, PresentationBounds(), Color.White);
        canvas.Batch.End();
    }
}
