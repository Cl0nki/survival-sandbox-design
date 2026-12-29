using UnityEngine;
using UnityEngine.InputSystem;

// Shared by the graphics preview and the game. Suppress aiming on the restore frame too.
public sealed class OrbitDrag
{
    bool turning;
    Vector2 before;

    public bool Update(Mouse mouse, ref float yaw)
    {
        if (!turning && mouse != null && WoodlandBinds.Pressed(WoodlandAction.Orbit) && Application.isFocused)
        {
            before = mouse.position.ReadValue();
            Cursor.lockState = CursorLockMode.Locked;
            turning = true;
        }
        if (!turning) return false;
        if (mouse == null || !WoodlandBinds.Held(WoodlandAction.Orbit) || Cursor.lockState != CursorLockMode.Locked)
            End();
        else
        {
            float sign = WoodlandSettings.InvertOrbit ? -1f : 1f;
            yaw = Mathf.DeltaAngle(0, yaw + mouse.delta.ReadValue().x * .18f * WoodlandSettings.OrbitSensitivity * sign);
        }
        return true;
    }

    public void End()
    {
        if (!turning) return;
        turning = false;
        Cursor.lockState = CursorLockMode.None;
        if (Application.isFocused) Mouse.current?.WarpCursorPosition(before);
    }
}
