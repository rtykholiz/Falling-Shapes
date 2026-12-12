using TMPro;
using UnityEngine;
using UnityEngine.Localization;

// Вікно результату рівня: заголовок, статистика, кнопки «Далі»/«Ще раз» і поява (showResults з прототипу)
public class ResultView : MonoBehaviour
{
    private const float AppearDuration = 1.5f;
    private const float AppearScale = 0.9f;
    private const float AppearOffset = 16f;

    [SerializeField] private GameSession _session;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private RectTransform _modal;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _levelLabel;
    [SerializeField] private TMP_Text _levelText;
    [SerializeField] private TMP_Text _earnedText;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TMP_Text _mergesText;
    [SerializeField] private TMP_Text _collisionsText;
    [SerializeField] private TMP_Text _biggestText;
    [SerializeField] private TMP_Text _collectedText;
    [SerializeField] private GameObject _nextButton;
    [SerializeField] private GameObject _retryButton;

    [SerializeField] private Color _wonTint = new Color32(0x75, 0xFC, 0xA4, 0xFF);
    [SerializeField] private Color _lostTint = new Color32(0xFD, 0x78, 0x78, 0xFF);

    // {0} — номер рівня
    [SerializeField] private LocalizedString _levelPassed = new LocalizedString(LocalizedText.Table, "levelPassed");
    [SerializeField] private LocalizedString _gameWon = new LocalizedString(LocalizedText.Table, "gameWon");
    [SerializeField] private LocalizedString _gameLost = new LocalizedString(LocalizedText.Table, "gameLose");

    private Vector2 _modalPosition;
    private float _appearTime = AppearDuration;
    private bool _isWon;
    private string _levelPassedText = string.Empty;
    private string _gameWonText = string.Empty;
    private string _gameLostText = string.Empty;

    private void Awake()
    {
        if (_session == null || _canvasGroup == null || _modal == null || _titleText == null)
            Debug.LogError($"{name}: не задано посилання вікна результату", this);

        if (_modal != null) _modalPosition = _modal.anchoredPosition;
    }

    private void OnEnable()
    {
        _levelPassed.StringChanged += OnLevelPassedChanged;
        _gameWon.StringChanged += OnGameWonChanged;
        _gameLost.StringChanged += OnGameLostChanged;
    }

    private void OnDisable()
    {
        _levelPassed.StringChanged -= OnLevelPassedChanged;
        _gameWon.StringChanged -= OnGameWonChanged;
        _gameLost.StringChanged -= OnGameLostChanged;
    }

    // Переклад може прийти пізніше за Show (асинхронне завантаження) — тоді заголовок оновиться тут
    private void OnLevelPassedChanged(string value)
    {
        _levelPassedText = value;
        ShowTitleText();
    }

    private void OnGameWonChanged(string value)
    {
        _gameWonText = value;
        ShowTitleText();
    }

    private void OnGameLostChanged(string value)
    {
        _gameLostText = value;
        ShowTitleText();
    }

    // Реальний час: під час показу гра стоїть (timeScale = 0)
    private void Update()
    {
        if (_appearTime >= AppearDuration) return;

        _appearTime = Mathf.Min(AppearDuration, _appearTime + Time.unscaledDeltaTime);
        ApplyAppear(_appearTime / AppearDuration);
    }

    public void Show()
    {
        _isWon = _session.State == GameState.Won;
        ShowTitleText();
        ShowTint();
        ShowStats();
        _nextButton.SetActive(_isWon && !_session.IsLastLevel);
        _retryButton.SetActive(!_isWon);

        _appearTime = 0f;
        ApplyAppear(0f);
    }

    private void ShowTitleText()
    {
        if (_session == null || _session.Level == null) return;

        if (!_isWon) _titleText.text = _gameLostText;
        else if (_session.IsLastLevel) _titleText.text = _gameWonText;
        else _titleText.text = string.Format(_levelPassedText, _session.Level.Difficulty);
    }

    private void ShowTint()
    {
        Color tint = _isWon ? _wonTint : _lostTint;
        _titleText.color = tint;
        _levelLabel.color = tint;
        _levelText.color = tint;
    }

    private void ShowStats()
    {
        SessionStats stats = _session.Stats;
        _levelText.text = _session.Level.Difficulty.ToString();
        _earnedText.text = stats.Earned.ToString();
        _timeText.text = TimeFormat.ToClock(_session.Elapsed);
        _mergesText.text = stats.Merges.ToString();
        _collisionsText.text = stats.Collisions.ToString();
        _biggestText.text = stats.Biggest.ToString();
        _collectedText.text = stats.Collected.ToString();
    }

    // Як result-appear у CSS: з прозорості, трохи збільшуючись і піднімаючись
    private void ApplyAppear(float progress)
    {
        float eased = 1f - (1f - progress) * (1f - progress);
        _canvasGroup.alpha = eased;
        _modal.localScale = Vector3.one * Mathf.Lerp(AppearScale, 1f, eased);
        _modal.anchoredPosition = _modalPosition + Vector2.down * Mathf.Lerp(AppearOffset, 0f, eased);
    }
}
