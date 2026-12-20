namespace NacreCraft.Client.Input;

//KeyMapping one rebindable action, maps to net.minecraft.client.KeyMapping
public sealed class KeyMapping
{
    public string Name { get; }
    public string Category { get; }
    public int DefaultKey { get; }
    public int Key { get; set; }

    public KeyMapping(string name, string category, int defaultKey)
    {
        Name = name;
        Category = category;
        DefaultKey = defaultKey;
        Key = defaultKey;
    }

    public bool Matches(int key) => Key == key;

    public void Reset() => Key = DefaultKey;
}
