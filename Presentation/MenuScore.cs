using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace VoidRelay;

internal sealed class MenuScore : IDisposable
{
    private const float MixVolume = .22f;
    private const float FadeSeconds = 1.05f;
    private readonly SoundEffect? clip;
    private readonly SoundEffectInstance? voice;

    public MenuScore()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Music", "AlienSyndrome-Intro.wav");
        if (!File.Exists(path))
            return;
        try
        {
            using var stream = File.OpenRead(path);
            clip = SoundEffect.FromStream(stream);
            voice = clip.CreateInstance();
            voice.IsLooped = true;
        }
        catch (Exception error) when (error is IOException or ArgumentException or NotSupportedException or
            InvalidOperationException or NoAudioHardwareException)
        {
            clip?.Dispose();
            Debug.WriteLine($"Skipping menu soundtrack {path}: {error.Message}");
        }
    }

    public void Update(bool desired, float dt, float userVolume)
    {
        if (voice is null)
            return;
        float targetVolume = MixVolume * Math.Clamp(userVolume, 0, 1);
        bool audible = desired && targetVolume > 0;
        if (audible && voice.State == SoundState.Stopped)
        {
            voice.Volume = 0;
            voice.Play();
        }

        float step = MixVolume * dt / FadeSeconds;
        if (voice.State != SoundState.Playing)
            return;
        if (audible)
            voice.Volume = voice.Volume < targetVolume
                ? Math.Min(voice.Volume + step, targetVolume)
                : Math.Max(voice.Volume - step, targetVolume);
        else
        {
            voice.Volume = Math.Max(0, voice.Volume - step);
            if (voice.Volume == 0)
                voice.Stop();
        }
    }

    public void Dispose()
    {
        voice?.Dispose();
        clip?.Dispose();
    }
}
