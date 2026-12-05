using UnityEngine;

public class WeaponManager : MonoBehaviour
{
    public WeaponData[] allWeapons;
    public PlayerShooting playerShooting;
    public SpriteRenderer weaponSpriteRenderer;

    void Start()
    {
        int randomIndex = Random.Range(0, allWeapons.Length);
        WeaponData selectedWeapon = allWeapons[randomIndex];

        playerShooting.EquipWeapon(selectedWeapon);

        if (weaponSpriteRenderer != null && selectedWeapon.weaponSprite != null)
        {
            weaponSpriteRenderer.sprite = selectedWeapon.weaponSprite;
        }
    }
}
