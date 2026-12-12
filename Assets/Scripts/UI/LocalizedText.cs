using TMPro;
using UnityEngine;
using UnityEngine.Localization;

// Незмінний текст TMP з таблиці локалізації; оновлюється при зміні мови.
// Події, а не GetLocalizedString: синхронне завантаження не працює на WebGL
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    // Таблиця з текстами інтерфейсу (Assets/Localization/UI.csv)
    public const string Table = "UI";

    [SerializeField] private LocalizedString _text = new LocalizedString();

    private TMP_Text _label;

    private void Awake()
    {
        _label = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        if (_text.IsEmpty)
        {
            Debug.LogError($"{name}: не задано ключ тексту", this);
            return;
        }

        _text.StringChanged += Show;
    }

    private void OnDisable()
    {
        _text.StringChanged -= Show;
    }

    public void SetKey(string key)
    {
        _text.SetReference(Table, key);
    }

    private void Show(string value)
    {
        _label.text = value;
    }
}
