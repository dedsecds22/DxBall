using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    int breakableBricksRemaining = 0;

    public Ball ball;
    public Paddle paddle;
    public PowerUpManager powerUpManager;

    public int lives = 3;

    float timer = 0f;
    public float interval = 10f; // 10 seconds
    void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        //every 10 seconds, recount breakable bricks to ensure accuracy in case of dynamic level changes
        //using deltaTime
        timer += Time.deltaTime;
        if (timer>=interval)
        {
            timer -= interval;
            RecountBreakableBricks();
        }
    }

    // Count only breakable bricks
    public void RegisterBrick(Brick brick)
    {
        if (!brick.isUnbreakable && !brick.isBeforeUnbreakable)
            breakableBricksRemaining++;
    }

    public void BrickDestroyed(Brick brick)
    {
        if (!brick.isUnbreakable)
        {
            // protect against negative counts
            breakableBricksRemaining = Mathf.Max(0, breakableBricksRemaining - 1);

            if (breakableBricksRemaining == 0) 
            { 
                ball.AttachToPaddle();
                Win();
            }
        }
    }

    public void RecountBreakableBricks()
    {
        breakableBricksRemaining = 0;
        foreach (var b in FindObjectsByType<Brick>(FindObjectsSortMode.None))
        {
            if (!b.isUnbreakable && !b.isBeforeUnbreakable)
                breakableBricksRemaining++;
        }
        Debug.Log("Recounted breakable bricks: " + breakableBricksRemaining);
    }

    void Win()
    {
        Debug.Log("WIN");

        Invoke(nameof(LoadNextLevel), 1.5f);
    }

    public void Lose()
    {
        lives--;
        Debug.Log("Lives: " + lives);
        if (lives <= 0)
        {
            // restart or game over handling
            Debug.Log("GAME OVER");
        }
        // Safe handling if inspector reference is missing
        if (ball != null)
        {
            ball.AttachToPaddle();
            return;
        }

        Ball found = FindObjectsByType<Ball>(FindObjectsSortMode.None)[0];
        if (found != null)
        {
            ball = found;
            ball.AttachToPaddle();
            return;
        }

        Debug.LogError("GameManager.Lose: Ball reference is null and no Ball found in scene. Assign the Ball in the GameManager inspector.");
    }

    public void AddLife(int delta)
    {
        lives += delta;
        Debug.Log("Lives: " + lives);
        if (lives <= 0)
        {
            // restart or game over handling
            Debug.Log("GAME OVER");
            // TODO: implement Reset level or show Game Over screen
        }
    }

    void LoadNextLevel()
    {
        powerUpManager.removeAllpowerupOnStart();
        LevelLoader.Instance.LoadNextLevel();
    }
}