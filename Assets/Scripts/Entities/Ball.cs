using UnityEngine;
using System.Collections;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Ball : MonoBehaviour
{
    Rigidbody2D rb;
    Collider2D col;

    public float speed = 8f;

    bool isAttached = true;

    Paddle paddle;

    Vector3 offset;

    // powerup state
    public bool allowCatch = false;
    Coroutine speedCoroutine;
    bool explosive = false;
    bool penetrating = false;

    // for catch behavior
    Vector2? pendingLaunchDir = null;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
    }

    void Start()
    {
        // Prefer GameManager-provided paddle, but fall back to scene search
        if (GameManager.Instance != null && GameManager.Instance.paddle != null)
        {
            paddle = GameManager.Instance.paddle;
        }
        else
        {
            paddle = FindObjectOfType<Paddle>();
            if (paddle == null)
            {
                Debug.LogError("Ball.Start: Paddle not found. Assign the Paddle in GameManager or place a Paddle in the scene.");
                isAttached = false; // prevent Update from accessing paddle
                return;
            }
            else
            {
                Debug.LogWarning("Ball.Start: Paddle was not set on GameManager. Falling back to FindObjectOfType<Paddle>().");
            }
        }

        AttachToPaddle();
    }

    void Update()
    {
        if (!isAttached || paddle == null)
            return;

        transform.position =
            paddle.transform.position + offset;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        // New Input System: left mouse button / primary click
        if (Mouse.current?.leftButton.wasPressedThisFrame == true)
        {
            if (pendingLaunchDir.HasValue)
                LaunchWithDirection(pendingLaunchDir.Value);
            else
                Launch();
        }
#else
        // Legacy Input Manager
        if (Input.GetMouseButtonDown(0))
        {
            if (pendingLaunchDir.HasValue)
                LaunchWithDirection(pendingLaunchDir.Value);
            else
                Launch();
        }
#endif
    }

    // default Attach - center above paddle (used on level start and on lose)
    public void AttachToPaddle()
    {
        if (paddle == null)
        {
            Debug.LogError("AttachToPaddle: paddle is null.");
            isAttached = false;
            return;
        }

        isAttached = true;

        rb.linearVelocity = Vector2.zero;

        transform.position =
            paddle.transform.position + new Vector3(0f, 0.3f, 0f);

        offset =
            transform.position -
            paddle.transform.position;

        pendingLaunchDir = null;
    }

    // attach at specific local offset (used for catch: keep ball where it hit the paddle)
    public void AttachToPaddleAtOffset(Vector3 localOffset, Vector2? launchDir = null)
    {
        if (paddle == null)
        {
            Debug.LogError("AttachToPaddleAtOffset: paddle is null.");
            isAttached = false;
            return;
        }

        isAttached = true;
        rb.linearVelocity = Vector2.zero;

        offset = localOffset;
        transform.position = paddle.transform.position + offset;

        pendingLaunchDir = launchDir;
    }

    // used by DoubleBall instantiation to give an initial push
    public void LaunchFromPowerUp()
    {
        isAttached = false;
        Vector2 dir = new Vector2(Random.Range(-0.6f, 0.6f), 1f).normalized;
        rb.linearVelocity = dir * speed;
    }

    void Launch()
    {
        isAttached = false;

        Vector2 dir =
            new Vector2(Random.Range(-0.5f, 0.5f), 1f)
            .normalized;

        rb.linearVelocity = dir * speed;

        pendingLaunchDir = null;
    }

    void LaunchWithDirection(Vector2 dir)
    {
        isAttached = false;
        rb.linearVelocity = dir * speed;
        pendingLaunchDir = null;
    }

    void FixedUpdate()
    {
        if (!isAttached && rb.linearVelocity.sqrMagnitude > 0.01f)
            rb.linearVelocity =
                rb.linearVelocity.normalized * speed;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        var paddleComp = collision.gameObject.GetComponent<Paddle>();
        if (paddleComp)
        {
            if (allowCatch)
            {
                // compute the bounce direction that WOULD have happened, store it and attach at hit offset
                Vector2 dir = ComputeBounceDirection(transform.position.x, collision.transform, collision.collider);
                Vector3 localOffset = transform.position - collision.transform.position;
                AttachToPaddleAtOffset(localOffset, dir);
                return;
            }
            BounceFromPaddle(collision);
            return;
        }

        Brick brick =
            collision.gameObject.GetComponent<Brick>();

        if (brick != null)
        {
            if (explosive)
            {
                // explode area and destroy this ball
                PowerUpManager.Instance.ExplodeArea(brick.transform.position, 0.8f, true);
                //Destroy(gameObject);
                return;
            }

            if (penetrating)
            {
                // penetrating: destroy brick but do not change trajectory
                brick.Hit();
                return;
            }

            brick.Hit();
        }
    }

    // Trigger handler for penetrating mode (ball collider isTrigger = true)
    void OnTriggerEnter2D(Collider2D other)
    {

        //still handling paddle and wall collisions even in trigger mode
        var paddleComp = other.GetComponent<Paddle>();
        var wallComp = other.GetComponent<Wall>();
        if (paddleComp || wallComp)
        {
            if (allowCatch)
            {
                // compute expected direction and attach
                Vector2 dir = ComputeBounceDirection(transform.position.x, other.transform, other);
                Vector3 localOffset = transform.position - other.transform.position;
                AttachToPaddleAtOffset(localOffset, dir);
                allowCatch = false;
                return;
            }
            if (wallComp)
            {
                // simple bounce for walls (could be improved with actual reflection logic)
                //rb.linearVelocity = new Vector2(rb.linearVelocity.x, -rb.linearVelocity.y);
                //improve bounce logic to handle angled walls and preserve speed
                Vector2 normal = other.transform.up; // assuming wall's up is its normal
                Vector2 incoming = rb.linearVelocity.normalized;
                Vector2 reflected = Vector2.Reflect(incoming, normal);
                rb.linearVelocity = reflected * speed;
                return;
            }
            // still handle bounce from paddle even when trigger
            Vector2 bounceDir = ComputeBounceDirection(transform.position.x, other.transform, other);
            rb.linearVelocity = bounceDir * speed;
            return;
        }

        Brick brick = other.GetComponent<Brick>();
        if (brick != null)
        {
            if (explosive)
            {
                PowerUpManager.Instance.ExplodeArea(brick.transform.position, 0.8f, true);
                //Destroy(gameObject);
                return;
            }

            if (penetrating)
            {
                brick.Hit();
                return;
            }

            brick.Hit();
        }
    }

    // helper to compute bounce vector from paddle given ballX and paddle collider
    Vector2 ComputeBounceDirection(float ballX, Transform paddleTransform, Collider2D paddleCollider)
    {
        float offsetX = ballX - paddleTransform.position.x;
        float width = paddleCollider.bounds.size.x;
        float normalized = offsetX / width;
        Vector2 dir = new Vector2(normalized * 2f, 1f).normalized;
        return dir;
    }

    void BounceFromPaddle(Collision2D collision)
    {
        Vector2 dir = ComputeBounceDirection(transform.position.x, collision.transform, collision.collider);
        rb.linearVelocity = dir * speed;
    }

    // Simple public API for powerups:
    public void ModifySpeed(float factor, float duration)
    {
        if (speedCoroutine != null) StopCoroutine(speedCoroutine);
        speedCoroutine = StartCoroutine(DoModifySpeed(factor, duration));
    }

    IEnumerator DoModifySpeed(float factor, float duration)
    {
        float original = speed;
        speed = original * factor;
        yield return new WaitForSeconds(duration);
        speed = original;
        speedCoroutine = null;
    }

    public void SetExplosive(float duration)
    {
        explosive = true;
        StartCoroutine(ResetBoolAfter(() => explosive = false, duration));
    }

    public void SetPenetrating(float duration)
    {
        // set collider to trigger so physics won't produce bounce; use trigger handlers
        penetrating = true;
        if (col != null) col.isTrigger = true;
        StartCoroutine(ResetPenetratingAfter(duration));
    }

    IEnumerator ResetPenetratingAfter(float duration)
    {
        yield return new WaitForSeconds(duration);
        penetrating = false;
        if (col != null) col.isTrigger = false;
    }

    System.Collections.IEnumerator ResetBoolAfter(System.Action action, float duration)
    {
        yield return new WaitForSeconds(duration);
        action();
    }
}