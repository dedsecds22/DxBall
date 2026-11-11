using UnityEngine;
using System.Collections;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public class Paddle : MonoBehaviour
{
    Camera cam;

    [Header("Playfield limits")]
    [Tooltip("Optional. If empty, the left/right Wall objects are found automatically.")]
    public Collider2D leftWall;
    public Collider2D rightWall;
    [Tooltip("Fallback inner edges of the playfield, only used if no walls are found")]
    public float minX = -7.15f;
    public float maxX = 7.15f;

    // Animator (drive animations based on state)
    public Animator animator;
    public PaddleState currentState { get; private set; } = PaddleState.Idle;

    // Gun fields
    public float gunFireCooldown = 0.4f;
    public GameObject bulletPrefab;
    public float bulletOffsetX = 0.6f;
    public float bulletSpawnY = 0.3f;

    bool gunsActive = false;
    bool ballAttached = false;
    float lastFireTime = -999f;

    Collider2D paddleCollider;
    Vector3 baseScale;
    Coroutine sizeRoutine;
    Coroutine gunRoutine;

    void Awake()
    {
        cam = Camera.main;
        paddleCollider = GetComponent<Collider2D>();
        baseScale = transform.localScale;
        ApplyState();
    }

    void Start()
    {
        ResolveWalls();
    }

    void Update()
    {
        FollowMouse();
        HandleShootingInput();
    }

    // finds the leftmost and rightmost Wall if they are not assigned
    void ResolveWalls()
    {
        if (leftWall != null && rightWall != null) return;

        Collider2D left = null, right = null;
        foreach (var w in FindObjectsByType<Wall>(FindObjectsSortMode.None))
        {
            var c = w.GetComponent<Collider2D>();
            if (c == null) continue;

            if (left == null || c.bounds.center.x < left.bounds.center.x) left = c;
            if (right == null || c.bounds.center.x > right.bounds.center.x) right = c;
        }

        if (left == right) return; // not enough walls to decide

        if (leftWall == null) leftWall = left;
        if (rightWall == null) rightWall = right;
    }

    void FollowMouse()
    {
        Vector3 mousePos;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var pos = Mouse.current?.position.ReadValue() ?? Vector2.zero;
        mousePos = new Vector3(pos.x, pos.y, 0f);
#else
        mousePos = Input.mousePosition;
#endif

        mousePos.z = -cam.transform.position.z;

        Vector3 worldPos = cam.ScreenToWorldPoint(mousePos);

        // inner edges of the walls, current half width of the paddle
        float left = leftWall != null ? leftWall.bounds.max.x : minX;
        float right = rightWall != null ? rightWall.bounds.min.x : maxX;
        float half = paddleCollider != null
            ? paddleCollider.bounds.extents.x
            : transform.localScale.x * 0.5f;

        float lo = left + half;
        float hi = right - half;

        float x = lo > hi ? (left + right) * 0.5f : Mathf.Clamp(worldPos.x, lo, hi);

        transform.position = new Vector3(x, transform.position.y, transform.position.z);
    }

    void HandleShootingInput()
    {
        if (!gunsActive || bulletPrefab == null) return;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        bool fired = Mouse.current?.leftButton.wasPressedThisFrame == true;
#else
        bool fired = Input.GetMouseButtonDown(0);
#endif
        if (!fired) return;

        if (Time.time - lastFireTime < gunFireCooldown) return;

        FireGuns();
        lastFireTime = Time.time;
    }

    void FireGuns()
    {
        Vector3 leftPos = transform.position + new Vector3(-bulletOffsetX * transform.localScale.x, bulletSpawnY, 0f);
        Vector3 rightPos = transform.position + new Vector3(bulletOffsetX * transform.localScale.x, bulletSpawnY, 0f);

        GameObject left = Instantiate(bulletPrefab, leftPos, Quaternion.identity);
        GameObject right = Instantiate(bulletPrefab, rightPos, Quaternion.identity);

        left.transform.SetParent(null);
        right.transform.SetParent(null);
    }

    // Power-up API:

    // a new size power-up replaces the previous one (no stacking)
    public void ChangeSize(float multiplier, float duration)
    {
        if (sizeRoutine != null) StopCoroutine(sizeRoutine);
        sizeRoutine = StartCoroutine(DoChangeSize(multiplier, duration));
    }

    IEnumerator DoChangeSize(float multiplier, float duration)
    {
        transform.localScale = new Vector3(baseScale.x * multiplier, baseScale.y, baseScale.z);

        yield return new WaitForSeconds(duration);

        transform.localScale = baseScale;
        sizeRoutine = null;
    }

    public void EnableGuns(float duration)
    {
        if (gunRoutine != null) StopCoroutine(gunRoutine);
        gunRoutine = StartCoroutine(DoEnableGuns(duration));
    }

    IEnumerator DoEnableGuns(float duration)
    {
        gunsActive = true;
        ApplyState();
        lastFireTime = -999f;

        yield return new WaitForSeconds(duration);

        gunsActive = false;
        gunRoutine = null;
        ApplyState();
    }

    // called by Ball when it attaches or launches
    public void SetAttached(bool attached)
    {
        ballAttached = attached;
        ApplyState();
    }

    void ApplyState()
    {
        PaddleState desired;
        if (ballAttached && gunsActive) desired = PaddleState.AttachedWithGun;
        else if (ballAttached) desired = PaddleState.Attached;
        else if (gunsActive) desired = PaddleState.Gun;
        else desired = PaddleState.Idle;

        currentState = desired;

        if (animator != null)
            animator.SetInteger("PaddleState", (int)currentState);
    }
}
