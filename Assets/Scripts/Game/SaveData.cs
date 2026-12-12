using UnityEngine;

// Збереження між запусками через PlayerPrefs (на WebGL — IndexedDB браузера).
// Мову зберігає сам пакет Localization (PlayerPrefLocaleSelector з ключем LanguageKey)
public static class SaveData
{
    public const string LanguageKey = "language";

    private const string UnlockedLevelKey = "unlockedLevel";
    private const string BestScoreKey = "bestScore";
    private const string VolumeKey = "volume";
    private const string NoAdsKey = "noAds";

    public static int LoadUnlockedLevel()
    {
        return Mathf.Max(1, PlayerPrefs.GetInt(UnlockedLevelKey, 1));
    }

    public static void SaveUnlockedLevel(int level)
    {
        SetInt(UnlockedLevelKey, level);
    }

    public static int LoadVolume(int defaultVolume)
    {
        return PlayerPrefs.GetInt(VolumeKey, defaultVolume);
    }

    public static void SaveVolume(int volume)
    {
        SetInt(VolumeKey, volume);
    }

    // Копія стану покупки «Без реклами»: магазин підтверджує її асинхронно, а реклама потрібна одразу
    public static bool LoadNoAds()
    {
        return PlayerPrefs.GetInt(NoAdsKey, 0) == 1;
    }

    public static void SaveNoAds()
    {
        SetInt(NoAdsKey, 1);
    }

    // Повертає рекорд з урахуванням нового результату
    public static int SaveBestScore(int score)
    {
        int best = Mathf.Max(score, PlayerPrefs.GetInt(BestScoreKey, 0));
        SetInt(BestScoreKey, best);
        return best;
    }

    // Save одразу: на WebGL і мобільних гру можуть закрити без OnApplicationQuit
    private static void SetInt(string key, int value)
    {
        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.Save();
    }
}
