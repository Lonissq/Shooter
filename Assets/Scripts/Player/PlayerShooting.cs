using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShooting : MonoBehaviour
{
    public WeaponData currentWeapon; 
    public Transform firePoint;

    private float nextFireTime = 0f;
    
    private int currentAmmo;
    private bool isReloading = false;
    private float reloadTimer = 0f;

    public void EquipWeapon(WeaponData newWeapon)
    {
        currentWeapon = newWeapon;
        currentAmmo = currentWeapon.magazineSize;
        isReloading = false;

        if (firePoint != null)
        {
            firePoint.localPosition = currentWeapon.firePointOffset;
        }
    }

    void Update()
    {
        if (currentWeapon == null) return;

        if (isReloading)
        {
            reloadTimer -= Time.deltaTime;
            if (reloadTimer <= 0f)
            {
                FinishReload();
            }
            return;
        }

        if (GameInput.Instance.GetReloadPressed() && currentAmmo < currentWeapon.magazineSize)
        {
            StartReload();
            return;
        }

        bool shootInput = currentWeapon.isAutomatic 
            ? GameInput.Instance.GetShootHold() 
            : GameInput.Instance.GetShootTap();

        if (shootInput && Time.time >= nextFireTime)
        {
            if (currentAmmo > 0)
            {
                Shoot();
                nextFireTime = Time.time + currentWeapon.fireRate;
                currentAmmo--;
            }
        }
    }

    void StartReload()
    {
      isReloading = true;
      reloadTimer = currentWeapon.reloadTime;
    }

    void FinishReload()
    {
      isReloading = false;
      currentAmmo = currentWeapon.magazineSize;
    }

    void Shoot()
    {
      Instantiate(currentWeapon.bulletPrefab, firePoint.position, firePoint.rotation);
    }
}
