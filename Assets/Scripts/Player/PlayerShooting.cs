using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShooting : MonoBehaviour
{
    [Header("shoot settings")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    //public float bulletSpeed = 15f;
    public float fireRate = 0.2f; 

    private float nextFireTime = 0f;

    void Update()
    {
        if (GameInput.Instance.GetShootPressed() && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }
    
    void Shoot()
    {
        Instantiate(bulletPrefab, firePoint.position, firePoint.rotation);
    }
}
