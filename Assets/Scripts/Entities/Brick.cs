using UnityEngine;

public class Brick : MonoBehaviour
{
    public BrickType type;

    public int maxHealth = 1;
    int health;

    public bool isUnbreakable = false;

    public bool isHidden = false;

    public bool isBeforeUnbreakable = false;


    void Awake()
    {
        health = maxHealth;

        if (isHidden)
            GetComponent<SpriteRenderer>().enabled = false;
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
        bool penetratingBallPresent = false;
        foreach (var ball in FindObjectsByType<Ball>(FindObjectsSortMode.None))
        {
            if (ball.penetrating)
            {
                penetratingBallPresent = true;
                break;
            }
        }
        if (penetratingBallPresent) {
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
            return;
        }

        if (isBeforeUnbreakable)
        {
            isBeforeUnbreakable = false;
            isUnbreakable = true;
            type = BrickType.Unbreakable;
            var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
            if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
            return;
        }

        health--;

        if (health == 2  && type == BrickType.Gray)
        {
            type = BrickType.DarkGray;
            var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
            if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
        }
        if ((health == 1) && (type == BrickType.DarkGray))
        {
            type = BrickType.Black;
            var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
            if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
        }

        if (health <= 0)
        {
            DestroyBrick();
            GameManager.Instance.BrickDestroyed(this);
            if(type == BrickType.Bomb)
            {
                // Bomb effect: destroy neighbors
                PowerUpManager.Instance.ExplodeArea(transform.position, 0.67f, true);
            }
        }
    }

    void DestroyBrick()
    {
        // spawn powerup before actual gameobject destroy so manager can use position
        PowerUpManager.Instance?.TrySpawnPowerUp(transform.position);
        Destroy(gameObject);
    }
    // Force-destroy (used by bombs)
    public void Explode(bool includeUnbreakable = false)
    {
        if (!includeUnbreakable && isUnbreakable) return;

        bool wasBreakable = !isUnbreakable;
        // mark breakable so GameManager counting works
        if (isUnbreakable) isUnbreakable = false;

        DestroyBrick();

        if (wasBreakable)
            GameManager.Instance.BrickDestroyed(this);
    }

    // Convert a brick to bomb-type neighbors (used by BombifyNeighbors)
    public void ConvertToBombNeighbor()
    {
        // This is a simple marker change; actual effect handled in PowerUpManager logic
        type = BrickType.Bomb;
        isUnbreakable = false;
        isBeforeUnbreakable = false;
        var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
        if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
    }

    // Normalize this brick into a single-hit breakable brick (black)
    public void NormalizeToSingleHit()
    {
        // unhide and make breakable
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

        type = BrickType.Black;
        var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
        if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
    }

    // Convert unbreakable brick to brown breakable brick and update sprite
    public void ConvertUnbreakableToBrown()
    {
        if (!isUnbreakable) return;

        isUnbreakable = false;
        isBeforeUnbreakable = false;

        maxHealth = 1;
        health = 1;

        type = BrickType.barna;
        var sprite = BrickRegistry.Instance.GetPrefab(type)?.GetComponent<SpriteRenderer>()?.sprite;
        if (sprite != null) GetComponent<SpriteRenderer>().sprite = sprite;
    }
}
