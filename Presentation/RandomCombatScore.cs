using System.Diagnostics;
using Microsoft.Xna.Framework.Audio;

namespace VoidRelay;

internal sealed class RandomCombatScore : IDisposable
{
    private const float MixVolume = .22f;
    private const float FadeSeconds = 1.05f;
    private readonly string[] paths = Directory.Exists(Path.Combine(AppContext.BaseDirectory, "Content", "Music"))
        ? Directory.EnumerateFiles(Path.Combine(AppContext.BaseDirectory, "Content", "Music"), "*.wav")
            .Where(path => Path.GetFileNameWithoutExtension(path).Contains("-Combat", StringComparison.OrdinalIgnoreCase) ||
                Path.GetFileNameWithoutExtension(path).Contains("-Boss", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray()
        : [];
    private SoundEffect? clip;
    private SoundEffectInstance? voice;

    public void BeginMatch()
    {
        DisposeTrack();
        if (paths.Length == 0)
            return;

        string path = paths[Random.Shared.Next(paths.Length)];
        try
        {
            using var stream = File.OpenRead(path);
            clip = SoundEffect.FromStream(stream);
            voice = clip.CreateInstance();
            voice.IsLooped = true;
            voice.Volume = 0;
        }
        catch (Exception error) when (error is IOException or ArgumentException or NotSupportedException or
            InvalidOperationException or NoAudioHardwareException)
        {
            Debug.WriteLine($"Skipping deathmatch soundtrack {path}: {error.Message}");
            DisposeTrack();
        }
    }

    public void Update(bool active, float dt, float userVolume)
    {
        if (voice is null)
            return;

        float target = active ? MixVolume * Math.Clamp(userVolume, 0, 1) : 0;
        float step = MixVolume * Math.Max(0, dt) / FadeSeconds;
        if (target > 0 && voice.State == SoundState.Stopped)
            voice.Play();
        voice.Volume = voice.Volume < target
            ? Math.Min(voice.Volume + step, target)
            : Math.Max(voice.Volume - step, target);
        if (voice.Volume <= 0 && target <= 0 && voice.State == SoundState.Playing)
            voice.Stop();
    }

    public void Dispose()
    {
        DisposeTrack();
    }

    private void DisposeTrack()
    {
        voice?.Dispose();
        clip?.Dispose();
        voice = null;
        clip = null;
    }
}
