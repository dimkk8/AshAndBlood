using UnityEngine;

// Общий прогресс обоих игроков. Пока хранится в памяти между сценами;
// сохранение на диск добавим вместе с главным меню.
public static class GameProgress
{
    public static bool DashUnlocked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        DashUnlocked = false;
    }
}
