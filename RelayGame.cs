using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace VoidRelay;

internal sealed class RelayGame : Game
{
    private readonly GraphicsDeviceManager graphics;
    private readonly Input input = new();
    private readonly List<int> devices = [];
    private Canvas canvas = null!;
    private ArcadeAudio audio = null!;
    private WorldArt world = null!;
    private BlockbenchRenderer models = null!;
    private InterfaceArt ui = null!;
    private RenderTarget2D screen = null!;
    private Mode mode;
    private DeathmatchMode deathmatchMode;
    private int arenaPlayers = 4;
    private Session? run;
    private bool paused;
    private bool disconnected;
    private int selected;

    public RelayGame()
    {
        graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 1280,
            PreferredBackBufferHeight = 720,
            HardwareModeSwitch = false,
            GraphicsProfile = GraphicsProfile.Reach
        };
        Window.Title = "Void Relay";
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1d / 60);
    }

    protected override void LoadContent()
    {
        canvas = new Canvas(GraphicsDevice);
        audio = new ArcadeAudio();
        models = new BlockbenchRenderer(GraphicsDevice);
        world = new WorldArt(canvas, models);
        ui = new InterfaceArt(canvas);
        screen = new RenderTarget2D(GraphicsDevice, Camera.Width, Camera.Height, false,
            SurfaceFormat.Color, DepthFormat.Depth24Stencil8, 0, RenderTargetUsage.PreserveContents);
    }

    protected override void UnloadContent()
    {
        screen.Dispose();
        models.Dispose();
        audio.Dispose();
        canvas.Dispose();
    }

    protected override void Update(GameTime gameTime)
    {
        input.Poll();
        if (input.Press(Keys.F11))
            graphics.ToggleFullScreen();
        if (input.Press(Keys.F) || input.Any(Buttons.X))
            audio.Muted = !audio.Muted;

        if (run is null)
        {
            UpdateLobby();
            return;
        }

        bool missingPad = devices.Any(device => device >= 0 && !input.Connected(device));
        if (missingPad && !disconnected && run.Result == Result.Playing)
        {
            paused = true;
            selected = 0;
            IsMouseVisible = true;
        }
        disconnected = missingPad;

        if (run.Result != Result.Playing || paused)
        {
            UpdateOverlay();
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
            if (player.Device is int device)
                controls[player.Slot] = input.Read(device, mouseWorld, player.Position);

        run.Update((float)gameTime.ElapsedGameTime.TotalSeconds, controls);
        audio.Play(run.Fx.Sounds, gameTime.TotalGameTime.TotalSeconds);
        run.Fx.Sounds.Clear();
        if (run.Result != Result.Playing)
        {
            selected = 0;
            IsMouseVisible = true;
        }
    }

    private void UpdateLobby()
    {
        if (input.Press(Keys.Escape))
        {
            Exit();
            return;
        }
        int startPad = -1;
        devices.RemoveAll(device => device >= 0 && !input.Connected(device));
        for (int pad = 0; pad < Input.PadCount; pad++)
        {
            if (input.Press(pad, Buttons.A)) AddDevice(pad);
            if (input.Press(pad, Buttons.B)) devices.Remove(pad);
            if (input.Press(pad, Buttons.Start)) startPad = pad;
        }
        if (input.Press(Keys.Space) && !devices.Remove(Input.KeyboardDevice))
            AddDevice(Input.KeyboardDevice);

        var pointer = MouseOnScreen().ToPoint();
        if (MenuDirection() != 0)
            mode = mode == Mode.Coop ? Mode.Arena : Mode.Coop;
        int horizontal = input.Press(Keys.Right) || input.Any(Buttons.DPadRight) ? 1 :
            input.Press(Keys.Left) || input.Any(Buttons.DPadLeft) ? -1 : 0;
        if (mode == Mode.Arena && horizontal != 0)
        {
            deathmatchMode = (DeathmatchMode)(((int)deathmatchMode + horizontal + Enum.GetValues<DeathmatchMode>().Length) %
                Enum.GetValues<DeathmatchMode>().Length);
            arenaPlayers = DeathmatchRules.NormalizePlayers(deathmatchMode, arenaPlayers);
        }
        if (mode == Mode.Arena)
        {
            int countChange = input.Press(Keys.PageUp) || input.Any(Buttons.RightShoulder) ? 1 :
                input.Press(Keys.PageDown) || input.Any(Buttons.LeftShoulder) ? -1 : 0;
            if (countChange != 0)
                arenaPlayers = DeathmatchRules.NormalizePlayers(deathmatchMode,
                    arenaPlayers + countChange * (deathmatchMode == DeathmatchMode.Team ? 2 : 1));
        }
        if (input.Click)
        {
            if (InterfaceArt.CoopCard.Contains(pointer)) mode = Mode.Coop;
            if (InterfaceArt.ArenaCard.Contains(pointer)) mode = Mode.Arena;
        }
        if (input.Press(Keys.Enter) || startPad >= 0 || (input.Click && InterfaceArt.StartButton.Contains(pointer)))
        {
            if (startPad >= 0) AddDevice(startPad);
            if (devices.Count == 0) AddDevice(Input.KeyboardDevice);
            StartRun();
        }
    }

    private void AddDevice(int device)
    {
        if (devices.Count < Input.PadCount && !devices.Contains(device))
            devices.Add(device);
    }

    private void StartRun()
    {
        devices.RemoveAll(device => device >= 0 && !input.Connected(device));
        if (devices.Count == 0)
            devices.Add(Input.KeyboardDevice);
        run = new Session(mode, devices, deathmatchMode, arenaPlayers);
        run.MuzzleLocator = models.LocateWeaponMuzzle;
        Resume();
    }

    private void Resume()
    {
        paused = false;
        disconnected = false;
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
        else
            StartRun();
    }

    private void ReturnToLobby()
    {
        run = null;
        paused = false;
        IsMouseVisible = true;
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
            ui.Lobby(mode, devices, deathmatchMode, arenaPlayers,
                gameTime.TotalGameTime.TotalSeconds, audio.Muted || !audio.Available);
        else
        {
            world.Draw(run);
            bool overlay = paused || run.Result != Result.Playing;
            ui.Hud(run, !overlay && devices.Contains(Input.KeyboardDevice) ? MouseOnScreen() : null);
            if (overlay)
                ui.Overlay(run, paused, selected, audio.Muted || !audio.Available, disconnected);
        }
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        canvas.Batch.Begin(samplerState: SamplerState.LinearClamp);
        canvas.Batch.Draw(screen, PresentationBounds(), Color.White);
        canvas.Batch.End();
    }
}
