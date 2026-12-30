using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace VoidRelay;

internal sealed class MissionScore(string filePrefix) : IDisposable
{
    private const float MixVolume = .22f;
    private const float FadeSeconds = 1.05f;
    private readonly Dictionary<ScoreCue, Track?> tracks = [];

    public void Update(ScoreCue? desired, float dt, float userVolume)
    {
        float targetVolume = MixVolume * Math.Clamp(userVolume, 0, 1);
        Track? next = targetVolume > 0 && desired is ScoreCue cue ? Find(cue) ?? Find(ScoreCue.Exploration) : null;
        if (next is { Voice.State: SoundState.Stopped })
        {
            next.Voice.Volume = 0;
            next.Voice.Play();
        }

        float step = MixVolume * dt / FadeSeconds;
        foreach (Track? track in tracks.Values)
        {
            if (track is not { Voice.State: SoundState.Playing })
                continue;
            if (track == next && targetVolume > 0)
                track.Voice.Volume = MoveTowards(track.Voice.Volume, targetVolume, step);
            else
            {
                track.Voice.Volume = Math.Max(0, track.Voice.Volume - step);
                if (track.Voice.Volume == 0)
                    track.Voice.Stop();
            }
        }
    }

    private static float MoveTowards(float current, float target, float step) =>
        current < target ? Math.Min(current + step, target) : Math.Max(current - step, target);

    private Track? Find(ScoreCue cue)
    {
        if (tracks.TryGetValue(cue, out Track? existing))
            return existing;
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Music", $"{filePrefix}-{cue}.wav");
        Track? track = null;
        if (File.Exists(path))
        {
            SoundEffect? clip = null;
            try
            {
                using var stream = File.OpenRead(path);
                clip = SoundEffect.FromStream(stream);
                var voice = clip.CreateInstance();
                voice.IsLooped = true;
                track = new Track(clip, voice);
            }
            catch (Exception error) when (error is IOException or ArgumentException or NotSupportedException or
                InvalidOperationException or NoAudioHardwareException)
            {
                clip?.Dispose();
                Debug.WriteLine($"Skipping soundtrack {path}: {error.Message}");
            }
        }
        tracks.Add(cue, track);
        return track;
    }

    public void Dispose()
    {
        foreach (Track? track in tracks.Values)
            if (track is not null)
            {
                track.Voice.Dispose();
                track.Clip.Dispose();
            }
    }

    private sealed record Track(SoundEffect Clip, SoundEffectInstance Voice);
}
