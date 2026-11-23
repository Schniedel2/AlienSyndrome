using Microsoft.Xna.Framework.Audio;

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

    public void Play(IEnumerable<Cue> cues, double time)
    {
        if (Muted || !Available)
            return;
        foreach (Cue cue in cues)
        {
            if (lastPlayed.TryGetValue(cue, out double last) && time - last < .075)
                continue;
            lastPlayed[cue] = time;
            var variants = sounds[cue];
            if (variants.Length == 0)
                continue;
            int variation = Random.Shared.Next(variants.Length);
            variants[variation].Play(cue == Cue.Impact ? .19f : .29f,
                Random.Shared.NextSingle() * .12f - .06f, Random.Shared.NextSingle() * .2f - .1f);
        }
    }

    private static SoundEffect[] LoadVariants(Cue cue)
    {
        string name = cue switch
        {
            Cue.Pulse => "FireLaser",
            Cue.Scatter => "Scatter",
            Cue.Rail => "Rail",
            Cue.Flame => "Flame",
            Cue.Flamethrower => "Flamethrower",
            Cue.Impact => "Impact",
            Cue.Blast => "Explosion",
            Cue.Pickup => "Pickup",
            Cue.Gate => "Gate",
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
