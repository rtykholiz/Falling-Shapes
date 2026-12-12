using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

// Вікно підказок: як збирати групи, числа рівня і якими з них скласти кожну суму рівня
public class HintsView : MonoBehaviour
{
    private const int MaxCombos = 3;
    private const string NumberSeparator = ", ";
    private const string Plus = " + ";

    [SerializeField] private GameSession _session;
    [SerializeField] private TMP_Text _bodyText;

    [SerializeField] private Color _bulletColor = new Color32(0x38, 0xBD, 0xF8, 0xFF);
    [SerializeField] private Color _sumColor = new Color32(0x4A, 0xDE, 0x80, 0xFF);

    [SerializeField] private LocalizedString _collect = new LocalizedString(LocalizedText.Table, "hintCollect");
    // {0} — числа рівня
    [SerializeField] private LocalizedString _numbers = new LocalizedString(LocalizedText.Table, "hintNumbers");
    [SerializeField] private LocalizedString _or = new LocalizedString(LocalizedText.Table, "hintOr");
    [SerializeField] private LocalizedString _fewer = new LocalizedString(LocalizedText.Table, "hintFewer");

    private readonly StringBuilder _builder = new StringBuilder();
    private string _bullet;
    private string _sumColorHex;
    private string _collectText = string.Empty;
    private string _numbersText = string.Empty;
    private string _orText = string.Empty;
    private string _fewerText = string.Empty;

    // Кліки по кнопці підказки — щоб за ними показувати рекламу
    public int ClickCount { get; private set; }
    public event Action<int> Clicked;

    private void Awake()
    {
        if (_session == null || _bodyText == null)
            Debug.LogError($"{name}: не задано GameSession або текст підказок", this);

        _bullet = $"<color=#{ColorUtility.ToHtmlStringRGB(_bulletColor)}>•</color>  ";
        _sumColorHex = ColorUtility.ToHtmlStringRGB(_sumColor);
    }

    // Переклад приходить асинхронно (WebGL) — текст оновлюється з кожним рядком
    private void OnEnable()
    {
        _collect.StringChanged += OnCollectChanged;
        _numbers.StringChanged += OnNumbersChanged;
        _or.StringChanged += OnOrChanged;
        _fewer.StringChanged += OnFewerChanged;
        Refresh();
    }

    private void OnDisable()
    {
        _collect.StringChanged -= OnCollectChanged;
        _numbers.StringChanged -= OnNumbersChanged;
        _or.StringChanged -= OnOrChanged;
        _fewer.StringChanged -= OnFewerChanged;
    }

    public void CountClick()
    {
        ClickCount++;
        Clicked?.Invoke(ClickCount);
    }

    private void OnCollectChanged(string value)
    {
        _collectText = value;
        Refresh();
    }

    private void OnNumbersChanged(string value)
    {
        _numbersText = value;
        Refresh();
    }

    private void OnOrChanged(string value)
    {
        _orText = value;
        Refresh();
    }

    private void OnFewerChanged(string value)
    {
        _fewerText = value;
        Refresh();
    }

    private void Refresh()
    {
        if (_session == null || _bodyText == null) return;

        _builder.Clear();
        AppendLine(_collectText);
        AppendLevelLines(_session.Level);
        AppendLine(_fewerText);
        _bodyText.text = _builder.ToString();
    }

    // До першого рівня Level ще немає — тоді лише загальні підказки
    private void AppendLevelLines(LevelData level)
    {
        if (level == null) return;

        if (_numbersText.Length > 0) AppendLine(string.Format(_numbersText, JoinNumbers(level.Numbers)));
        foreach (int sum in level.AvailableSums)
            AppendLine(FormatSum(sum, level.Numbers));
    }

    private void AppendLine(string text)
    {
        if (string.IsNullOrEmpty(text)) return;

        if (_builder.Length > 0) _builder.Append('\n');
        _builder.Append(_bullet).Append(text);
    }

    // Числа без повторів і за зростанням: «1, 2, 3»
    private static string JoinNumbers(IReadOnlyList<int> numbers)
    {
        var unique = new List<int>();
        foreach (int number in numbers)
        {
            if (!unique.Contains(number)) unique.Add(number);
        }

        unique.Sort();
        return string.Join(NumberSeparator, unique);
    }

    // «4 = 2 + 2 або 3 + 1 або 2 + 1 + 1»
    private string FormatSum(int sum, IReadOnlyList<int> numbers)
    {
        string title = $"<color=#{_sumColorHex}><b>{sum}</b></color>";
        List<int[]> combos = SumCombinations.Find(numbers, sum, MaxCombos);
        if (combos.Count == 0) return title;

        var parts = new string[combos.Count];
        for (int i = 0; i < combos.Count; i++)
            parts[i] = string.Join(Plus, combos[i]);

        return $"{title} = {string.Join($" {_orText} ", parts)}";
    }
}
