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
        GameObject obj = Instantiate(e.prefab, position, Quaternion.identity);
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
                foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None)) b.ModifySpeed(0.6f, 10f);
                break;
            case PowerUpType.SpeedBall:
                foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None)) b.ModifySpeed(1.5f, 10f);
                break;
            case PowerUpType.Catch:
                foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None)) b.allowCatch = true;
                break;
            case PowerUpType.DoubleBall:
                // Duplicate each active ball once (simple approach)
                foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None))
                {
                    GameObject clone = Instantiate(b.gameObject, b.transform.position, Quaternion.identity);
                    // ensure clone doesn't carry old parent or unwanted state
                    clone.transform.SetParent(null);
                    var newBall = clone.GetComponent<Ball>();
                    if (newBall != null)
                    {
                        // give a small random velocity
                        newBall.LaunchFromPowerUp();
                    }
                }
                break;
            case PowerUpType.Bomb:
                // explode nearby bricks around paddle (example radius)
                ExplodeArea( GameManager.Instance.paddle.transform.position, 3f, includeUnbreakable:false );
                break;
            case PowerUpType.BombBall:
                // make every ball an explosive ball (for next N seconds)
                foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None)) b.SetExplosive(5f);
                break;
            case PowerUpType.PenetratingBall:
                foreach (var b in FindObjectsByType<Ball>(FindObjectsSortMode.None)) b.SetPenetrating(10f);
                break;
            case PowerUpType.NextLevel:
                LevelLoader.Instance.LoadNextLevel();
                break;
            case PowerUpType.ExtraLife:
                GameManager.Instance.AddLife(1);
                break;
            case PowerUpType.InstantLoss:
                // subtract a life (safe API in GameManager)
                GameManager.Instance.AddLife(-1);
                break;
            case PowerUpType.NormalizeLevel:
                // NOTE: expensive operation — normalize all bricks to single-hit breakable
                NormalizeLevel();
                break;
            case PowerUpType.Gun:
                GameManager.Instance.paddle.EnableGuns(12f);
                break;
            case PowerUpType.BringDown:
                // export hook for user-specific logic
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
            if (b.isUnbreakable)
            {
                b.ConvertUnbreakableToBrown();
            }
            else
            {
                // make multi-life greys into single-hit black
                if (b.maxHealth > 1 || b.type == BrickType.Gray || b.type == BrickType.DarkGray)
                {
                    b.NormalizeToSingleHit();
                }
            }
        }

        // Recount breakable bricks so GameManager win condition remains correct
        GameManager.Instance.RecountBreakableBricks();
    }

    void BringDownAllBricks(int steps)
    {
        //get bricks in order from bottom to top (so we move the lowest ones first and avoid collisions)
        List<Brick> bricks = FindObjectsByType<Brick>(FindObjectsSortMode.InstanceID).ToList();
        bricks = bricks.OrderBy(b => b.transform.position.y).ToList();
        foreach (var b in bricks)
        {
            // Example: if your grid unit is 0.4f, and you want to move down by 'steps' units:
            //go from down to up and check to not put under the minimum y of the level
            //and check if we don't have a brick already in the way, not optional
            if (Physics2D.OverlapBox(b.transform.position + Vector3.down * steps * 0.4f, new Vector2(0.9f, 0.9f), 0f) == null)
                if (b.transform.position.y - steps * 0.4f > minimumBrickY)
                {

                    b.transform.position += Vector3.down * steps * 0.4f;
                }
        }
        Debug.Log("BringDownAllBricks: implement displacement to match your level grid.");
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
        }
    }
}