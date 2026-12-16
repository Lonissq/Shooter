using UnityEngine;
using Unity.Netcode;

public class Bullet : NetworkBehaviour
{
    public NetworkVariable<float> speed = new NetworkVariable<float>();
    public NetworkVariable<float> lifeTime = new NetworkVariable<float>();
    public NetworkVariable<ulong> shooterClientId = new NetworkVariable<ulong>();
    public NetworkVariable<Vector2> direction = new NetworkVariable<Vector2>();

    public float initialSpeed;
    public float initialLifeTime;
    public Vector2 initialDirection;
    public ulong initialShooterId; 

    public int damage; 
    public LayerMask wallLayer; 
    public LayerMask playerLayer; 

    public override void OnNetworkSpawn()
    {
        if (IsServer) 
        {
            speed.Value = initialSpeed;
            lifeTime.Value = initialLifeTime;
            shooterClientId.Value = initialShooterId; 
            direction.Value = initialDirection;

            Invoke(nameof(DestroyBullet), lifeTime.Value);
        }
    }

    void Update()
    {
        Physics2D.queriesHitTriggers = true; 
        transform.position += (Vector3)direction.Value * speed.Value * Time.deltaTime;

        if (!IsServer) return; 

        RaycastHit2D[] hits = Physics2D.CircleCastAll(transform.position, 0.2f, direction.Value, speed.Value * Time.deltaTime, wallLayer | playerLayer);
        
        foreach (var hit in hits)
        {
            if (hit.collider != null)
            {
                PlayerHealth hitPlayer = hit.collider.GetComponentInParent<PlayerHealth>();
                
                if (hitPlayer != null)
                {
                    if (hitPlayer.OwnerClientId == shooterClientId.Value) continue; 
                    hitPlayer.TakeDamage(damage, shooterClientId.Value);
                    DestroyBullet(); 
                    return;
                }
                else
                {
                    DestroyBullet(); 
                    return;
                }
            }
        }
    }

    void DestroyBullet()
    {
        GetComponent<NetworkObject>().Despawn(true); 
    }
}
