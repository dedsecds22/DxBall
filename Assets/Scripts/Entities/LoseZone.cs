using UnityEngine;

public class LoseZone : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        // if two or more balls are active, only lose the one that entered the zone and keep the game going
        if (other.GetComponent<Ball>() && FindObjectsByType<Ball>(FindObjectsSortMode.None).Length > 1)
        {
            Destroy(other.gameObject);
            return;
        }

        if (other.GetComponent<Ball>())
        {
            GameManager.Instance.Lose();
        }
    }
}