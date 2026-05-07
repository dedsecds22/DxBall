using System;

public static class EventBus
{
    public static event Action OnLevelLoaded;

    public static void LevelLoaded()
    {
        OnLevelLoaded?.Invoke();
    }
}
