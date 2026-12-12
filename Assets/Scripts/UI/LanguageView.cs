using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.ResourceManagement.AsyncOperations;

// Вибір мови в налаштуваннях. Вибрану мову між запусками зберігає PlayerPrefLocaleSelector
public class LanguageView : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown _dropdown;

    private readonly List<Locale> _locales = new List<Locale>();
    private readonly List<string> _names = new List<string>();

    private void Awake()
    {
        if (_dropdown == null)
        {
            Debug.LogError($"{name}: не задано TMP_Dropdown", this);
            enabled = false;
            return;
        }

        _dropdown.onValueChanged.AddListener(OnLanguageChosen);
    }

    private void OnDestroy()
    {
        if (_dropdown != null) _dropdown.onValueChanged.RemoveListener(OnLanguageChosen);
    }

    // Список мов доступний лише після ініціалізації пакета
    private void OnEnable()
    {
        LocalizationSettings.SelectedLocaleChanged += ShowSelected;
        AsyncOperationHandle<LocalizationSettings> init = LocalizationSettings.InitializationOperation;
        if (init.IsDone) FillOptions();
        else init.Completed += OnInitialized;
    }

    private void OnDisable()
    {
        LocalizationSettings.SelectedLocaleChanged -= ShowSelected;
        LocalizationSettings.InitializationOperation.Completed -= OnInitialized;
    }

    private void OnInitialized(AsyncOperationHandle<LocalizationSettings> handle)
    {
        FillOptions();
    }

    private void FillOptions()
    {
        _locales.Clear();
        _names.Clear();
        foreach (Locale locale in LocalizationSettings.AvailableLocales.Locales)
        {
            _locales.Add(locale);
            _names.Add(locale.LocaleName);
        }

        _dropdown.ClearOptions();
        _dropdown.AddOptions(_names);
        ShowSelected(LocalizationSettings.SelectedLocale);
    }

    private void ShowSelected(Locale locale)
    {
        int index = _locales.IndexOf(locale);
        if (index >= 0) _dropdown.SetValueWithoutNotify(index);
    }

    private void OnLanguageChosen(int index)
    {
        if (index < 0 || index >= _locales.Count) return;
        LocalizationSettings.SelectedLocale = _locales[index];
    }
}
