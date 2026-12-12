using TMPro;
using UnityEngine;
using UnityEngine.Localization;

// Хедер: очки й ціль, рівень і дозволені суми, таймер (updateHeader з прототипу).
// Тексти оновлюються лише коли значення змінилось, щоб не створювати рядки щокадру
public class HudView : MonoBehaviour
{
    private const float BumpDuration = 0.35f;
    private const float BumpScale = 1.25f;
    // Пік «підстрибування» на 40% анімації, як у CSS прототипу
    private const float BumpPeak = 0.4f;
    private const int NoScore = int.MinValue;

    [SerializeField] private GameSession _session;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _targetText;
    [SerializeField] private TMP_Text _levelText;
    [SerializeField] private TMP_Text _timerText;

    [SerializeField] private Color _gainColor = new Color32(0x4A, 0xDE, 0x80, 0xFF);
    [SerializeField] private Color _lossColor = new Color32(0xF8, 0x71, 0x71, 0xFF);

    [SerializeField] private LocalizedString _levelLabel = new LocalizedString(LocalizedText.Table, "level");
    [SerializeField] private LocalizedString _sumsLabel = new LocalizedString(LocalizedText.Table, "sums");

    private int _shownScore = NoScore;
    private int _shownSeconds = -1;
    private LevelData _shownLevel;
    private Color _scoreColor;
    private Color _bumpColor;
    private float _bumpTimeLeft;
    private string _levelWord = string.Empty;
    private string _sumsWord = string.Empty;

    private void Awake()
    {
        if (_session == null) Debug.LogError($"{name}: не задано GameSession", this);
        if (_scoreText == null || _targetText == null || _levelText == null || _timerText == null)
            Debug.LogError($"{name}: не задано тексти хедера", this);

        if (_scoreText != null) _scoreColor = _scoreText.color;
    }

    private void OnEnable()
    {
        _levelLabel.StringChanged += OnLevelLabelChanged;
        _sumsLabel.StringChanged += OnSumsLabelChanged;
    }

    private void OnDisable()
    {
        _levelLabel.StringChanged -= OnLevelLabelChanged;
        _sumsLabel.StringChanged -= OnSumsLabelChanged;
    }

    // Скидання показаного рівня змушує перебудувати рядок новою мовою
    private void OnLevelLabelChanged(string value)
    {
        _levelWord = value;
        _shownLevel = null;
    }

    private void OnSumsLabelChanged(string value)
    {
        _sumsWord = value;
        _shownLevel = null;
    }

    private void Update()
    {
        if (_session == null || _scoreText == null) return;

        RefreshScore();
        RefreshLevel();
        RefreshTimer();
        // Реальний час: після перемоги гра стоїть, а анімація має догратися
        AnimateBump(Time.unscaledDeltaTime);
    }

    private void RefreshScore()
    {
        int score = _session.Score;
        if (score == _shownScore) return;

        if (_shownScore != NoScore) StartBump(score > _shownScore);
        _shownScore = score;
        // Мінусове число гравцю не показуємо
        _scoreText.text = Mathf.Max(0, score).ToString();
    }

    private void RefreshLevel()
    {
        LevelData level = _session.Level;
        if (level == _shownLevel) return;

        _shownLevel = level;
        if (level == null) return;

        _targetText.text = $"/ {level.Target}";
        _levelText.text = $"{_levelWord} {level.Difficulty} · {_sumsWord}: {string.Join(", ", level.AvailableSums)}";
    }

    private void RefreshTimer()
    {
        int seconds = Mathf.FloorToInt(_session.Elapsed);
        if (seconds == _shownSeconds) return;

        _shownSeconds = seconds;
        _timerText.text = TimeFormat.ToClock(seconds);
    }

    private void StartBump(bool isGain)
    {
        _bumpColor = isGain ? _gainColor : _lossColor;
        _bumpTimeLeft = BumpDuration;
    }

    private void AnimateBump(float dt)
    {
        if (_bumpTimeLeft <= 0f) return;

        _bumpTimeLeft = Mathf.Max(0f, _bumpTimeLeft - dt);
        float progress = 1f - _bumpTimeLeft / BumpDuration;
        float strength = progress < BumpPeak ? progress / BumpPeak : (1f - progress) / (1f - BumpPeak);

        _scoreText.transform.localScale = Vector3.one * Mathf.Lerp(1f, BumpScale, strength);
        _scoreText.color = Color.Lerp(_scoreColor, _bumpColor, strength);
    }
}
