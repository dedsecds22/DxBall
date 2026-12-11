using UnityEngine;
using System.Collections;

public class Brick : MonoBehaviour
{
    public BrickType type;

    public int maxHealth = 1;
    int health;

    public bool isUnbreakable = false;

    public bool isHidden = false;

    public bool isBeforeUnbreakable = false;

    const string ExplodeTrigger = "explode";

    Animator animator;
    bool isRemoved = false; // already destroyed / exploding

    // true while this brick must be destroyed to complete the level
    public bool CountsForWin => !isRemoved && !isUnbreakable && !isBeforeUnbreakable;

    Collider2D brickCollider;
    bool originalIsTrigger;
    bool specialScoring;

    void Awake()
    {
        health = maxHealth;
        specialScoring = isHidden || maxHealth > 1;
        animator = GetComponent<Animator>();
        brickCollider = GetComponent<Collider2D>();
        if (brickCollider != null)
            originalIsTrigger = brickCollider.isTrigger;

        if (isHidden)
        {
            GetComponent<SpriteRenderer>().enabled = false;
            if (animator != null) animator.enabled = false;
        }
    }

    void Start()
    {
        GameManager.Instance.RegisterBrick(this);

        // bricks created while penetration is active must be passable too
        if (PowerUpManager.Instance != null && PowerUpManager.Instance.PenetrationActive)
            SetPenetrable(true);
    }

    // called by PowerUpManager when penetration starts / ends
    public void SetPenetrable(bool on)
    {
        if (isRemoved || brickCollider == null) return;
        brickCollider.isTrigger = on || originalIsTrigger;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.BrickDisposed(this);
    }

    public void Initialize(BrickType brickType)
    {
        type = brickType;
    }

    int DirectDestructionPoints(Ball ball)
    {
        if (specialScoring)
            return 40;

        if (ball == null)
            return 10;

        float speedRange = ball.maxSpeed - ball.minSpeed;
        float speedFactor = speedRange > 0f
            ? Mathf.Clamp01((ball.currentSpeed - ball.minSpeed) / speedRange)
            : 0f;

        return Mathf.RoundToInt(Mathf.Lerp(10f, 20f, speedFactor));
    }

    public void Hit(Ball ball = null)
    {
        if (isRemoved)
            return;

        if (PowerUpManager.Instance != null && PowerUpManager.Instance.PenetrationActive)
        {
            if (specialScoring)
                GameManager.Instance?.AddScore(10);

            DestroyBrick(DirectDestructionPoints(ball));
            return;
        }

        if (isUnbreakable)
            return;

        if (specialScoring)
            GameManager.Instance?.AddScore(10);

        if (isHidden)
        {
            isHidden = false;
            GetComponent<SpriteRenderer>().enabled = true;
            if (animator != null) animator.enabled = true;
            return;
        }

        if (isBeforeUnbreakable)
        {
            isBeforeUnbreakable = false;
            isUnbreakable = true;
            type = BrickType.Unbreakable;
            animator?.SetInteger("barna", 2);
            var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
            if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
            return;
        }

        health--;

        if (health == 2 && type == BrickType.Gray)
        {
            type = BrickType.DarkGray;
            var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
            if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
            animator?.SetInteger("black", 2);
        }

        if (health == 1 && type == BrickType.DarkGray)
        {
            type = BrickType.Black;
            var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
            if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
            animator?.SetInteger("black", 1);
        }

        if (health <= 0)
        {
            int points = DirectDestructionPoints(ball);

            if (type == BrickType.Bomb)
                Explode(true, points);
            else
                DestroyBrick(points);
        }
    }

    // marks the brick as gone exactly once and notifies the GameManager
    void MarkRemoved(int points)
    {
        isRemoved = true;

        // OverlapCircle / collisions must not find it again
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        if (GameManager.Instance != null)
            GameManager.Instance.BrickRemoved(this, points);
    }

    void DestroyBrick(int points)
    {
        if (isRemoved) return;

        MarkRemoved(points);
        PowerUpManager.Instance?.TrySpawnPowerUp(transform.position);
        Destroy(gameObject);
    }

    // Force-destroy (used by bombs / explosions)
    public void Explode(bool includeUnbreakable = false, int points = 7)
    {
        if (isRemoved) return;
        if (!includeUnbreakable && isUnbreakable) return;

        isUnbreakable = false;
        MarkRemoved(points);

        // bomb chain reaction; safe because of the isRemoved guard
        if (type == BrickType.Bomb)
            PowerUpManager.Instance?.ExplodeArea(transform.position, 0.5f, true);

        if (animator != null)
        {
            StartCoroutine(PlayExplodeAndDestroy());
        }
        else
        {
            PowerUpManager.Instance?.TrySpawnPowerUp(transform.position);
            Destroy(gameObject);
        }
    }

    IEnumerator PlayExplodeAndDestroy()
    {
        // hidden bricks have a disabled renderer/animator
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = true;
        animator.enabled = true;

        PowerUpManager.Instance?.TrySpawnPowerUp(transform.position);

        animator.SetTrigger(ExplodeTrigger);

        float wait = 0.4f; // default
        bool found = false;
        var controller = animator.runtimeAnimatorController;
        if (controller != null)
        {
            foreach (var clip in controller.animationClips)
            {
                if (string.Equals(clip.name, ExplodeTrigger, System.StringComparison.OrdinalIgnoreCase))
                {
                    wait = clip.length;
                    found = true;
                    break;
                }
            }
        }
        if (!found)
            Debug.LogWarning($"Brick {gameObject.name}: explode clip not found, using default wait time.");

        yield return new WaitForSeconds(wait);

        Destroy(gameObject);
    }

    // Convert a brick to bomb-type neighbors (used by BombifyNeighbors)
    public void ConvertToBombNeighbor()
    {
        if (isRemoved) return;

        type = BrickType.Bomb;
        isUnbreakable = false;
        isBeforeUnbreakable = false;
        if (isHidden)
        {
            isHidden = false;
            GetComponent<SpriteRenderer>().enabled = true;
            if (animator != null) animator.enabled = true;
        }
        animator?.SetTrigger("bomb");
        var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
        if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;

        GameManager.Instance.RefreshBrick(this);
    }

    // Normalize this brick into a single-hit breakable brick (black)
    public void NormalizeToSingleHit()
    {
        if (isRemoved) return;

        if (isHidden)
        {
            isHidden = false;
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = true;
            if (animator != null) animator.enabled = true;
            GameManager.Instance.RefreshBrick(this);
            return;
        }

        isUnbreakable = false;
        isBeforeUnbreakable = false;

        maxHealth = 1;
        health = 1;

        if (type == BrickType.Gray || type == BrickType.DarkGray)
        {
            type = BrickType.Black;
            animator?.SetInteger("black", 1);
        }
        var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
        if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;

        GameManager.Instance.RefreshBrick(this);
    }

    // Convert unbreakable brick to brown breakable brick and update sprite
    public void ConvertUnbreakableToBrown()
    {
        if (isRemoved) return;
        if (!isUnbreakable && !isBeforeUnbreakable) return;

        isUnbreakable = false;
        isBeforeUnbreakable = false;

        maxHealth = 1;
        health = 1;

        type = BrickType.barna;
        animator?.SetInteger("barna", 1);
        var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
        if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;

        GameManager.Instance.RefreshBrick(this);
    }
}