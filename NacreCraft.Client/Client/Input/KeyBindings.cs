using System.Text.Json;

namespace NacreCraft.Client.Input;

//KeyBindings the client key mapping registry, maps to net.minecraft.client.KeyMapping's static table
//Bindings persist in client-keys.json; the current input layer consumes the discrete actions (inventory/drop/chat)
//and leaves movement keys ready for the key-state input work
public static class KeyBindings
{
    public const string Movement = "Movement";
    public const string Gameplay = "Gameplay";
    public const string Multiplayer = "Multiplayer";

    private static readonly string Path = System.IO.Path.Combine(AppContext.BaseDirectory, "client-keys.json");
    private static readonly List<KeyMapping> Mappings = new()
    {
        new("key.forward", Movement, 87),
        new("key.left", Movement, 65),
        new("key.back", Movement, 83),
        new("key.right", Movement, 68),
        new("key.jump", Movement, 32),
        new("key.sneak", Movement, 340),
        new("key.sprint", Movement, 341),
        new("key.inventory", Gameplay, 69),
        new("key.drop", Gameplay, 81),
        new("key.chat", Multiplayer, 84)
    };

    public static IReadOnlyList<KeyMapping> All => Mappings;

    public static KeyMapping Forward => Get("key.forward")!;
    public static KeyMapping Left => Get("key.left")!;
    public static KeyMapping Back => Get("key.back")!;
    public static KeyMapping Right => Get("key.right")!;
    public static KeyMapping Jump => Get("key.jump")!;
    public static KeyMapping Sneak => Get("key.sneak")!;
    public static KeyMapping Sprint => Get("key.sprint")!;
    public static KeyMapping Inventory => Get("key.inventory")!;
    public static KeyMapping Drop => Get("key.drop")!;
    public static KeyMapping Chat => Get("key.chat")!;

    public static KeyMapping? Get(string name) => Mappings.Find(m => m.Name == name);

    public static void Load()
    {
        try
        {
            if (!File.Exists(Path)) return;
            var saved = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(Path));
            if (saved is null) return;
            foreach (var mapping in Mappings)
                if (saved.TryGetValue(mapping.Name, out var key)) mapping.Key = key;
        }
        catch (Exception)
        {
            ResetAll();
        }
    }

    public static void Save()
    {
        try
        {
            var data = Mappings.ToDictionary(m => m.Name, m => m.Key);
            File.WriteAllText(Path, JsonSerializer.Serialize(data));
        }
        catch (Exception)
        {
            //A read-only run directory must not break the controls screen
        }
    }

    public static void ResetAll()
    {
        foreach (var mapping in Mappings) mapping.Reset();
    }

    //KeyName human-readable key name for the binding button
    public static string KeyName(int key) => key switch
    {
        32 => "Space",
        256 => "Esc",
        340 => "Left Shift",
        341 => "Left Ctrl",
        >= 65 and <= 90 => ((char)key).ToString(),
        >= 48 and <= 57 => ((char)key).ToString(),
        >= 290 and <= 301 => $"F{key - 289}",
        >= 321 and <= 329 => $"Keypad {key - 320}",
        262 => "Right",
        263 => "Left",
        264 => "Down",
        265 => "Up",
        _ => $"Key {key}"
    };
}
