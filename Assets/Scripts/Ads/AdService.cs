using UnityEngine;

// Коли показувати рекламу (після N програшів / N перемог, showResultAd з прототипу) і чим:
// мережею платформи, а якщо її немає чи реклама не завантажилась — власним вікном гри
public class AdService : MonoBehaviour
{
    [SerializeField] private GameSession _session;
    [SerializeField] private AdsConfig _config;
    [SerializeField] private AdWindowView _window;

    private IAdProvider _provider;
    private int _losses;
    private int _wins;
    private bool _isShowing;

    public bool AdsRemoved { get; private set; }

    private void Awake()
    {
        if (_session == null || _config == null || _window == null)
        {
            Debug.LogError($"{name}: не задано GameSession, AdsConfig або AdWindowView", this);
            enabled = false;
            return;
        }

        AdsRemoved = SaveData.LoadNoAds();
        if (AdsRemoved) return;

        _provider = CreateProvider();
        _provider?.Initialize();
    }

    private void OnEnable()
    {
        _session.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        _session.StateChanged -= OnStateChanged;
    }

    // Після покупки «Без реклами» (або її відновлення)
    public void RemoveAds()
    {
        if (AdsRemoved) return;

        AdsRemoved = true;
        SaveData.SaveNoAds();
    }

    // Мережа для платформи; null — лише власне вікно (редактор, ПК, itch.io)
    private IAdProvider CreateProvider()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        switch (_config.WebPlatform)
        {
            case WebPlatform.Facebook: return new FacebookAdProvider(_config.FacebookInterstitialId);
            case WebPlatform.Site: return new AdSenseAdProvider(_config);
        }
#endif
        return null;
    }

    private void OnStateChanged(GameState state)
    {
        if (state == GameState.Lost) _losses++;
        else if (state == GameState.Won) _wins++;
        else return;

        if (AdsRemoved) return;

        if (_losses >= _config.EveryLosses)
        {
            _losses = 0;
            ShowAd();
        }
        else if (_wins >= _config.EveryWins)
        {
            _wins = 0;
            ShowAd();
        }
    }

    // Показ після кінця рівня: гра вже стоїть, тож вимикаємо лише звук
    private void ShowAd()
    {
        if (_isShowing) return;

        _isShowing = true;
        if (_provider != null && _provider.IsReady)
        {
            AudioListener.pause = true;
            _provider.Show(OnAdFinished);
        }
        else
        {
            _window.Show(_config.CloseDelay, OnAdFinished);
        }
    }

    private void OnAdFinished()
    {
        AudioListener.pause = false;
        _isShowing = false;
    }
}
