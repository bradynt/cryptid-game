using System;
using System.Collections.Generic;
using System.Collections;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;
using MultiClimb.Menu;
using Fusion.Menu;

public class InputManager : SimulationBehaviour, IBeforeUpdate, INetworkRunnerCallbacks
{
    // Input Actions (generated from GameInput.inputactions)
    private GameInput _input;

    // Net input accumulator (same struct you already use)
    private NetInput accumulatedInput;
    private bool resetInput;

    void OnEnable()
    {
        _input = new GameInput();
        _input.Enable(); // enables all maps (or just _input.Player if you add more later)
    }

    void OnDisable()
    {
        _input?.Dispose();
        _input = null;
    }

    void IBeforeUpdate.BeforeUpdate()
    {
        if (resetInput)
        {
            resetInput = false;
            accumulatedInput = default;
        }

        // Toggle cursor lock (same behavior as before)
        var keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        // Only capture gameplay input when cursor is locked
        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        // --- Read from Input Actions (instead of Keyboard/Mouse directly) ---

        // Movement (Vector2). Keep magnitude (only clamp later in OnInput if > 1).
        accumulatedInput.Direction += _input.Player.Move.ReadValue<Vector2>();

        // Look: your code expects (pitch,yaw) = (-mouseY, mouseX)
        Vector2 look = _input.Player.Look.ReadValue<Vector2>();
        accumulatedInput.LookDelta += new Vector2(-look.y, look.x);

        // Buttons
        var buttons = accumulatedInput.Buttons;
        buttons.Set(InputButton.Jump,     _input.Player.Jump.IsPressed());
        buttons.Set(InputButton.Sprint,   _input.Player.Sprint.IsPressed());
        buttons.Set(InputButton.Interact, _input.Player.Interact.IsPressed());
        buttons.Set(InputButton.Crouch,   _input.Player.Crouch.IsPressed());
        // Add more buttons as needed, following the same pattern
        // Example: buttons.Set(InputButton.SomeAction, _input.Player.SomeAction.IsPressed());
        accumulatedInput.Buttons = buttons;
    }

    // --- Fusion callbacks ---

    void INetworkRunnerCallbacks.OnConnectedToServer(NetworkRunner runner) { }
    void INetworkRunnerCallbacks.OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    void INetworkRunnerCallbacks.OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    void INetworkRunnerCallbacks.OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    void INetworkRunnerCallbacks.OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
    void INetworkRunnerCallbacks.OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }

    void INetworkRunnerCallbacks.OnInput(NetworkRunner runner, NetworkInput input)
    {
        // Preserve analog magnitude; only clamp if over 1 (e.g., WASD diagonal)
        if (accumulatedInput.Direction.sqrMagnitude > 1f)
            accumulatedInput.Direction = accumulatedInput.Direction.normalized;

        input.Set(accumulatedInput);

        // Prepare for next tick/frame
        resetInput = true;
        // Mouse/gamepad deltas must not leak across ticks
        accumulatedInput.LookDelta = default;
    }

    void INetworkRunnerCallbacks.OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    void INetworkRunnerCallbacks.OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    void INetworkRunnerCallbacks.OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }

    void INetworkRunnerCallbacks.OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (player == runner.LocalPlayer)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void INetworkRunnerCallbacks.OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }
    void INetworkRunnerCallbacks.OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    void INetworkRunnerCallbacks.OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    void INetworkRunnerCallbacks.OnSceneLoadDone(NetworkRunner runner) { }
    void INetworkRunnerCallbacks.OnSceneLoadStart(NetworkRunner runner) { }
    void INetworkRunnerCallbacks.OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }

    async void INetworkRunnerCallbacks.OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
        // Reset the cursor state when the game shuts down
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (shutdownReason == ShutdownReason.DisconnectedByPluginLogic)
        {
            await FindFirstObjectByType<MenuConnectionBehaviour>(FindObjectsInactive.Include).DisconnectAsync(ConnectFailReason.Disconnect);
            FindFirstObjectByType<FusionMenuUIGameplay>(FindObjectsInactive.Include).Controller.Show<FusionMenuUIMain>();
        }
    }

    void INetworkRunnerCallbacks.OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
}
