using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Кнопка-«бомба»: лінія перезарядки навколо, затемнення, секунди по центру (renderSkill з прототипу)
public class BombButtonView : MonoBehaviour
{
    // Остання секунда показується з десятими: 0.9, 0.8 ...
    private const float TenthsThreshold = 1f;
    private const int TenthsPerSecond = 10;
    private const int NoTime = -1;

    [SerializeField] private BombSkill _bomb;

    [Tooltip("Усе, що ховається на рівні без бомби")]
    [SerializeField] private GameObject _content;
    [SerializeField] private Button _button;

    [Tooltip("Лінія навколо кнопки: Image Filled, Radial 360")]
    [SerializeField] private Image _ring;

    [Tooltip("Затемнення, що «відкривається» разом з лінією: Image Filled, Radial 360")]
    [SerializeField] private Image _shade;

    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _timeText;

    [Tooltip("Колір іконки, коли одноразова бомба вже спрацювала")]
    [SerializeField] private Color _usedTint = new Color(0.5f, 0.5f, 0.5f, 1f);

    private int _shownTenths = NoTime;

    private void Awake()
    {
        if (_bomb == null) Debug.LogError($"{name}: не задано BombSkill", this);
        if (_content == null || _button == null || _ring == null || _shade == null || _timeText == null)
            Debug.LogError($"{name}: не задано елементи кнопки", this);

        if (_button != null) _button.onClick.AddListener(OnClicked);
    }

    private void OnDestroy()
    {
        if (_button != null) _button.onClick.RemoveListener(OnClicked);
    }

    private void Update()
    {
        if (_bomb == null || _content == null) return;

        bool isAvailable = _bomb.IsAvailable;
        if (_content.activeSelf != isAvailable) _content.SetActive(isAvailable);
        if (!isAvailable) return;

        float progress = _bomb.Cooldown > 0f ? 1f - _bomb.TimeLeft / _bomb.Cooldown : 1f;
        _ring.fillAmount = progress;
        _shade.fillAmount = 1f - progress;
        _button.interactable = _bomb.IsReady;
        if (_icon != null) _icon.color = _bomb.IsUsed ? _usedTint : Color.white;

        RefreshTime(_bomb.TimeLeft);
    }

    private void OnClicked()
    {
        _bomb.Use();
    }

    private void RefreshTime(float timeLeft)
    {
        int tenths = Mathf.CeilToInt(timeLeft * TenthsPerSecond);
        if (tenths == _shownTenths) return;

        _shownTenths = tenths;
        if (timeLeft <= 0f) _timeText.text = string.Empty;
        else if (timeLeft < TenthsThreshold) _timeText.text = (tenths / (float)TenthsPerSecond).ToString("0.0", CultureInfo.InvariantCulture);
        else _timeText.text = Mathf.CeilToInt(timeLeft).ToString();
    }
}
