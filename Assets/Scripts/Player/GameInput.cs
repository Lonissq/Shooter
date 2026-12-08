using UnityEngine;
using UnityEngine.InputSystem;

public class GameInput : MonoBehaviour
{
    public static GameInput Instance { get; private set; }

    private PlayerInputActions playerInputActions;

    private void Awake()
    {
        Instance = this;
        playerInputActions = new PlayerInputActions();
        playerInputActions.Enable();
    }

    public Vector2 GetMovementVector()
    {
        return playerInputActions.Player.Move.ReadValue<Vector2>();
    }

    public bool GetShootHold()
    {
        return playerInputActions.Player.Shoot.IsPressed();
    }

    public bool GetShootTap()
    {
        return playerInputActions.Player.Shoot.WasPressedThisFrame();
    }

    public bool GetReloadPressed()
    {
        return playerInputActions.Player.Reload.WasPressedThisFrame();
    }
}
