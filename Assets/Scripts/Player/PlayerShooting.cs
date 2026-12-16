using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

public class PlayerShooting : NetworkBehaviour
{
    // Текущее оружие
    public WeaponData currentWeapon;
    // Точка выстрела
    public Transform firePoint;

    // Текущие колличество патронов
    public int currentAmmo { get; private set; }
    // Задержка выстрела
    private float nextFireTime = 0f;
    // Bool'евое значение перезарядки
    private bool isReloading = false;
    // Время перезарядки
    private float reloadTimer = 0f;

    // Жизни игрока
    private PlayerHealth playerHealth;

    private void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
    }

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

    private void Update()
    {
        if (!IsOwner || currentWeapon == null) return;
        if (PauseMenuUI.IsGamePaused) return;
        if (playerHealth != null && playerHealth.isDead.Value) return;
        if (MatchManager.Instance != null && MatchManager.Instance.isMatchEnded.Value) return;
        if (GameInput.Instance == null) return;

        if (isReloading)
        {
            reloadTimer -= Time.deltaTime;

            if (reloadTimer <= 0f)
            {
                isReloading = false;
                currentAmmo = currentWeapon.magazineSize;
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
                Vector3 mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                mousePos.z = 0f;
                Vector2 shootDirection = (mousePos - firePoint.position).normalized;

                ShootServerRpc(
                    (int)currentWeapon.damage,
                    currentWeapon.bulletSpeed,
                    currentWeapon.bulletLifeTime,
                    shootDirection,
                    OwnerClientId
                );

                nextFireTime = Time.time + currentWeapon.fireRate;
                currentAmmo--;
            }
            else
            {
                StartReload();
            }
        }
    }

    private void StartReload()
    {
        isReloading = true;
        reloadTimer = currentWeapon.reloadTime;
    }

    [ServerRpc]
    private void ShootServerRpc(int weaponDamage, float bulletSpeed, float bulletLifeTime, Vector2 dir, ulong shooterId)
    {
        GameObject bulletObj = Instantiate(currentWeapon.bulletPrefab, firePoint.position, Quaternion.identity);

        Bullet bulletScript = bulletObj.GetComponent<Bullet>();
        if (bulletScript != null)
        {
            bulletScript.damage = weaponDamage;
            bulletScript.initialSpeed = bulletSpeed;
            bulletScript.initialLifeTime = bulletLifeTime;
            bulletScript.initialDirection = dir;
            bulletScript.initialShooterId = shooterId;
        }

        bulletObj.GetComponent<NetworkObject>().Spawn();
    }
}
