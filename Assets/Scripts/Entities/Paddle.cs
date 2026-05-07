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

    void Awake()
    {
        cam = Camera.main;
    }
    void Start()
    {
        /*float halfWidth = cam.orthographicSize * cam.aspect;

        minX = -halfWidth;
        maxX = halfWidth;*/
    }

    void Update()
    {
        FollowMouse();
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
    }

    public void EnableGuns(float duration)
    {
        // rudimentary skeleton: spawn/enable two gun objects attached to paddle for duration
        StartCoroutine(DoEnableGuns(duration));
    }

    System.Collections.IEnumerator DoEnableGuns(float duration)
    {
        // Implementation detail: create simple gun prefabs or child objects that spawn bullets on click.
        Debug.Log("EnableGuns: implement gun visuals + shooting logic (spawn bullets on click).");
        yield return new WaitForSeconds(duration);
        Debug.Log("EnableGuns: expired.");
    }
}
