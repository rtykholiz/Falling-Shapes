using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

// Власне вікно реклами: картинка або текст і кнопка «Закрити», доступна через кілька секунд (showOwnAd з прототипу)
public class AdWindowView : MonoBehaviour
{
    [SerializeField] private Button _closeButton;
    [SerializeField] private TMP_Text _closeText;
    [SerializeField] private Image _image;
    [SerializeField] private GameObject _textBlock;
    [Tooltip("Зображення реклами; порожньо — показується текст")]
    [SerializeField] private Sprite _adSprite;

    // {0} — секунди до закриття
    [SerializeField] private LocalizedString _closeIn = new LocalizedString(LocalizedText.Table, "adCloseIn");
    [SerializeField] private LocalizedString _close = new LocalizedString(LocalizedText.Table, "adClose");

    private Action _onClosed;
    private float _timeLeft;
    private int _shownSeconds = -1;
    private string _closeInText = string.Empty;
    private string _closeTextValue = string.Empty;

    private void Awake()
    {
        if (_closeButton == null || _closeText == null || _image == null || _textBlock == null)
        {
            Debug.LogError($"{name}: не задано посилання вікна реклами", this);
            return;
        }

        _closeButton.onClick.AddListener(Close);
    }

    private void OnDestroy()
    {
        if (_closeButton != null) _closeButton.onClick.RemoveListener(Close);
    }

    private void OnEnable()
    {
        _closeIn.StringChanged += OnCloseInChanged;
        _close.StringChanged += OnCloseChanged;
    }

    private void OnDisable()
    {
        _closeIn.StringChanged -= OnCloseInChanged;
        _close.StringChanged -= OnCloseChanged;
    }

    // Реальний час: після кінця рівня timeScale = 0
    private void Update()
    {
        if (_timeLeft <= 0f) return;

        _timeLeft -= Time.unscaledDeltaTime;
        RefreshButton();
    }

    // onClosed викликається, коли гравець закрив вікно
    public void Show(float closeDelay, Action onClosed)
    {
        _onClosed = onClosed;
        _timeLeft = closeDelay;
        _shownSeconds = -1;

        bool hasImage = _adSprite != null;
        _image.sprite = _adSprite;
        _image.gameObject.SetActive(hasImage);
        _textBlock.SetActive(!hasImage);

        gameObject.SetActive(true);
        RefreshButton();
    }

    private void OnCloseInChanged(string value)
    {
        _closeInText = value;
        _shownSeconds = -1;
        RefreshButton();
    }

    private void OnCloseChanged(string value)
    {
        _closeTextValue = value;
        _shownSeconds = -1;
        RefreshButton();
    }

    // Текст змінюється раз на секунду, а не щокадру
    private void RefreshButton()
    {
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, _timeLeft));
        if (seconds == _shownSeconds) return;

        _shownSeconds = seconds;
        _closeButton.interactable = seconds == 0;
        _closeText.text = seconds > 0 ? string.Format(_closeInText, seconds) : _closeTextValue;
    }

    private void Close()
    {
        if (_timeLeft > 0f) return;

        gameObject.SetActive(false);
        Action onClosed = _onClosed;
        _onClosed = null;
        onClosed?.Invoke();
    }
}
