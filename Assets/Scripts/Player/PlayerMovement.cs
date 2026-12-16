using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private float movingSpeed = 5f;

    private Rigidbody2D rb;
    private PlayerHealth playerHealth;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerHealth = GetComponent<PlayerHealth>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            NetworkTransform netTransform = GetComponent<NetworkTransform>();
            if (netTransform != null)
            {
                netTransform.Interpolate = false;
            }
        }

        if (rb != null && rb.interpolation == RigidbodyInterpolation2D.None)
        {
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
    }

    private void FixedUpdate()
    {
        if (!IsOwner) return;
        if (PauseMenuUI.IsGamePaused) return;
        if (playerHealth != null && playerHealth.isDead.Value) return;
        if (MatchManager.Instance != null && MatchManager.Instance.isMatchEnded.Value) return;
        if (GameInput.Instance == null || rb == null) return;

        Vector2 inputVector = GameInput.Instance.GetMovementVector();
        inputVector = inputVector.normalized;

        rb.MovePosition(rb.position + inputVector * (movingSpeed * Time.fixedDeltaTime));
    }
}
