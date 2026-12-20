using NacreCraft.Registry;

namespace NacreCraft.Client.Sounds;

//SoundType whether a sounds.json entry points at an audio file or at another sound event
public enum SoundType
{
    File,
    Event
}

//Sound one resolved sound definition, maps to vanilla net.minecraft.client.resources.sounds.Sound
//Location is the resource id as written in sounds.json (block/stone/break1); FilePath adds the sounds/ prefix and .ogg suffix
public sealed record Sound(
    Identifier Location,
    float Volume,
    float Pitch,
    int Weight,
    SoundType Type,
    bool Stream,
    bool Preload,
    int AttenuationDistance)
{
    //FilePath the actual asset location this definition reads, maps to Sound.getPath via SOUND_LISTER
    public Identifier FilePath
    {
        get
        {
            var path = Location.Path;
            if (!path.StartsWith("sounds/", StringComparison.Ordinal)) path = "sounds/" + path;
            if (!path.EndsWith(".ogg", StringComparison.Ordinal)) path += ".ogg";
            return Location.WithPath(path);
        }
    }
}

//SoundEventRegistration one sounds.json entry before it is merged into the registry
public sealed class SoundEventRegistration
{
    public List<Sound> Sounds { get; } = new();
    public bool Replace { get; init; }
    public string? Subtitle { get; init; }
}

//WeighedSoundEvents one sound event and its weighted alternatives, maps to vanilla WeighedSoundEvents
public sealed class WeighedSoundEvents
{
    private readonly List<Sound> _sounds = new();

    public WeighedSoundEvents(Identifier location, string? subtitle)
    {
        Location = location;
        Subtitle = subtitle;
    }

    public Identifier Location { get; }
    public string? Subtitle { get; }
    public int Count => _sounds.Count;

    public void AddSound(Sound sound) => _sounds.Add(sound);

    //PreloadSounds enumerates the file entries flagged preload, decoded during the reload chain
    public IEnumerable<Sound> PreloadSounds()
    {
        foreach (var sound in _sounds)
            if (sound is { Preload: true, Type: SoundType.File })
                yield return sound;
    }

    //GetSound picks one alternative using the vanilla weight distribution; null when the event has no sounds
    public Sound? GetSound(Random random)
    {
        if (_sounds.Count == 0) return null;
        var total = 0;
        foreach (var sound in _sounds) total += Math.Max(1, sound.Weight);
        var pick = random.Next(total);
        foreach (var sound in _sounds)
        {
            pick -= Math.Max(1, sound.Weight);
            if (pick < 0) return sound;
        }
        return _sounds[^1];
    }
}
