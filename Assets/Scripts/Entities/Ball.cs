using UnityEngine;
using System.Collections;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Ball : MonoBehaviour
{
    Rigidbody2D rb;
    Collider2D col;

    // base and dynamic speed
    public float baseSpeed = 6f;
    public float currentSpeed;
    public float maxSpeed = 12f;
    public float minSpeed = 1f;

    // how much to speed up after each bounce
    [Tooltip("Amount to increase speed after each bounce")]
    public float speedIncrementPerBounce = 0.05f;

    bool isAttached = true;

    Paddle paddle;

    Vector3 offset;

    // powerup state
    public bool allowCatch = false;
    Coroutine speedCoroutine;
    bool explosive = false;
    public bool penetrating = false;

    // track modified brick colliders when penetrating so we can restore their state
    List<(Collider2D collider, bool originalIsTrigger)> modifiedBrickColliders = new List<(Collider2D, bool)>();

    // horizontal-stuck detection (prevents perfectly horizontal motion)
    [Tooltip("If absolute Y component of velocity < this value, consider 'horizontal'")]
    public float horizontalYThreshold = 0.05f;
    [Tooltip("Time in seconds the ball must remain nearly horizontal before applying a nudge")]
    public float horizontalStuckDetectionTime = 0.8f;
    [Tooltip("Base nudge angle in degrees applied to the velocity to free the ball")]
    public float horizontalNudgeAngleDeg = 8f;
    [Tooltip("Random +/- variation added to the base nudge angle")]
    public float horizontalNudgeAngleRandomRange = 4f;

    float horizontalStuckTimer = 0f;

    // for catch behavior
    Vector2? pendingLaunchDir = null;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        currentSpeed = baseSpeed;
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
            transform.position - paddle.transform.position;

        pendingLaunchDir = null;
        ResetHorizontalTimer();
        paddle.SetAttached(true);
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
        ResetHorizontalTimer();
        paddle.SetAttached(true);
    }

    // used by DoubleBall instantiation to give an initial push
    public void LaunchFromPowerUp()
    {
        isAttached = false;
        Vector2 dir = new Vector2(Random.Range(-0.6f, 0.6f), 1f).normalized;
        rb.linearVelocity = dir * currentSpeed;
        paddle.SetAttached(false);
    }

    void Launch()
    {
        isAttached = false;

        Vector2 dir =
            new Vector2(Random.Range(-0.5f, 0.5f), 1f)
            .normalized;

        rb.linearVelocity = dir * currentSpeed;

        pendingLaunchDir = null;
            paddle.SetAttached(false);
    }

    void LaunchWithDirection(Vector2 dir)
    {
        isAttached = false;
        rb.linearVelocity = dir * currentSpeed;
        pendingLaunchDir = null;
        paddle.SetAttached(false);
    }

    void FixedUpdate()
    {
        if (!isAttached && rb.linearVelocity.sqrMagnitude > 0.01f)
            rb.linearVelocity =
                rb.linearVelocity.normalized * currentSpeed;

        // check for horizontal stuck condition every physics step
        CheckHorizontalStuck(Time.fixedDeltaTime);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        var paddleComp = collision.gameObject.GetComponent<Paddle>();
        if (paddleComp)
        {
            ResetHorizontalTimer();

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
            ResetHorizontalTimer();

            if (explosive)
            {
                PowerUpManager.Instance.ExplodeArea(brick.transform.position, 0.8f, true);
                GameManager.Instance.RecountBreakableBricks();
                return;
            }

            brick.Hit();

            // after a brick collision bounce, slightly increase speed
            IncreaseSpeedAfterBounce();
        }
    }

    // Trigger handler for penetrating mode (some bricks' colliders become triggers)
    void OnTriggerEnter2D(Collider2D other)
    {

        //still handling paddle and wall collisions even in trigger mode
        var paddleComp = other.GetComponent<Paddle>();
        var wallComp = other.GetComponent<Wall>();
        if (paddleComp || wallComp)
        {
            ResetHorizontalTimer();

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
                // reflection for walls
                Vector2 normal = other.transform.up; // assuming wall's up is its normal
                Vector2 incoming = rb.linearVelocity.normalized;
                Vector2 reflected = Vector2.Reflect(incoming, normal);
                rb.linearVelocity = reflected * currentSpeed;

                IncreaseSpeedAfterBounce();
                return;
            }
            // still handle bounce from paddle even when trigger
            Vector2 bounceDir = ComputeBounceDirection(transform.position.x, other.transform, other);
            rb.linearVelocity = bounceDir * currentSpeed;

            IncreaseSpeedAfterBounce();
            return;
        }

        Brick brick = other.GetComponent<Brick>();
        if (brick != null)
        {
            ResetHorizontalTimer();

            if (explosive)
            {
                PowerUpManager.Instance.ExplodeArea(brick.transform.position, 0.8f, true);
                return;
            }

            if (penetrating)
            {
                brick.Hit();
                return;
            }

            brick.Hit();

            // trigger-mode brick contact also considered a bounce for speed increase
            IncreaseSpeedAfterBounce();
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
        rb.linearVelocity = dir * currentSpeed;
        IncreaseSpeedAfterBounce();
    }

    void IncreaseSpeedAfterBounce()
    {
        currentSpeed = Mathf.Min(maxSpeed, currentSpeed + speedIncrementPerBounce);
    }

    // public API to immediately change speed (used by powerups)
    public void AddSpeed(float delta)
    {
        currentSpeed = Mathf.Clamp(currentSpeed + delta, minSpeed, maxSpeed);
    }

    // Simple public API for legacy/time-limited powerups (kept for compatibility)
    public void ModifySpeed(float factor, float duration)
    {
        if (speedCoroutine != null) StopCoroutine(speedCoroutine);
        speedCoroutine = StartCoroutine(DoModifySpeed(factor, duration));
    }

    IEnumerator DoModifySpeed(float factor, float duration)
    {
        float original = currentSpeed;
        currentSpeed = Mathf.Clamp(original * factor, minSpeed, maxSpeed);
        yield return new WaitForSeconds(duration);
        currentSpeed = original;
        speedCoroutine = null;
    }

    public void SetExplosive(float duration)
    {
        explosive = true;
        StartCoroutine(ResetBoolAfter(() => explosive = false, duration));
    }

    public void SetPenetrating(float duration)
    {
        penetrating = true;

        modifiedBrickColliders.Clear();
        foreach (var b in FindObjectsByType<Brick>(FindObjectsSortMode.None))
        {
            var c = b.GetComponent<Collider2D>();
            if (c != null)
            {
                modifiedBrickColliders.Add((c, c.isTrigger));
                c.isTrigger = true;
            }
        }

        // temporarily reduce powerup spawn chance to balance
        if (PowerUpManager.Instance != null)
            PowerUpManager.Instance.spawnChance = Mathf.Max(0f, PowerUpManager.Instance.spawnChance / 2f);

        StartCoroutine(ResetPenetratingAfter(duration));
    }

    IEnumerator ResetPenetratingAfter(float duration)
    {
        yield return new WaitForSeconds(duration);
        penetrating = false;

        foreach (var entry in modifiedBrickColliders)
        {
            if (entry.collider != null)
            {
                entry.collider.isTrigger = entry.originalIsTrigger;
            }
        }
        modifiedBrickColliders.Clear();

        if (PowerUpManager.Instance != null)
            PowerUpManager.Instance.spawnChance = Mathf.Min(1f, PowerUpManager.Instance.spawnChance * 2f);
    }

    System.Collections.IEnumerator ResetBoolAfter(System.Action action, float duration)
    {
        yield return new WaitForSeconds(duration);
        action();
    }

    // --- horizontal-stuck helpers ---
    void ResetHorizontalTimer()
    {
        horizontalStuckTimer = 0f;
    }

    void CheckHorizontalStuck(float delta)
    {
        if (isAttached) { ResetHorizontalTimer(); return; }

        Vector2 vel = rb != null ? rb.linearVelocity : Vector2.zero;
        if (vel.sqrMagnitude < 0.0001f)
        {
            ResetHorizontalTimer();
            return;
        }

        float absY = Mathf.Abs(vel.normalized.y);
        if (absY < horizontalYThreshold)
        {
            horizontalStuckTimer += delta;
            if (horizontalStuckTimer >= horizontalStuckDetectionTime)
            {
                ApplyHorizontalNudge();
                ResetHorizontalTimer();
            }
        }
        else
        {
            ResetHorizontalTimer();
        }
    }

    void ApplyHorizontalNudge()
    {
        if (rb == null) return;

        Vector2 dir = rb.linearVelocity.normalized;

        // choose small random angle and random sign (up/down)
        float angleDeg = horizontalNudgeAngleDeg + Random.Range(-horizontalNudgeAngleRandomRange, horizontalNudgeAngleRandomRange);
        float sign = Random.value < 0.5f ? 1f : -1f;
        float angleRad = sign * angleDeg * Mathf.Deg2Rad;

        float cos = Mathf.Cos(angleRad);
        float sin = Mathf.Sin(angleRad);

        // rotate vector by angleRad
        Vector2 rotated = new Vector2(
            cos * dir.x - sin * dir.y,
            sin * dir.x + cos * dir.y
        ).normalized;

        // ensure we have a sufficient vertical component; if still too small, force a small Y
        if (Mathf.Abs(rotated.y) < 0.05f)
        {
            rotated.y = Mathf.Sign(rotated.y) != 0 ? Mathf.Sign(rotated.y) * 0.08f : 0.08f * (Random.value < 0.5f ? 1f : -1f);
            rotated = rotated.normalized;
        }

        rb.linearVelocity = rotated * currentSpeed;
    }
}