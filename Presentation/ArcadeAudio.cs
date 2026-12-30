using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework;

namespace VoidRelay;

internal sealed class ArcadeAudio : IDisposable
{
    private readonly Dictionary<Cue, SoundEffect[]> sounds = [];
    private readonly Dictionary<Cue, double> lastPlayed = [];
    public bool Muted { get; set; }
    public bool Available { get; private set; }

    public ArcadeAudio()
    {
        try
        {
            foreach (Cue cue in Enum.GetValues<Cue>())
                sounds.Add(cue, LoadVariants(cue));
            Available = true;
        }
        catch (Exception ex) when (ex is NoAudioHardwareException or InvalidOperationException or DllNotFoundException)
        {
            Available = false;
        }
    }

    public void Play(IEnumerable<SoundEvent> cues, double time, Camera camera)
    {
        if (Muted || !Available)
            return;
        foreach (SoundEvent soundEvent in cues)
        {
            Cue cue = soundEvent.Cue;
            if (lastPlayed.TryGetValue(cue, out double last) && time - last < .075)
                continue;
            lastPlayed[cue] = time;
            var variants = sounds[cue];
            if (variants.Length == 0)
                continue;
            int variation = Random.Shared.Next(variants.Length);
            float volume = cue == Cue.Impact ? .19f : cue is Cue.ReactorZap or Cue.ReactorDischarge ? .42f :
                cue is Cue.SteamVent or Cue.ToxicVent or Cue.ReactorCharge ? .34f : .29f;
            float pan = 0;
            if (soundEvent.Position is Vector2 position)
            {
                Vector2 screen = camera.ToScreen(position);
                float dx = (screen.X - Camera.ScreenCenter.X) / (Camera.Width * .5f);
                float dy = (screen.Y - Camera.ScreenCenter.Y) / (Camera.Height * .5f);
                float distance = MathF.Sqrt(dx * dx + dy * dy);
                // The screen center is the listener. Sounds remain audible off-screen,
                // while falling away smoothly with distance; screen X controls stereo pan.
                volume *= 1 / (1 + distance * 1.35f + distance * distance * .65f);
                pan = Math.Clamp(dx, -1, 1);
            }
            variants[variation].Play(volume,
                Random.Shared.NextSingle() * .12f - .06f, pan);
        }
    }

    private static SoundEffect[] LoadVariants(Cue cue)
    {
        string name = cue switch
        {
            Cue.Pulse => "FireLaser",
            Cue.Burst => "Burst",
            Cue.Scatter => "Scatter",
            Cue.Rail => "Rail",
            Cue.Flamethrower => "Flamethrower",
            Cue.Arc => "Arc",
            Cue.Rocket => "Rocket",
            Cue.Spore => "Spore",
            Cue.Grenade => "Grenade",
            Cue.LaserMinigun => "LaserMinigun",
            Cue.Impact => "Impact",
            Cue.Blast => "Explosion",
            Cue.Pickup => "Pickup",
            Cue.Gate => "Gate",
            Cue.Alarm => "Alarm",
            Cue.SteamVent => "SteamVent",
            Cue.ToxicVent => "ToxicVent",
            Cue.ReactorCharge => "ReactorCharge",
            Cue.ReactorZap => "ReactorZap",
            Cue.ReactorDischarge => "ReactorDischarge",
            _ => "Alarm"
        };
        return Enumerable.Range(1, 3)
            .Select(index => SoundEffect.FromStream(File.OpenRead(
                Path.Combine(AppContext.BaseDirectory, "Content", "Audio", $"{name}-{index:00}.wav"))))
            .ToArray();
    }

    public void Dispose()
    {
        foreach (var variation in sounds.Values)
            foreach (var sound in variation)
                sound.Dispose();
    }
}
