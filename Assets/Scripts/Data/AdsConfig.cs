using UnityEngine;

// Реклама й покупка «Без реклами»: частота показу і ключі мереж для кожної платформи
[CreateAssetMenu(fileName = "AdsConfig", menuName = "Falling Shapes/Ads Config")]
public class AdsConfig : ScriptableObject
{
    [Header("Частота (як у прототипі)")]
    [Tooltip("Реклама після кожних стількох програшів")]
    [SerializeField, Min(1)] private int _everyLosses = 7;
    [Tooltip("Реклама після кожних стількох пройдених рівнів")]
    [SerializeField, Min(1)] private int _everyWins = 5;
    [Tooltip("с — коли у власному вікні реклами можна натиснути «Закрити»")]
    [SerializeField, Min(0f)] private float _closeDelay = 5f;

    [Header("LevelPlay (Android / iOS)")]
    [SerializeField] private string _appKeyAndroid = string.Empty;
    [SerializeField] private string _appKeyIos = string.Empty;
    [SerializeField] private string _interstitialIdAndroid = string.Empty;
    [SerializeField] private string _interstitialIdIos = string.Empty;

    [Header("Web (WebGL)")]
    [Tooltip("Майданчик цієї збірки; для Facebook вибрати ще й WebGL-шаблон Facebook у Player Settings")]
    [SerializeField] private WebPlatform _webPlatform = WebPlatform.Itch;
    [Tooltip("с — якщо реклама мережі не почалась за цей час, гра йде далі")]
    [SerializeField, Min(0f)] private float _webAdStartTimeout = 3f;
    [Tooltip("Ідентифікатор видавця AdSense")]
    [SerializeField] private string _adSenseClient = "ca-pub-0000000000000000";
    [Tooltip("Тестова реклама, поки гру не схвалив Google; на релізі вимкнути")]
    [SerializeField] private bool _adSenseTest = true;
    [Tooltip("Не частіше, ніж раз на стільки (підказка для Google)")]
    [SerializeField] private string _adSenseFrequencyHint = "30s";
    [Tooltip("Placement ID міжсторінкової реклами з налаштувань Instant Games")]
    [SerializeField] private string _facebookInterstitialId = string.Empty;

    [Header("Покупка (Google Play / App Store)")]
    [Tooltip("Однаковий ідентифікатор товару в обох магазинах")]
    [SerializeField] private string _noAdsProductId = "remove_ads";

    public int EveryLosses => _everyLosses;
    public int EveryWins => _everyWins;
    public float CloseDelay => _closeDelay;
    public string NoAdsProductId => _noAdsProductId;

    public WebPlatform WebPlatform => _webPlatform;
    public float WebAdStartTimeout => _webAdStartTimeout;
    public string AdSenseClient => _adSenseClient;
    public bool AdSenseTest => _adSenseTest;
    public string AdSenseFrequencyHint => _adSenseFrequencyHint;
    public string FacebookInterstitialId => _facebookInterstitialId;

#if UNITY_IOS
    public string AppKey => _appKeyIos;
    public string InterstitialId => _interstitialIdIos;
#else
    public string AppKey => _appKeyAndroid;
    public string InterstitialId => _interstitialIdAndroid;
#endif
}
