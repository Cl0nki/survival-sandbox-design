using UnityEngine;
using UnityEngine.InputSystem;

// Shared by the graphics preview and the game. Suppress aiming on the restore frame too.
public sealed class OrbitDrag
{
    bool turning;
    Vector2 before;

    public bool Update(Mouse mouse, ref float yaw)
    {
        if (!turning && mouse != null && mouse.middleButton.wasPressedThisFrame && Application.isFocused)
        {
            before = mouse.position.ReadValue();
            Cursor.lockState = CursorLockMode.Locked;
            turning = true;
        }
        if (!turning) return false;
        if (mouse == null || !mouse.middleButton.isPressed || Cursor.lockState != CursorLockMode.Locked)
            End();
        else
            yaw = Mathf.DeltaAngle(0, yaw + mouse.delta.ReadValue().x * .18f);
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
