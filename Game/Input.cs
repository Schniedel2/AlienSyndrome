using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace VoidRelay;

internal readonly record struct Controls(Vector2 Move, Vector2 Aim, bool Fire, float Zoom, bool Ping, bool Interact = false);

internal sealed class Input
{
    public const int KeyboardDevice = -1;
    public const int PadCount = 4;
    private readonly GamePadState[] pads = new GamePadState[PadCount];
    private readonly GamePadState[] previousPads = new GamePadState[PadCount];
    private KeyboardState keys, previousKeys;
    private MouseState mouse, previousMouse;

    public void Poll()
    {
        previousKeys = keys;
        keys = Keyboard.GetState();
        previousMouse = mouse;
        mouse = Mouse.GetState();
        Array.Copy(pads, previousPads, PadCount);
        for (int i = 0; i < PadCount; i++)
            pads[i] = GamePad.GetState((PlayerIndex)i, GamePadDeadZone.Circular);
    }

    public bool Press(Keys key) => keys.IsKeyDown(key) && previousKeys.IsKeyUp(key);
    public bool Press(int pad, Buttons button) => pads[pad].IsConnected &&
        pads[pad].IsButtonDown(button) && previousPads[pad].IsButtonUp(button);
    public bool Any(Buttons button) => Enumerable.Range(0, PadCount).Any(pad => Press(pad, button));
    public bool Connected(int pad) => pads[pad].IsConnected;
    public bool Pause => Press(Keys.Escape) || Press(Keys.P) || Any(Buttons.Start);
    public Vector2 MousePosition => new(mouse.X, mouse.Y);
    public bool Click => mouse.LeftButton == ButtonState.Pressed && previousMouse.LeftButton == ButtonState.Released;

    public Controls Read(int device, Vector2 mouseWorld, Vector2 position)
    {
        if (device == KeyboardDevice)
        {
            var move = new Vector2(Axis(Keys.D, Keys.A), Axis(Keys.S, Keys.W));
            return new Controls(Geometry.Limit(move), Geometry.Unit(mouseWorld - position),
                mouse.LeftButton == ButtonState.Pressed || keys.IsKeyDown(Keys.LeftControl),
                Axis(Keys.E, Keys.Q), Press(Keys.H), Press(Keys.E));
        }

        var pad = pads[device];
        return new Controls(
            pad.ThumbSticks.Left * new Vector2(1, -1),
            pad.ThumbSticks.Right * new Vector2(1, -1),
            pad.Triggers.Right > .28f || pad.IsButtonDown(Buttons.RightShoulder),
            (pad.IsButtonDown(Buttons.LeftShoulder) ? 1f : 0f) - pad.Triggers.Left,
            Press(device, Buttons.Y), Press(device, Buttons.A));
    }

    private int Axis(Keys positive, Keys negative) =>
        (keys.IsKeyDown(positive) ? 1 : 0) - (keys.IsKeyDown(negative) ? 1 : 0);
}
