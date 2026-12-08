using UnityEngine;
using Unity.Netcode;

public class WeaponManager : NetworkBehaviour
{
    public WeaponData[] allWeapons; 
    public PlayerShooting playerShooting;
    public SpriteRenderer weaponSpriteRenderer; 

    private NetworkVariable<int> currentWeaponIndex = new NetworkVariable<int>(-1);

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            currentWeaponIndex.Value = Random.Range(0, allWeapons.Length);
        }
        
        currentWeaponIndex.OnValueChanged += OnWeaponChanged;
        
        if (currentWeaponIndex.Value != -1) OnWeaponChanged(-1, currentWeaponIndex.Value);
    }

    public override void OnNetworkDespawn()
    {
        currentWeaponIndex.OnValueChanged -= OnWeaponChanged;
    }

    private void OnWeaponChanged(int oldIndex, int newIndex)
    {
        if (newIndex < 0 || newIndex >= allWeapons.Length) return;

        WeaponData selectedWeapon = allWeapons[newIndex];
        playerShooting.EquipWeapon(selectedWeapon);

        if (weaponSpriteRenderer != null && selectedWeapon.weaponSprite != null)
        {
            weaponSpriteRenderer.sprite = selectedWeapon.weaponSprite;
        }
    }
}
