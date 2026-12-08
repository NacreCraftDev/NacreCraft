using NacreCraft.Game.Data.WorldGen;
using NacreCraft.Primitives;
using NacreCraft.Registry;

namespace NacreCraft.Game.World.Items;

//JukeboxSongs the built-in music disc songs, maps to vanilla net.minecraft.world.item.JukeboxSongs
public static class JukeboxSongs
{
    public static readonly ResourceKey<JukeboxSong> Thirteen = Create("13");
    public static readonly ResourceKey<JukeboxSong> Cat = Create("cat");
    public static readonly ResourceKey<JukeboxSong> Blocks = Create("blocks");
    public static readonly ResourceKey<JukeboxSong> Chirp = Create("chirp");
    public static readonly ResourceKey<JukeboxSong> Far = Create("far");
    public static readonly ResourceKey<JukeboxSong> Mall = Create("mall");
    public static readonly ResourceKey<JukeboxSong> Mellohi = Create("mellohi");
    public static readonly ResourceKey<JukeboxSong> Stal = Create("stal");
    public static readonly ResourceKey<JukeboxSong> Strad = Create("strad");
    public static readonly ResourceKey<JukeboxSong> Ward = Create("ward");
    public static readonly ResourceKey<JukeboxSong> Eleven = Create("11");
    public static readonly ResourceKey<JukeboxSong> Wait = Create("wait");
    public static readonly ResourceKey<JukeboxSong> Pigstep = Create("pigstep");
    public static readonly ResourceKey<JukeboxSong> Otherside = Create("otherside");
    public static readonly ResourceKey<JukeboxSong> Five = Create("5");
    public static readonly ResourceKey<JukeboxSong> Relic = Create("relic");
    public static readonly ResourceKey<JukeboxSong> Precipice = Create("precipice");
    public static readonly ResourceKey<JukeboxSong> Creator = Create("creator");
    public static readonly ResourceKey<JukeboxSong> CreatorMusicBox = Create("creator_music_box");
    public static readonly ResourceKey<JukeboxSong> Tears = Create("tears");
    public static readonly ResourceKey<JukeboxSong> LavaChicken = Create("lava_chicken");
    public static readonly ResourceKey<JukeboxSong> Bounce = Create("bounce");

    //Bootstrap registers every song with its vanilla length and comparator output
    public static void Bootstrap(BootstrapContext<JukeboxSong> context)
    {
        Register(context, Thirteen, 178, 1);
        Register(context, Cat, 185, 2);
        Register(context, Blocks, 345, 3);
        Register(context, Chirp, 185, 4);
        Register(context, Far, 174, 5);
        Register(context, Mall, 197, 6);
        Register(context, Mellohi, 96, 7);
        Register(context, Stal, 150, 8);
        Register(context, Strad, 188, 9);
        Register(context, Ward, 251, 10);
        Register(context, Eleven, 71, 11);
        Register(context, Wait, 238, 12);
        Register(context, Pigstep, 149, 13);
        Register(context, Otherside, 195, 14);
        Register(context, Five, 178, 15);
        Register(context, Relic, 218, 14);
        Register(context, Precipice, 299, 13);
        Register(context, Creator, 176, 12);
        Register(context, CreatorMusicBox, 73, 11);
        Register(context, Tears, 175, 10);
        Register(context, LavaChicken, 134, 9);
        Register(context, Bounce, 228, 8);
    }

    private static void Register(BootstrapContext<JukeboxSong> context, ResourceKey<JukeboxSong> key,
        int lengthSeconds, int comparatorOutput)
    {
        var soundId = Identifier.WithDefaultNamespace("music_disc." + key.Identifier.Path);
        var description = "jukebox_song.minecraft." + key.Identifier.Path;
        context.Register(key, new JukeboxSong(soundId, description, lengthSeconds, comparatorOutput));
    }

    private static ResourceKey<JukeboxSong> Create(string id)
        => ResourceKey<JukeboxSong>.Create(Registries.JUKEBOX_SONG, Identifier.WithDefaultNamespace(id));
}

//JukeboxSongPlayer the playback counter of a jukebox, maps to vanilla net.minecraft.world.item.JukeboxSongPlayer
//Sound events and note particles are not sent; the song holder and elapsed ticks are tracked
public sealed class JukeboxSongPlayer(JukeboxSongPlayer.OnSongChanged onSongChanged, BlockPos blockPos)
{
    public const int PlayEventIntervalTicks = 20;

    public delegate void OnSongChanged();

    private Holder<JukeboxSong>? _song;
    private long _ticksSinceSongStarted;

    public BlockPos BlockPos => blockPos;

    public bool IsPlaying => _song is not null;

    public JukeboxSong? GetSong() => _song?.Value;

    public long GetTicksSinceSongStarted() => _ticksSinceSongStarted;

    public void SetSongWithoutPlaying(Holder<JukeboxSong> song, long ticksSinceSongStarted)
    {
        if (HasFinished(song.Value, ticksSinceSongStarted)) return;
        _song = song;
        _ticksSinceSongStarted = ticksSinceSongStarted;
    }

    public void Play(Holder<JukeboxSong> song)
    {
        _song = song;
        _ticksSinceSongStarted = 0;
        onSongChanged();
    }

    public void Stop()
    {
        if (_song is null) return;
        _song = null;
        _ticksSinceSongStarted = 0;
        onSongChanged();
    }

    public void Tick()
    {
        if (_song is null) return;
        if (HasFinished(_song.Value, _ticksSinceSongStarted))
        {
            Stop();
            return;
        }
        _ticksSinceSongStarted++;
    }

    private static bool HasFinished(JukeboxSong song, long ticks)
        => ticks >= (long)(song.LengthInSeconds * 20f);
}
