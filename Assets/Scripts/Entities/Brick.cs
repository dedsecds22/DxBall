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
    bool isExploding = false;

    void Awake()
    {
        health = maxHealth;
        animator = GetComponent<Animator>();
        if (isHidden)
        {
            GetComponent<SpriteRenderer>().enabled = false;
            animator.enabled = false; // disable animator for hidden bricks to avoid unnecessary updates
        }
    }

    void Start()
    {
        GameManager.Instance.RegisterBrick(this);
    }
    public void Initialize(BrickType brickType)
    {
        type = brickType;
    }

    public void Hit()
    {
        if (isExploding)
            return;

        bool penetratingBallPresent = false;
        foreach (var ball in FindObjectsByType<Ball>(FindObjectsSortMode.None))
        {
            if (ball.penetrating)
            {
                penetratingBallPresent = true;
                break;
            }
        }
        if (penetratingBallPresent)
        {
            DestroyBrick();
            return;
        }
        if (isUnbreakable)
        {
            return;
        }
        if (isHidden)
        {
            isHidden = false;
            GetComponent<SpriteRenderer>().enabled = true;
            animator.enabled = true; // re-enable animator for revealed bricks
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
        if ((health == 1) && (type == BrickType.DarkGray))
        {
            type = BrickType.Black;
            var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
            if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
            animator?.SetInteger("black", 1);
        }

        if (health <= 0)
        {
            if (type == BrickType.Bomb)
            {
                // bomb: animation + chain reaction are handled in Explode
                Explode(true);
            }
            else
            {
                DestroyBrick();
                GameManager.Instance.BrickDestroyed(this);
            }
        }
    }

    void DestroyBrick()
    {
        // spawn powerup before actual gameobject destroy so manager can use position
        PowerUpManager.Instance?.TrySpawnPowerUp(transform.position);
        Destroy(gameObject);
    }

    // Force-destroy (used by bombs / explosions)
    public void Explode(bool includeUnbreakable = false)
    {
        if (isExploding) return;
        if (!includeUnbreakable && isUnbreakable) return;

        isExploding = true;

        bool wasBreakable = !isUnbreakable;
        isUnbreakable = false;

        // make sure OverlapCircle can't find this brick again
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        // bomb chain reaction (neighbors); safe because of isExploding guard
        if (type == BrickType.Bomb)
            PowerUpManager.Instance.ExplodeArea(transform.position, 0.67f, true);

        if (animator != null)
        {
            StartCoroutine(PlayExplodeAndDestroy(wasBreakable));
        }
        else
        {
            DestroyBrick();
            if (wasBreakable)
                GameManager.Instance.BrickDestroyed(this);
        }
    }

    IEnumerator PlayExplodeAndDestroy(bool wasBreakable)
    {
        // a hidden brick has a disabled renderer, make it visible for the animation
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = true;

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

        if (wasBreakable)
            GameManager.Instance.BrickDestroyed(this);
    }

    // Convert a brick to bomb-type neighbors (used by BombifyNeighbors)
    public void ConvertToBombNeighbor()
    {
        type = BrickType.Bomb;
        isUnbreakable = false;
        isBeforeUnbreakable = false;
        if (isHidden)
        {
            isHidden = false;
            GetComponent<SpriteRenderer>().enabled = true;
            animator.enabled = true;
        }
        animator?.SetTrigger("bomb");
        var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
        if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
    }

    // Normalize this brick into a single-hit breakable brick (black)
    public void NormalizeToSingleHit()
    {
        if (isHidden)
        {
            isHidden = false;
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = true;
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
    }

    // Convert unbreakable brick to brown breakable brick and update sprite
    public void ConvertUnbreakableToBrown()
    {
        if (!isUnbreakable && !isBeforeUnbreakable) return;

        isUnbreakable = false;
        isBeforeUnbreakable = false;

        maxHealth = 1;
        health = 1;

        type = BrickType.barna;
        animator?.SetInteger("barna", 1);
        var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
        if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
    }
}