using UnityEngine;
using Unity.Netcode;

public class WeaponManager : NetworkBehaviour
{
    public WeaponData[] allWeapons; 
    public PlayerShooting playerShooting;
    public SpriteRenderer weaponSpriteRenderer; 

    private NetworkVariable<int> currentWeaponIndex = new NetworkVariable<int>(-1);
    private NetworkVariable<int> weaponRefreshCounter = new NetworkVariable<int>(0);

    public override void OnNetworkSpawn()
    {
        currentWeaponIndex.OnValueChanged += OnWeaponChanged;
        weaponRefreshCounter.OnValueChanged += OnWeaponRefresh;

        if (currentWeaponIndex.Value != -1)
        {
            OnWeaponChanged(-1, currentWeaponIndex.Value);
        }

        if (IsServer)
        {
            RandomizeWeapon();
        }
    }

    public override void OnNetworkDespawn()
    {
        currentWeaponIndex.OnValueChanged -= OnWeaponChanged;
        weaponRefreshCounter.OnValueChanged -= OnWeaponRefresh;
    }

    public void RandomizeWeapon()
    {
        if (!IsServer || allWeapons == null || allWeapons.Length == 0) return;

        int newIndex = Random.Range(0, allWeapons.Length);

        if (allWeapons.Length > 1 && newIndex == currentWeaponIndex.Value)
        {
            newIndex = (newIndex + 1) % allWeapons.Length;
        }

        currentWeaponIndex.Value = newIndex;
        weaponRefreshCounter.Value++;
    }

    private void OnWeaponChanged(int oldIndex, int newIndex)
    {
        ApplyWeapon(newIndex);
    }

    private void OnWeaponRefresh(int oldVal, int newVal)
    {
        ApplyWeapon(currentWeaponIndex.Value);
    }

    private void ApplyWeapon(int index)
    {
        if (index < 0 || index >= allWeapons.Length) return;

        WeaponData selectedWeapon = allWeapons[index];
        if (playerShooting != null)
        {
            playerShooting.EquipWeapon(selectedWeapon);
        }

        if (weaponSpriteRenderer != null && selectedWeapon.weaponSprite != null)
        {
            weaponSpriteRenderer.sprite = selectedWeapon.weaponSprite;
        }
    }
}
