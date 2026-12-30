using System.Text.Json;
using Microsoft.Xna.Framework.Graphics;

namespace VoidRelay;

internal enum GameLanguage { German, English }

internal readonly record struct DisplayResolution(int Width, int Height)
{
    public string Label => $"{Width} X {Height}";
}

internal readonly record struct HordeRecord(HordeFront Front, int Humans, int Bots, int Waves)
{
    public bool Matches(HordeFront front, int humans, int bots) => Front == front && Humans == humans && Bots == bots;
}

internal sealed class DisplayPreferences
{
    private static readonly DisplayResolution[] Presets =
    [
        new(640, 360), new(800, 450), new(960, 540), new(1280, 720),
        new(1600, 900), new(1920, 1080), new(2560, 1440), new(3840, 2160)
    ];
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public int Width { get; set; } = 1280;
    public int Height { get; set; } = 720;
    public bool Fullscreen { get; set; }
    public GameLanguage Language { get; set; } = GameLanguage.German;
    public string[] PlayerNames { get; set; } = ["P1", "P2", "P3", "P4"];
    public int CameraAngleDegrees { get; set; } = 60;
    public int MusicVolumePercent { get; set; } = 100;
    public bool ShowBossShotGuides { get; set; }
    public int LastMode { get; set; }
    public int LastDeathmatchMode { get; set; }
    public int LastArena { get; set; }
    public int LastArenaPlayers { get; set; } = 4;
    public int LastCoopMission { get; set; }
    public int HordeBots { get; set; } = 1;
    public HordeFront HordeFront { get; set; }
    public List<HordeRecord> HordeRecords { get; set; } = [];

    public int BestHordeWave(HordeFront front, int humans, int bots) => HordeRecords
        .Where(record => record.Matches(front, humans, bots)).Select(record => record.Waves).DefaultIfEmpty(0).Max();

    public bool TrySetHordeRecord(HordeFront front, int humans, int bots, int waves)
    {
        if (waves <= 0 || waves <= BestHordeWave(front, humans, bots))
            return false;

        HordeRecords.RemoveAll(record => record.Matches(front, humans, bots));
        HordeRecords.Add(new HordeRecord(front, humans, bots, waves));
        return true;
    }

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VoidRelay", "settings.json");

    public static DisplayPreferences Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return new DisplayPreferences();
            var preferences = JsonSerializer.Deserialize<DisplayPreferences>(File.ReadAllText(SettingsPath), JsonOptions)
                ?? new DisplayPreferences();
            preferences.NormalizePlayerNames();
            if (!Enum.IsDefined(preferences.Language))
                preferences.Language = GameLanguage.German;
            preferences.CameraAngleDegrees = Math.Clamp(preferences.CameraAngleDegrees, 45, 90);
            preferences.MusicVolumePercent = Math.Clamp(preferences.MusicVolumePercent, 0, 100);
            preferences.LastMode = Math.Clamp(preferences.LastMode, 0, (int)Mode.Horde);
            preferences.LastDeathmatchMode = Math.Clamp(preferences.LastDeathmatchMode, 0,
                Enum.GetValues<DeathmatchMode>().Length - 1);
            preferences.LastArena = Math.Clamp(preferences.LastArena, 0, Enum.GetValues<ArenaKind>().Length - 1);
            preferences.LastArenaPlayers = Math.Clamp(preferences.LastArenaPlayers, 2, DeathmatchRules.MaxPlayers);
            preferences.LastCoopMission = Math.Clamp(preferences.LastCoopMission, 0, CoopCampaigns.Count - 1);
            preferences.HordeBots = Math.Clamp(preferences.HordeBots, 0, HordeLayout.MaxFighters - 1);
            if (!Enum.IsDefined(preferences.HordeFront))
                preferences.HordeFront = HordeFront.Surround;
            preferences.HordeRecords ??= [];
            return preferences;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            return new DisplayPreferences();
        }
    }

    public bool Save()
    {
        string? temporary = null;
        try
        {
            string directory = Path.GetDirectoryName(SettingsPath)!;
            Directory.CreateDirectory(directory);
            temporary = SettingsPath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, JsonOptions));
            File.Move(temporary, SettingsPath, true);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            try
            {
                if (temporary is not null && File.Exists(temporary))
                    File.Delete(temporary);
            }
            catch (Exception) { }
            return false;
        }
    }

    public string PlayerName(int slot)
    {
        NormalizePlayerNames();
        return PlayerNames[slot];
    }

    public void SetPlayerName(int slot, string name)
    {
        NormalizePlayerNames();
        PlayerNames[slot] = NormalizeName(name, slot);
    }

    private void NormalizePlayerNames()
    {
        var saved = PlayerNames ?? [];
        PlayerNames = Enumerable.Range(0, 4)
            .Select(slot => NormalizeName(slot < saved.Length ? saved[slot] : "", slot)).ToArray();
    }

    private static string NormalizeName(string? value, int slot)
    {
        var characters = (value ?? "").Trim().ToUpperInvariant()
            .Where(character => character is >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or ' ')
            .Take(10).ToArray();
        string normalized = new string(characters);
        while (normalized.Contains("  ", StringComparison.Ordinal))
            normalized = normalized.Replace("  ", " ", StringComparison.Ordinal);
        normalized = normalized.Trim();
        return normalized.Length == 0 ? $"P{slot + 1}" : normalized;
    }

    public static DisplayResolution[] AvailableResolutions(GraphicsAdapter adapter)
    {
        // Keep the full set of common output sizes available. MonoGame can report only
        // the currently active mode on some Windows display drivers, which hid 4K even
        // on capable monitors. Fullscreen mode switching remains handled by ApplyChanges.
        var desktop = adapter.CurrentDisplayMode;
        return Presets.Append(new DisplayResolution(desktop.Width, desktop.Height))
            .Distinct()
            .OrderBy(size => size.Width * (long)size.Height)
            .ThenBy(size => size.Width)
            .ToArray();
    }
}
