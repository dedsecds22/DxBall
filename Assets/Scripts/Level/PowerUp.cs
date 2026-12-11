using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PowerUp : MonoBehaviour
{
    public PowerUpType type;
    public float lifeTime = 12f;

    Rigidbody2D rb;
    Collider2D col;

    [SerializeField] private ParticleSystem startingParticles;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        // register with manager so we can cap active pickups
        PowerUpManager.Instance?.RegisterPickup(gameObject);

        rb.gravityScale = 1.2f;
        rb.linearVelocity = new Vector2(Random.Range(-1f, 1f), Random.Range(1f, 2f));
        ParticleSystem ps = Instantiate(startingParticles, transform.position, Quaternion.identity);
        ps.Play();

        var main = ps.main;
        Destroy(ps.gameObject, main.duration + main.startLifetime.constantMax);
        // ensure collider is trigger for pickup detection
        if (col != null) col.isTrigger = true;
        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var paddle = other.GetComponent<Paddle>();
        if (paddle != null)
        {
            PowerUpManager.Instance?.Activate(type);
            Destroy(gameObject);
            return;
        }

        // optional: if hits bottom (LoseZone) destroy
        if (other.GetComponent<LoseZone>())
            Destroy(gameObject);
    }

    void OnDestroy()
    {
        // unregister so manager knows there is room for more pickups
        PowerUpManager.Instance?.UnregisterPickup(gameObject);
    }
}