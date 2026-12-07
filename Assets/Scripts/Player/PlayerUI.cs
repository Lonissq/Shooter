using UnityEngine;
using TMPro;
using Unity.Netcode;

public class PlayerUI : NetworkBehaviour
{
    public TextMeshProUGUI healthText;
    public TextMeshProUGUI ammoText;

    private PlayerHealth localPlayerHealth;
    private PlayerShooting localPlayerShooting;

    void Start()
    {
        InvokeRepeating(nameof(FindPlayer), 0.5f, 1f);
    }

    void FindPlayer()
    {
        if (localPlayerHealth != null) return;

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClient != null && NetworkManager.Singleton.LocalClient.PlayerObject != null)
        {
            GameObject player = NetworkManager.Singleton.LocalClient.PlayerObject.gameObject;
            localPlayerHealth = player.GetComponent<PlayerHealth>();
            localPlayerShooting = player.GetComponent<PlayerShooting>();

            if (localPlayerHealth != null)
            {
                localPlayerHealth.currentHealth.OnValueChanged += UpdateHealthUI;
                UpdateHealthUI(0, localPlayerHealth.currentHealth.Value);
                CancelInvoke(nameof(FindPlayer));
            }
        }
    }

    void Update()
    {
        if (localPlayerShooting != null)
        {
            ammoText.text = $"Ammo: {localPlayerShooting.currentAmmo} / {localPlayerShooting.currentWeapon?.magazineSize}";
        }
    }

    void UpdateHealthUI(int oldVal, int newVal)
    {
        healthText.text = $"HP: {newVal}";
    }
}
