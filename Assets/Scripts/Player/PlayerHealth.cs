using System.Collections;
using Unity.Netcode;
using Unity.Services.Authentication;
using UnityEngine;

public class PlayerHealth : NetworkBehaviour
{
    [SerializeField] private int maxHealth = 100;

    public NetworkVariable<int> currentHealth = new NetworkVariable<int>(100, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public NetworkVariable<bool> isDead = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            currentHealth.Value = maxHealth;
        }

        isDead.OnValueChanged += OnDeathStateChanged;
        currentHealth.OnValueChanged += OnHealthChanged;

        OnDeathStateChanged(false, isDead.Value);

        if (IsOwner)
        {
            string playerId = "";

            if (AuthenticationService.Instance != null && AuthenticationService.Instance.IsSignedIn)
            {
                playerId = AuthenticationService.Instance.PlayerId;
            }

            if (!string.IsNullOrEmpty(playerId))
            {
                RegisterPlayerIdServerRpc(playerId);
            }
        }
    }

    public override void OnNetworkDespawn()
    {
        isDead.OnValueChanged -= OnDeathStateChanged;
        currentHealth.OnValueChanged -= OnHealthChanged;
    }

    [ServerRpc]
    private void RegisterPlayerIdServerRpc(string playerId, ServerRpcParams rpcParams = default)
    {
        ulong senderClientId = rpcParams.Receive.SenderClientId;

        if (NetworkManagerUI.Instance != null)
        {
            NetworkManagerUI.Instance.RegisterClientPlayerId(senderClientId, playerId);
        }
    }

    public void TakeDamage(int damageAmount, ulong killerId)
    {
        if (!IsServer || isDead.Value) return;

        currentHealth.Value -= damageAmount;

        if (currentHealth.Value <= 0)
        {
            Die(killerId);
        }
    }

    private void Die(ulong killerId)
    {
        isDead.Value = true;

        if (MatchManager.Instance != null)
        {
            MatchManager.Instance.RegisterKill(killerId, OwnerClientId);
        }

        if (MatchManager.Instance != null && MatchManager.Instance.isMatchEnded.Value)
        {
            return;
        }

        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(3f);

        if (MatchManager.Instance != null && MatchManager.Instance.isMatchEnded.Value)
        {
            yield break;
        }

        transform.position = new Vector3(Random.Range(-10f, 10f), Random.Range(-6f, 6f), 0f);

        WeaponManager weaponManager = GetComponent<WeaponManager>();
        if (weaponManager != null)
        {
            weaponManager.RandomizeWeapon();
        }

        currentHealth.Value = maxHealth;
        isDead.Value = false;
    }

    private void OnHealthChanged(int oldValue, int newValue)
    {
        if (newValue < oldValue)
        {
            StartCoroutine(FlashRoutine());
        }
    }

    private IEnumerator FlashRoutine()
    {
        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
        if (sr == null) yield break;

        Color originalColor = sr.color;
        sr.color = Color.red;
        yield return new WaitForSeconds(0.1f);
        sr.color = originalColor;
    }

    private void OnDeathStateChanged(bool oldValue, bool newValue)
    {
        Transform playerVisual = transform.Find("PlayerVisual");
        Transform weapon = transform.Find("Weapon");

        if (playerVisual != null) playerVisual.gameObject.SetActive(!newValue);
        if (weapon != null) weapon.gameObject.SetActive(!newValue);

        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = !newValue;
    }
}
