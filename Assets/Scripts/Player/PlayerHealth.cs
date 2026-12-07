using UnityEngine;
using Unity.Netcode;
using System.Collections;

public class PlayerHealth : NetworkBehaviour
{
    [SerializeField] private int maxHealth = 100;
    
    public NetworkVariable<int> currentHealth = new NetworkVariable<int>(100, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> isDead = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public override void OnNetworkSpawn()
    {
        if (IsServer) currentHealth.Value = maxHealth;
        isDead.OnValueChanged += OnDeathStateChanged;
        OnDeathStateChanged(false, isDead.Value);
    }

    public override void OnNetworkDespawn()
    {
        isDead.OnValueChanged -= OnDeathStateChanged;
    }

    public void TakeDamage(int damageAmount)
    {
        if (!IsServer || isDead.Value) return; 

        currentHealth.Value -= damageAmount;

        if (currentHealth.Value <= 0) Die();
    }

    private void Die()
    {
        isDead.Value = true;
        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        yield return new WaitForSeconds(3f);

        transform.position = new Vector3(Random.Range(-5f, 5f), Random.Range(-3f, 3f), 0f);
        currentHealth.Value = maxHealth;
        isDead.Value = false;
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
