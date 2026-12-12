using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.Localization.Plugins.CSV;
using UnityEditor.Localization.Plugins.CSV.Columns;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

// Меню «Falling Shapes → Setup Localization»: створює налаштування, мови й таблицю UI і заповнює її з UI.csv.
// Повторний запуск оновлює тексти з CSV — нову мову додати в Languages і колонку в CSV
public static class LocalizationSetup
{
    private const string Folder = "Assets/Localization";
    private const string SettingsPath = Folder + "/LocalizationSettings.asset";
    private const string LocalesFolder = Folder + "/Locales";
    private const string TablesFolder = Folder + "/Tables";
    private const string CsvPath = Folder + "/UI.csv";
    private const string KeyColumn = "Key";
    private const string DefaultLanguage = "en";

    // Код мови = назва колонки в CSV; назва — як її показати у виборі мови
    private static readonly (string Code, string Name)[] Languages =
    {
        ("en", "English"),
        ("de", "Deutsch"),
        ("uk", "Українська"),
    };

    [MenuItem("Falling Shapes/Setup Localization")]
    private static void Setup()
    {
        if (!File.Exists(CsvPath))
        {
            EditorUtility.DisplayDialog("Setup Localization", $"Не знайдено {CsvPath}.", "OK");
            return;
        }

        LocalizationSettings settings = GetOrCreateSettings();
        List<Locale> locales = GetOrCreateLocales();
        StringTableCollection collection = GetOrCreateCollection(locales);
        ImportCsv(collection);
        PreloadTables(collection);
        SetStartupSelectors(settings);

        AssetDatabase.SaveAssets();
        Debug.Log($"Setup Localization: таблицю {LocalizedText.Table} оновлено з {CsvPath}");
    }

    private static LocalizationSettings GetOrCreateSettings()
    {
        LocalizationSettings settings = LocalizationEditorSettings.ActiveLocalizationSettings;
        if (settings != null) return settings;

        settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<LocalizationSettings>();
            AssetDatabase.CreateAsset(settings, SettingsPath);
        }

        LocalizationEditorSettings.ActiveLocalizationSettings = settings;
        return settings;
    }

    private static List<Locale> GetOrCreateLocales()
    {
        EnsureFolder(LocalesFolder);
        var locales = new List<Locale>();
        foreach ((string code, string displayName) in Languages)
            locales.Add(GetOrCreateLocale(code, displayName));

        return locales;
    }

    private static Locale GetOrCreateLocale(string code, string displayName)
    {
        foreach (Locale existing in LocalizationEditorSettings.GetLocales())
        {
            if (existing.Identifier.Code != code) continue;

            existing.LocaleName = displayName;
            EditorUtility.SetDirty(existing);
            return existing;
        }

        Locale locale = Locale.CreateLocale(code);
        locale.LocaleName = displayName;
        AssetDatabase.CreateAsset(locale, $"{LocalesFolder}/{code}.asset");
        LocalizationEditorSettings.AddLocale(locale);
        return locale;
    }

    private static StringTableCollection GetOrCreateCollection(List<Locale> locales)
    {
        StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(LocalizedText.Table);
        if (collection == null)
        {
            EnsureFolder(TablesFolder);
            return LocalizationEditorSettings.CreateStringTableCollection(LocalizedText.Table, TablesFolder, locales);
        }

        foreach (Locale locale in locales)
        {
            if (!collection.ContainsTable(locale.Identifier)) collection.AddNewTable(locale.Identifier);
        }

        return collection;
    }

    // Колонки CSV: Key і коди мов (en, de, uk)
    private static void ImportCsv(StringTableCollection collection)
    {
        var columns = new List<CsvColumns>
        {
            new KeyIdColumns { KeyFieldName = KeyColumn, IncludeId = false, IncludeSharedComments = false },
        };

        foreach ((string code, _) in Languages)
            columns.Add(new LocaleColumns { LocaleIdentifier = code, FieldName = code, IncludeComments = false });

        using (var reader = new StreamReader(CsvPath))
            Csv.ImportInto(reader, collection, columns);

        EditorUtility.SetDirty(collection);
        EditorUtility.SetDirty(collection.SharedData);
    }

    // Тексти завантажуються разом з пакетом, щоб інтерфейс не з'являвся порожнім
    private static void PreloadTables(StringTableCollection collection)
    {
        foreach (StringTable table in collection.StringTables)
            LocalizationEditorSettings.SetPreloadTableFlag(table, true);
    }

    // Мова при запуску: збережена гравцем → мова системи (браузера) → англійська
    private static void SetStartupSelectors(LocalizationSettings settings)
    {
        List<IStartupLocaleSelector> selectors = settings.GetStartupLocaleSelectors();
        selectors.Clear();
        selectors.Add(new PlayerPrefLocaleSelector { PlayerPreferenceKey = SaveData.LanguageKey });
        selectors.Add(new SystemLocaleSelector());
        selectors.Add(new SpecificLocaleSelector { LocaleId = DefaultLanguage });
        EditorUtility.SetDirty(settings);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
