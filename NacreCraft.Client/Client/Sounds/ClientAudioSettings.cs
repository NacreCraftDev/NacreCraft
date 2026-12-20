using System.Text.Json;
using NacreCraft.Registry;

namespace NacreCraft.Client.Sounds;

//ClientAudioSettings per-category volume state, maps to the sound sliders of vanilla Options
//MasterVolume multiplies every category; each SoundSource has its own 0..1 gain, all persisted in client-audio.json
public static class ClientAudioSettings
{
    private static readonly string Path = System.IO.Path.Combine(AppContext.BaseDirectory, "client-audio.json");
    private static readonly Dictionary<SoundSource, float> Categories = new();

    public static float MasterVolume { get; set; } = 1f;

    //UiVolume compatibility alias for the UI category, kept for older callers
    public static float UiVolume
    {
        get => GetCategoryVolume(SoundSource.Ui);
        set => SetCategoryVolume(SoundSource.Ui, value);
    }

    public static float GetCategoryVolume(SoundSource source)
        => source == SoundSource.Master ? 1f : Categories.GetValueOrDefault(source, 1f);

    public static void SetCategoryVolume(SoundSource source, float volume)
    {
        if (source == SoundSource.Master) return;
        Categories[source] = Math.Clamp(volume, 0f, 1f);
    }

    //GetEffectiveVolume Master times the category gain; every playback path multiplies this into its base volume
    public static float GetEffectiveVolume(SoundSource source)
        => Math.Clamp(MasterVolume, 0f, 1f) * GetCategoryVolume(source);

    public static void Load()
    {
        Categories.Clear();
        try
        {
            if (!File.Exists(Path)) return;
            var data = JsonSerializer.Deserialize<Data>(File.ReadAllText(Path));
            if (data is null) return;
            MasterVolume = Math.Clamp(data.MasterVolume, 0f, 1f);
            if (data.Categories is { } categories)
            {
                foreach (var (key, value) in categories)
                {
                    if (Enum.TryParse<SoundSource>(key, ignoreCase: true, out var source) && source != SoundSource.Master)
                        Categories[source] = Math.Clamp(value, 0f, 1f);
                }
            }
            //Older files only carried the UI gain; migrate it when the category map is absent
            if (data.Categories is null && data.UiVolume >= 0f)
                Categories[SoundSource.Ui] = Math.Clamp(data.UiVolume, 0f, 1f);
        }
        catch (Exception)
        {
            MasterVolume = 1f;
            Categories.Clear();
        }
    }

    public static void Save()
    {
        try
        {
            File.WriteAllText(Path, JsonSerializer.Serialize(new Data
            {
                MasterVolume = MasterVolume,
                UiVolume = UiVolume,
                Categories = Categories.ToDictionary(pair => pair.Key.ToString(), pair => pair.Value)
            }));
        }
        catch (Exception)
        {
            //A read-only run directory must not break the options screen
        }
    }

    private sealed class Data
    {
        public float MasterVolume { get; set; } = 1f;
        public float UiVolume { get; set; } = -1f;
        public Dictionary<string, float>? Categories { get; set; }
    }
}
