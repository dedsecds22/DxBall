using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Bullet : MonoBehaviour
{
    public float speed = 6f;
    public float lifeTime = 6f;

    Rigidbody2D rb;
    Collider2D col;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true; // use trigger-based hits
    }

    void Start()
    {
        if (rb != null) rb.linearVelocity = Vector2.up * speed;
        Destroy(gameObject, lifeTime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null) return;

        // hit wall -> destroy
        var wall = other.GetComponent<Wall>();
        if (wall != null)
        {
            Destroy(gameObject);
            return;
        }

        // hit lose zone -> destroy
        var lose = other.GetComponent<LoseZone>();
        if (lose != null)
        {
            Destroy(gameObject);
            return;
        }

        // hit paddle -> ignore
        if (other.GetComponent<Paddle>() != null) return;

        // hit brick
        var brick = other.GetComponent<Brick>();
        if (brick != null)
        {
            brick.Hit();

            // if any penetrating ball exists, bullets should pass through (do not destroy)
            bool penetratingBallPresent = false;
            foreach (var b in FindObjectsOfType<Ball>())
            {
                if (b.penetrating)
                {
                    penetratingBallPresent = true;
                    break;
                }
            }

            if (!penetratingBallPresent)
                Destroy(gameObject);

            return;
        }

    }
}
