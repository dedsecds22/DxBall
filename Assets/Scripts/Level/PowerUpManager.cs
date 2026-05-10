using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class PowerUpManager : MonoBehaviour
{
    public static PowerUpManager Instance;

    [System.Serializable]
    public class Entry
    {
        public PowerUpType type;
        public GameObject prefab; // assign prefab in inspector
        public float weight = 1f; // relative rarity
    }

    public Entry[] entries;
    [Range(0f,1f)]
    public float spawnChance = 0.2f; // e.g. 20%

    List<Entry> entryList;
    float totalWeight = 0f;

    public float minimumBrickY = -4f; // example threshold for "below the play area"

    // limit simultaneous falling pickup power-ups
    public int maxActivePickups = 3;
    List<GameObject> activePickups = new List<GameObject>();

    void Awake()
    {
        Instance = this;
        entryList = new List<Entry>(entries ?? new Entry[0]);
        totalWeight = 0f;
        foreach (var e in entryList) totalWeight += Mathf.Max(0f, e.weight);
    }

    // Called by Brick when it gets destroyed
    public void TrySpawnPowerUp(Vector2 position)
    {
        if (entryList.Count == 0) return;

        // do not spawn if too many active pickups already
        if (activePickups.Count >= maxActivePickups) return;

        if (Random.value > spawnChance) return;

        float r = Random.value * totalWeight;
        float acc = 0f;
        foreach (var e in entryList)
        {
            acc += Mathf.Max(0f, e.weight);
            if (r <= acc)
            {
                InstantiatePowerUp(e, position);
                return;
            }
        }
    }

    void InstantiatePowerUp(Entry e, Vector2 position)
    {
        if (e.prefab == null) return;
        if (activePickups.Count >= maxActivePickups) return; // double-check
        GameObject obj = Instantiate(e.prefab, position, Quaternion.identity);
        // register active pickup so we never exceed the cap
        RegisterPickup(obj);
    }

    public void RegisterPickup(GameObject pickup)
    {
        if (pickup == null) return;
        activePickups.Add(pickup);
        // remove any null entries just in case
        activePickups.RemoveAll(x => x == null);
    }

    public void UnregisterPickup(GameObject pickup)
    {
        if (pickup == null) return;
        activePickups.Remove(pickup);
    }

    // Activation dispatcher
    public void Activate(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.ExpandPaddle:
                GameManager.Instance.paddle.ChangeSize(1.6f, 12f);
                break;
            case PowerUpType.ShrinkPaddle:
                GameManager.Instance.paddle.ChangeSize(0.6f, 12f);
                break;
            case PowerUpType.MiniPaddle:
                GameManager.Instance.paddle.ChangeSize(0.35f, 12f);
                break;
            case PowerUpType.SlowBall:
                foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None)) b.AddSpeed(-1f);
                break;
            case PowerUpType.SpeedBall:
                foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None)) b.AddSpeed(1f);
                break;
            case PowerUpType.Catch:
                foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None)) b.allowCatch = true;
                break;
            case PowerUpType.DoubleBall:
                // Duplicate each active ball once (simple approach)
                foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None))
                {
                    GameObject clone = Instantiate(b.gameObject, b.transform.position, Quaternion.identity);
                    clone.transform.SetParent(null);
                    var newBall = clone.GetComponent<Ball>();
                    if (newBall != null)
                    {
                        newBall.LaunchFromPowerUp();
                    }
                }
                break;
            case PowerUpType.Bomb:
                // explode nearby bricks around paddle (example radius)
                ExplodeArea( GameManager.Instance.paddle.transform.position, 3f, includeUnbreakable:false );
                break;
            case PowerUpType.BombBall:
                foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None)) b.SetExplosive(5f);
                break;
            case PowerUpType.PenetratingBall:
                foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None)) b.SetPenetrating(10f);
                break;
            case PowerUpType.NextLevel:
                GameManager.Instance.Win();
                break;
            case PowerUpType.ExtraLife:
                GameManager.Instance.AddLife(1);
                break;
            case PowerUpType.InstantLoss:
                GameManager.Instance.AddLife(-1);
                break;
            case PowerUpType.NormalizeLevel:
                NormalizeLevel();
                break;
            case PowerUpType.Gun:
                GameManager.Instance.paddle.EnableGuns(12f);
                break;
            case PowerUpType.BringDown:
                BringDownAllBricks(1);
                break;
            case PowerUpType.BombifyNeighbors:
                BombifyAllBombBricks();
                break;
            default:
                Debug.LogWarning("PowerUpManager: unhandled type " + type);
                break;
        }
    }

    public void ExplodeArea(Vector2 center, float radius, bool includeUnbreakable)
    {
        Collider2D[] cols = Physics2D.OverlapCircleAll(center, radius);
        foreach (var c in cols)
        {
            var brick = c.GetComponent<Brick>();
            if (brick != null)
            {
                brick.Explode(includeUnbreakable);
                if(brick.type == BrickType.Bomb)
                {
                    // chain reaction for bombs
                    ExplodeArea(brick.transform.position, radius, includeUnbreakable);
                }
            }
        }
    }

    void NormalizeLevel()
    {
        foreach (var b in FindObjectsByType<Brick>(FindObjectsSortMode.None))
        {
            // convert unbreakable -> barna breakable
            if (b.isUnbreakable || b.isBeforeUnbreakable)
            {
                b.ConvertUnbreakableToBrown();
            }

            // reveal hidden, and convert multi-life greys into single-hit black
            if (b.isHidden || b.maxHealth > 1 || b.type == BrickType.Gray || b.type == BrickType.DarkGray)
            {
                b.NormalizeToSingleHit();
            }
        }

        // Recount breakable bricks so GameManager win condition remains correct
        GameManager.Instance.RecountBreakableBricks();
    }

    void BringDownAllBricks(int steps)
    {
        // Use your LevelLoader spacing: vertical step approx 0.4f
        float verticalStep = 0.4f;
        var bricks = FindObjectsByType<Brick>(FindObjectsSortMode.InstanceID).OrderBy(b => b.transform.position.y).ToList();

        foreach (var b in bricks)
        {
            Vector2 target = (Vector2)b.transform.position + Vector2.down * steps * verticalStep;

            // don't move below minimumY
            if (target.y < minimumBrickY) continue;

            // if something already occupies the target position, skip moving this brick
            if (Physics2D.OverlapCircle(target, 0.3f) != null) continue;

            b.transform.position = target;
        }

        GameManager.Instance.RecountBreakableBricks();
    }

    void BombifyAllBombBricks()
    {
        var bricksToConvert = new List<Brick>();
        foreach (var b in FindObjectsByType<Brick>(FindObjectsSortMode.None))
        {
            if (b.type == BrickType.Bomb)
            {
                Collider2D[] cols = Physics2D.OverlapCircleAll(b.transform.position, 0.45f);
                foreach (var c in cols)
                {
                    var brick = c.GetComponent<Brick>();
                    if (brick != null)
                        bricksToConvert.Add(brick);
                }
            }

        }
        foreach (var b in bricksToConvert)
        {
            b.ConvertToBombNeighbor();
        }
    }

    public void removeAllpowerupOnStart()
    {
        foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None))
        {
            b.allowCatch = false;
            b.currentSpeed = b.baseSpeed;
        }

        // destroy any active pickups when a level starts
        foreach (var p in activePickups.ToArray())
        {
            if (p != null) Destroy(p);
        }
        activePickups.Clear();
    }
}