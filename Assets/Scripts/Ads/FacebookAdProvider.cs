#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using AOT;
using UnityEngine;

// Міжсторінкова реклама Facebook Instant Games (WebAds.jslib). Наступна реклама вантажиться одразу після показу,
// щоб бути готовою до наступного разу
public class FacebookAdProvider : IAdProvider
{
    // JS викликає статичний метод, тож колбек і провайдер зберігаємо статично
    private static FacebookAdProvider _current;
    private static Action _onFinished;

    private readonly string _placementId;
    private bool _isAvailable;

    [DllImport("__Internal")] private static extern int WebAds_IsFacebookAvailable();
    [DllImport("__Internal")] private static extern void WebAds_LoadFacebookAd(string placementId);
    [DllImport("__Internal")] private static extern int WebAds_IsFacebookAdReady();
    [DllImport("__Internal")] private static extern void WebAds_ShowFacebookAd(Action onDone);

    public FacebookAdProvider(string placementId)
    {
        _placementId = placementId;
    }

    public bool IsReady => _isAvailable && WebAds_IsFacebookAdReady() == 1;

    public void Initialize()
    {
        _isAvailable = WebAds_IsFacebookAvailable() == 1 && !string.IsNullOrEmpty(_placementId);
        if (!_isAvailable)
        {
            Debug.LogWarning("Facebook: немає FBInstant (шаблон WebGL не Facebook) або Placement ID — буде власне вікно реклами");
            return;
        }

        _current = this;
        LoadNext();
    }

    public void Show(Action onFinished)
    {
        _onFinished = onFinished;
        WebAds_ShowFacebookAd(OnAdDone);
    }

    private void LoadNext()
    {
        WebAds_LoadFacebookAd(_placementId);
    }

    [MonoPInvokeCallback(typeof(Action))]
    private static void OnAdDone()
    {
        _current?.LoadNext();
        Action onFinished = _onFinished;
        _onFinished = null;
        onFinished?.Invoke();
    }
}
#endif
