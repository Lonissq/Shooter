using UnityEngine;

[CreateAssetMenu(fileName = "NewWeapon", menuName = "Weapon/WeaponData")]
public class WeaponData : ScriptableObject
{
    public string weaponName;
    public Sprite weaponSprite;
    public float bulletSpeed = 15f;
    public float bulletLifeTime = 2f;
    public float fireRate = 0.2f;
    public float damage = 10f;

    public bool isAutomatic = false;

    public int magazineSize = 30;
    public float reloadTime = 1.5f;

    public Vector3 firePointOffset = new Vector3(0.8f, 0f, 0f);

    public GameObject bulletPrefab;
}
