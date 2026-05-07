[System.Serializable]
public class LevelData
{
    public int width;
    public int height;
    // Flat (one-dimensional) grid: row-major order, length must be width * height
    public int[] grid;
}
