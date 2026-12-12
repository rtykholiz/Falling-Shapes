using UnityEngine;

// Час гри у вигляді «mm:ss» (formatTime з прототипу)
public static class TimeFormat
{
    private const int SecondsPerMinute = 60;

    public static string ToClock(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return $"{total / SecondsPerMinute:00}:{total % SecondsPerMinute:00}";
    }
}
