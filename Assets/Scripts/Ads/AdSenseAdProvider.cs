#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using AOT;

// Google AdSense for Games на своєму сайті (WebAds.jslib). Лише у WebGL-збірці: у редакторі JS немає
public class AdSenseAdProvider : IAdProvider
{
    // Тип реклами Google між рівнями
    private const string LevelAdType = "next";
    private const string LevelAdName = "level";
    private const int MillisecondsPerSecond = 1000;

    // JS викликає статичний метод, тож колбек зберігаємо статично
    private static Action _onFinished;

    private readonly AdsConfig _config;

    [DllImport("__Internal")] private static extern void WebAds_InitAdSense(string client, bool isTest, string frequencyHint);
    [DllImport("__Internal")] private static extern int WebAds_IsAdSenseReady();
    [DllImport("__Internal")] private static extern void WebAds_ShowAdSense(string type, string name, int timeoutMs, Action onDone);

    public AdSenseAdProvider(AdsConfig config)
    {
        _config = config;
    }

    public bool IsReady => WebAds_IsAdSenseReady() == 1;

    public void Initialize()
    {
        WebAds_InitAdSense(_config.AdSenseClient, _config.AdSenseTest, _config.AdSenseFrequencyHint);
    }

    public void Show(Action onFinished)
    {
        _onFinished = onFinished;
        int timeoutMs = (int)(_config.WebAdStartTimeout * MillisecondsPerSecond);
        WebAds_ShowAdSense(LevelAdType, LevelAdName, timeoutMs, OnAdDone);
    }

    [MonoPInvokeCallback(typeof(Action))]
    private static void OnAdDone()
    {
        Action onFinished = _onFinished;
        _onFinished = null;
        onFinished?.Invoke();
    }
}
#endif
