using UnityEngine;

public class LevelLoader : MonoBehaviour
{
    public float offsetX = -3.5f;
    public float offsetY = 2.5f;
    public static LevelLoader Instance;
    [Min(0.01f)]
    public float brickScale = 1f;
    public TextAsset[] levels;

    int currentLevel = 0;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (levels != null && levels.Length > 0)
        {
            LoadLevel(levels[currentLevel]);
        }
        else
        {
            Debug.LogWarning("No levels assigned in LevelLoader.levels. Attempting to load 'map' from Resources.");
            LoadLevel("map");
        }
    }

    public void LoadNextLevel()
    {
        currentLevel++;

        if (levels == null || currentLevel >= levels.Length)
        {
            Debug.Log("GAME COMPLETE or no more levels");
            return;
        }

        LoadLevel(levels[currentLevel]);
    }

    // Overload: load by asset (preferred when using the Inspector)
    public void LoadLevel(TextAsset asset)
    {
        if (asset == null)
        {
            Debug.LogError("LoadLevel(TextAsset): asset is null");
            return;
        }

        LevelData level = JsonUtility.FromJson<LevelData>(asset.text);
        if (level == null)
        {
            Debug.LogError($"Failed to parse level JSON: {asset.name}");
            return;
        }

        Generate(level);
    }

    // Existing behavior kept for compatibility (loads from Resources by name)
    public void LoadLevel(string name)
    {
        TextAsset json = Resources.Load<TextAsset>(name);
        if (json == null)
        {
            Debug.LogError($"Level file '{name}' not found in Resources.");
            return;
        }

        LevelData level = JsonUtility.FromJson<LevelData>(json.text);
        if (level == null)
        {
            Debug.LogError($"Failed to parse level JSON: {name}");
            return;
        }

        Generate(level);
    }

    void Generate(LevelData level)
    {
        if (level == null)
        {
            Debug.LogError("Generate: level is null");
            return;
        }

        if (level.grid == null || level.grid.Length != level.width * level.height)
        {
            Debug.LogError("Generate: level.grid is null or has incorrect size");
            return;
        }

        float scale = Mathf.Max(0.01f, brickScale);

        // Clear previously generated bricks
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        for (int i = 0; i < level.grid.Length; i++)
        {
            int id = level.grid[i];

            if (id == 0)
                continue;

            float x = (i % level.width) * 0.89f * scale;
            float y = (i / level.width) * 0.4f * scale;

            Vector2 position =
                new Vector2(x + offsetX, -y + offsetY);

            BrickType type = (BrickType)id;

            GameObject prefab =
                BrickRegistry.Instance.GetPrefab(type);

            if (prefab == null)
            {
                Debug.LogWarning($"No prefab registered for BrickType {type} (id={id})");
                continue;
            }

            GameObject brick =
                Instantiate(prefab, position, Quaternion.identity);

            brick.transform.SetParent(transform);
            brick.transform.localScale = Vector3.Scale(
                brick.transform.localScale,
                new Vector3(scale, scale, 1f));
        }

        Debug.Log("Level generated!");
    }
}
