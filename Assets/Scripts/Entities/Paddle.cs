using UnityEngine;
using System.Collections;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public class Paddle : MonoBehaviour
{

    Camera cam;

    public float minX = -7.5f;
    public float maxX = 7.5f;

    // Animator (drive animations based on state)
    public Animator animator;
    public PaddleState currentState { get; private set; } = PaddleState.Idle;

    // Gun fields
    public float gunFireCooldown = 0.4f;
    public GameObject bulletPrefab;    // assign bullet prefab in Inspector
    public float bulletOffsetX = 0.6f; // horizontal offset from paddle center for bullets
    public float bulletSpawnY = 0.3f;  // vertical offset for spawn position

    bool gunsActive = false;
    bool ballAttached = false;
    float lastFireTime = -999f;


    void Awake()
    {
        cam = Camera.main;
        // initialize animator parameter if present
        ApplyState();
    }
    void Start()
    {
    }

    void Update()
    {
        FollowMouse();
        HandleShootingInput();
    }

    void FollowMouse()
    {
        Vector3 mousePos;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        // New Input System
        var pos = Mouse.current?.position.ReadValue() ?? Vector2.zero;
        mousePos = new Vector3(pos.x, pos.y, 0f);
#else
        // Legacy Input Manager
        mousePos = Input.mousePosition;
#endif

        mousePos.z = -cam.transform.position.z;

        Vector3 worldPos = cam.ScreenToWorldPoint(mousePos);

        transform.position = new Vector3(
            Mathf.Clamp(worldPos.x, minX, maxX),
            transform.position.y,
            transform.position.z
        );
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
        // spawn left and right bullets
        Vector3 leftPos = transform.position + new Vector3(-bulletOffsetX * transform.localScale.x, bulletSpawnY, 0f);
        Vector3 rightPos = transform.position + new Vector3(bulletOffsetX * transform.localScale.x, bulletSpawnY, 0f);

        GameObject left = Instantiate(bulletPrefab, leftPos, Quaternion.identity);
        GameObject right = Instantiate(bulletPrefab, rightPos, Quaternion.identity);

        left.transform.SetParent(null);
        right.transform.SetParent(null);
    }

    // Power-up API:

    public void ChangeSize(float multiplier, float duration)
    {
        StopAllCoroutines();
        StartCoroutine(DoChangeSize(multiplier, duration));
    }

    System.Collections.IEnumerator DoChangeSize(float multiplier, float duration)
    {
        Vector3 original = transform.localScale;
        transform.localScale = new Vector3(original.x * multiplier, original.y, original.z);
        maxX = 7.15f - (transform.localScale.x - 1f) * 0.5f; // adjust boundaries based on new size
        minX = -maxX;
        yield return new WaitForSeconds(duration);
        transform.localScale = original;
        // after size restore, ensure animator state is accurate
        ApplyState();
    }

    public void EnableGuns(float duration)
    {
        StopCoroutine(nameof(DoEnableGuns));
        StartCoroutine(DoEnableGuns(duration));
    }

    System.Collections.IEnumerator DoEnableGuns(float duration)
    {
        gunsActive = true;
        ApplyState();
        lastFireTime = -999f;

        yield return new WaitForSeconds(duration);

        gunsActive = false;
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
        {
            // animator expects an int parameter named "PaddleState"
            animator.SetInteger("PaddleState", (int)currentState);
        }
    }
}
