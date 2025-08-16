using UnityEngine;
using UnityEngine.InputSystem;

public class ActionsInputSource
{
    private GameInput _input;

    public ActionsInputSource() {
        _input = new GameInput();
        _input.Enable(); // or enable just _input.Player if you added more maps later
    }

    public void Dispose() => _input?.Dispose();

    // Call this from your existing InputManager.BeforeUpdate()
    public void Tick(ref NetInput acc, bool cursorLocked)
    {
        if (!cursorLocked) return;

        // Read values from action map (same shape as your old accumulator)
        acc.Direction += _input.Player.Move.ReadValue<Vector2>();
        acc.LookDelta += _input.Player.Look.ReadValue<Vector2>();

        // Buttons (add more as you expose actions)
        // Example: if you add Jump action
        // var btns = acc.Buttons;
        // btns.Set(InputButton.Jump, _input.Player.Jump.IsPressed());
        // acc.Buttons = btns;
    }
}
