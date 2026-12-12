using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Кнопка рівня: пройдений, поточний (відкритий) або закритий (createLevelButton з прототипу)
public class LevelButtonView : MonoBehaviour
{
    private const float LockedAlpha = 0.4f;

    [SerializeField] private Button _button;
    [SerializeField] private Image _background;
    [SerializeField] private Outline _border;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private CanvasGroup _canvasGroup;

    [SerializeField] private Color _fill = new Color(1f, 1f, 1f, 0.04f);
    [SerializeField] private Color _borderColor = new Color(1f, 1f, 1f, 0.15f);
    [SerializeField] private Color _doneColor = new Color32(0x4A, 0xDE, 0x80, 0xFF);
    [SerializeField] private Color _currentFill = new Color32(0x38, 0xBD, 0xF8, 0xFF);
    [SerializeField] private Color _currentText = new Color32(0x0B, 0x11, 0x20, 0xFF);
    [SerializeField] private Color _lockedText = new Color32(0x94, 0xA3, 0xB8, 0xFF);

    private int _number;
    private Action<int> _onChosen;

    private void Awake()
    {
        if (_button == null || _background == null || _label == null || _canvasGroup == null)
            Debug.LogError($"{name}: не задано компоненти кнопки рівня", this);
    }

    private void OnDestroy()
    {
        if (_button != null) _button.onClick.RemoveListener(OnClicked);
    }

    public void Init(int number, int difficulty, Action<int> onChosen)
    {
        _number = number;
        _onChosen = onChosen;
        _label.text = difficulty.ToString();
        _button.onClick.AddListener(OnClicked);
    }

    public void Show(int unlockedLevel)
    {
        if (_number < unlockedLevel) Apply(_fill, _doneColor, _doneColor, true);
        else if (_number == unlockedLevel) Apply(_currentFill, _currentFill, _currentText, true);
        else Apply(_fill, _borderColor, _lockedText, false);
    }

    private void Apply(Color fill, Color border, Color text, bool isOpen)
    {
        _background.color = fill;
        if (_border != null) _border.effectColor = border;
        _label.color = text;
        _button.interactable = isOpen;
        _canvasGroup.alpha = isOpen ? 1f : LockedAlpha;
    }

    private void OnClicked()
    {
        _onChosen?.Invoke(_number);
    }
}
