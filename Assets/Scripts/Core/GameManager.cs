using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    // bricks that must be destroyed to finish the level
    readonly HashSet<Brick> countedBricks = new HashSet<Brick>();
    bool levelCompleting = false;

    public Ball ball;
    public Paddle paddle;
    public PowerUpManager powerUpManager;

    public int lives = 3;
    public ScreenFader fader;
    public float fadeDuration = 1f; // fade-in + fade-out = 2 seconds in total

    bool isLosing = false;
    public int RemainingBreakable => countedBricks.Count;
    public int maxLives = 5;
    public HealthDisplay healthDisplay;

    [SerializeField] private TextMeshProUGUI scoreText; // Reference to the TextMeshProUGUI component for displaying the score

    public int score = 0;
    readonly int[] extraLifeScores = { 10000, 25000 };
    int nextExtraLifeScore;

    void Awake()
    {
        Instance = this;
        healthDisplay.UpdateHearts(lives);
        scoreText.text = ToDxText("Score " + score); // Initialize the score display
    }

    // --- brick bookkeeping ---

    // called by Brick.Start
    public void RegisterBrick(Brick brick)
    {
        RefreshBrick(brick);
    }

    // call whenever a brick's breakable state changes
    public void RefreshBrick(Brick brick)
    {
        if (brick == null) return;

        if (brick.CountsForWin)
            countedBricks.Add(brick);
        else
            countedBricks.Remove(brick);
    }

    // brick was removed by gameplay (hit, explosion, penetration)
    public void BrickRemoved(Brick brick, int points)
    {
        countedBricks.Remove(brick);
        AddScore(points);
        CheckWin();
    }

    // brick GameObject destroyed (level change, etc.) - no win check
    public void BrickDisposed(Brick brick)
    {
        countedBricks.Remove(brick);
    }

    // rebuilds the set from the scene (kept for existing callers, never triggers Win)
    public void RecountBreakableBricks()
    {
        countedBricks.Clear();
        foreach (var b in FindObjectsByType<Brick>(FindObjectsSortMode.None))
        {
            if (b.CountsForWin)
                countedBricks.Add(b);
        }
        Debug.Log("Recounted breakable bricks: " + countedBricks.Count);
    }

    void CheckWin()
    {
        if (levelCompleting) return;

        if (countedBricks.Count == 0)
        {
            AddScore(500);
            Win();
        }
    }

    // --- level flow ---

    public void Win()
    {
        if (levelCompleting) return; // prevents double level skip
        levelCompleting = true;

        Debug.Log("WIN");

        // keep exactly one ball and attach it to the paddle
        var balls = FindObjectsByType<Ball>(FindObjectsSortMode.None);
        if (balls.Length > 0)
        {
            Ball keep = balls[balls.Length - 1];
            for (int i = 0; i < balls.Length; i++)
            {
                if (balls[i] != keep)
                    Destroy(balls[i].gameObject);
            }

            ball = keep;
            ball.AttachToPaddle();
        }

        Invoke(nameof(LoadNextLevel), 1.5f);
    }

    void LoadNextLevel()
    {
        powerUpManager.removeAllpowerupOnStart();
        countedBricks.Clear();
        LevelLoader.Instance.LoadNextLevel();
        levelCompleting = false;
    }
    public void Lose()
    {
        // several balls can fall during the fade, only the first one counts
        if (isLosing) return;

        StartCoroutine(LoseRoutine());
    }

    IEnumerator LoseRoutine()
    {
        isLosing = true;

        lives--;
        healthDisplay.UpdateHearts(lives);
        Debug.Log("Lives: " + lives);
        if (lives <= 0)
        {
            Debug.Log("GAME OVER");
        }

        // screen goes black
        if (fader != null)
            yield return fader.Fade(1f, fadeDuration);

        // reset the ball while nothing is visible
        AttachBallToPaddle();
        ball.resetSpeed();

        // screen comes back
        if (fader != null)
            yield return fader.Fade(0f, fadeDuration);

        isLosing = false;
    }

    void AttachBallToPaddle()
    {
        if (ball != null)
        {
            ball.AttachToPaddle();
            return;
        }

        var foundBalls = FindObjectsByType<Ball>(FindObjectsSortMode.None);
        if (foundBalls != null && foundBalls.Length > 0)
        {
            ball = foundBalls[0];
            ball.AttachToPaddle();
            return;
        }

        Debug.LogError("GameManager.Lose: Ball reference is null and no Ball found in scene. Assign the Ball in the GameManager inspector.");
    }

    public void AddLife(int delta)
    {
        if(lives >= maxLives && delta > 0)
        {
            Debug.Log("Lives are already at maximum.");
            return;
        }
        lives += delta;
        healthDisplay.UpdateHearts(lives);
        Debug.Log("Lives: " + lives);
        if (lives <= 0)
        {
            Debug.Log("GAME OVER");
        }
    }
    public void AddScore(int amount)
    {
        score += amount;

        if (scoreText != null)
            scoreText.text = ToDxText("Score " + score);

        while (nextExtraLifeScore < extraLifeScores.Length &&
               score >= extraLifeScores[nextExtraLifeScore])
        {
            nextExtraLifeScore++;
            AddLife(1);
        }
    }

    public static string ToDxText(string input)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char c in input.ToUpper())
        {
            if (c == ' ') sb.Append("  ");
            else sb.Append($"<sprite name=\"{c}\">");
        }
        return sb.ToString();
    }

}
