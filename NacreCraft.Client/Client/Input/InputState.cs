using NacreCraft.Client.Player;

namespace NacreCraft.Client.Input;

//InputState tracks held keys and translates the key mappings into LocalPlayer movement input each tick
//maps to the keyboard half of vanilla KeyboardInput
public sealed class InputState
{
    private readonly HashSet<int> _down = new();

    public bool IsKeyDown(KeyMapping mapping) => _down.Contains(mapping.Key);

    public void KeyDown(int key) => _down.Add(key);

    public void KeyUp(int key) => _down.Remove(key);

    public void Clear() => _down.Clear();

    //ApplyTo writes forward/strafe/jump/sneak/sprint into the local player; inactive clears them so a menu pauses movement
    public void ApplyTo(LocalPlayer player, bool active)
    {
        if (!active)
        {
            player.ForwardInput = 0f;
            player.StrafeInput = 0f;
            player.JumpInput = false;
            player.SneakInput = false;
            player.SprintInput = false;
            return;
        }

        var forward = (IsKeyDown(KeyBindings.Forward) ? 1f : 0f)
            - (IsKeyDown(KeyBindings.Back) ? 1f : 0f);
        var strafe = (IsKeyDown(KeyBindings.Right) ? 1f : 0f)
            - (IsKeyDown(KeyBindings.Left) ? 1f : 0f);
        player.ForwardInput = forward;
        player.StrafeInput = strafe;
        player.JumpInput = IsKeyDown(KeyBindings.Jump);
        player.SneakInput = IsKeyDown(KeyBindings.Sneak);
        player.SprintInput = IsKeyDown(KeyBindings.Sprint);
    }
}
