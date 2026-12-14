using UnityEngine;
using UnityEngine.InputSystem;

// One project action asset, shared by the scene HUD and player.
public static class GuardianInput
{
    public static InputAction Move, Look, Aim, Attack, Reload, Sprint, Interact, Pause, Quiet;
    public static InputAction Navigate, Submit, Cancel, Point, Click;

    public static void Connect()
    {
        var player = InputSystem.actions.FindActionMap("Player", true);
        var ui = InputSystem.actions.FindActionMap("UI", true);
        player.Enable();
        ui.Enable();
        Move = player["Move"];
        Look = player["Look"];
        Attack = player["Attack"];
        Aim = player["Aim"];
        Sprint = player["Sprint"];
        Interact = player["Interact"];
        Reload = player["Reload"];
        Quiet = player["Crouch"];
        Pause = player["Pause"];
        Navigate = ui["Navigate"];
        Submit = ui["Submit"];
        Cancel = ui["Cancel"];
        Point = ui["Point"];
        Click = ui["Click"];
    }

    public static Vector2 ViewDelta()
    {
        Vector2 value = Look.ReadValue<Vector2>();
        // Input System stick controls already apply their radial dead zone.
        if (Look.activeControl?.device is Gamepad)
            return value * (80f * Time.deltaTime * Mathf.Lerp(.48f, 1f, value.magnitude));
        return value * .062f;
    }
}
