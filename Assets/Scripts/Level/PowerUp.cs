
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PowerUp : MonoBehaviour
{
    public PowerUpType type;
    public float lifeTime = 12f;

    Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 1.2f;
        rb.linearVelocity = new Vector2(Random.Range(-1f, 1f), Random.Range(1f, 2f));
        // ensure collider is trigger for easy pickup
        var col = GetComponent<Collider2D>();
        col.isTrigger = true;
        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var paddle = other.GetComponent<Paddle>();
        if (paddle != null)
        {
            PowerUpManager.Instance.Activate(type);
            Destroy(gameObject);
            return;
        }

        // optional: if hits bottom (LoseZone) destroy
        if (other.GetComponent<LoseZone>())
            Destroy(gameObject);
    }
}