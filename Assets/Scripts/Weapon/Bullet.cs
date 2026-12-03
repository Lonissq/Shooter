using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 15f;
    public float lifeTime = 2f;
    
    [Header("Стены")]
    public LayerMask wallLayer;

    void Start()
    {
        Destroy(gameObject, lifeTime); 
    }

    void Update()
    {
        RaycastHit2D hit = Physics2D.Raycast(transform.position, transform.right, speed * Time.deltaTime, wallLayer);
        
        if (hit.collider != null)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += transform.right * speed * Time.deltaTime;
    }
}
