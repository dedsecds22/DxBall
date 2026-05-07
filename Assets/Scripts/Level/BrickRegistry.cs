using UnityEngine;
using System.Collections.Generic;

public class BrickRegistry : MonoBehaviour
{
    public static BrickRegistry Instance;

    [System.Serializable]
    public class BrickEntry
    {
        public BrickType type;
        public GameObject prefab;
    }

    public BrickEntry[] entries;

    Dictionary<BrickType, GameObject> lookup;

    void Awake()
    {
        Instance = this;

        lookup = new Dictionary<BrickType, GameObject>();

        foreach (var entry in entries)
        {
            lookup[entry.type] = entry.prefab;
        }
    }

    public GameObject GetPrefab(BrickType type)
    {
        if (lookup.TryGetValue(type, out GameObject prefab))
            return prefab;

        return null;
    }
}
