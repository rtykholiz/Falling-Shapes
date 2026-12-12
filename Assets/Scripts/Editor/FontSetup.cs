using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Меню «Falling Shapes → Setup Font»: статичний шрифт TMP з усіма літерами гри (en, de, uk),
// бо динамічна генерація літер на мобільних і WebGL ненадійна. Стає шрифтом за замовчуванням і ставиться на тексти сцени.
// Після змін у UI.csv з новими літерами — запустити ще раз
public static class FontSetup
{
    private const string SourceFontPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
    private const string FallbackFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset";
    private const string CsvPath = "Assets/Localization/UI.csv";
    private const string OutputFolder = "Assets/GameSettings/Fonts";
    private const string OutputPath = OutputFolder + "/Game SDF.asset";

    private const int SamplingPointSize = 48;
    private const int AtlasPadding = 6;
    private const int AtlasSize = 1024;
    private const char FirstAscii = ' ';
    private const char LastAscii = '~';

    // Повний український алфавіт і знаки, яких може не бути в CSV (назви мов, роздільники в коді)
    private const string ExtraCharacters =
        "АБВГҐДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯабвгґдеєжзиіїйклмнопрстуфхцчшщьюя" +
        "ÄÖÜäöüß·–—…«»„“”’";

    [MenuItem("Falling Shapes/Setup Font")]
    private static void Setup()
    {
        var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
        if (sourceFont == null)
        {
            EditorUtility.DisplayDialog("Setup Font", $"Не знайдено шрифт {SourceFontPath}.", "OK");
            return;
        }

        TMP_FontAsset fontAsset = CreateFontAsset(sourceFont);
        if (fontAsset == null) return;

        SetDefaultFont(fontAsset);
        int replaced = ApplyToOpenScene(fontAsset);
        Debug.Log($"Setup Font: {OutputPath} створено, у сцені замінено текстів: {replaced}. Збережіть сцену");
    }

    private static TMP_FontAsset CreateFontAsset(Font sourceFont)
    {
        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont, SamplingPointSize, AtlasPadding,
            GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, true);
        if (fontAsset == null)
        {
            EditorUtility.DisplayDialog("Setup Font", "TMP не зміг створити шрифт.", "OK");
            return null;
        }

        string characters = CollectCharacters();
        if (!fontAsset.TryAddCharacters(characters, out string missing))
            Debug.LogWarning($"Setup Font: у {sourceFont.name} немає літер: {missing}");

        // Запечені літери не генеруються в грі; решта — з динамічного запасного шрифту
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
        var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);
        if (fallback != null) fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };

        SaveFontAsset(fontAsset);
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OutputPath);
    }

    private static string CollectCharacters()
    {
        var set = new HashSet<char>();
        for (char c = FirstAscii; c <= LastAscii; c++) set.Add(c);
        AddWithCase(set, ExtraCharacters);
        if (File.Exists(CsvPath)) AddWithCase(set, File.ReadAllText(CsvPath, Encoding.UTF8));
        else Debug.LogWarning($"Setup Font: не знайдено {CsvPath}, взято лише базові літери");

        return new string(set.Where(c => !char.IsControl(c)).OrderBy(c => c).ToArray());
    }

    // Обидва регістри, бо частина написів показується великими літерами (FontStyles.UpperCase)
    private static void AddWithCase(HashSet<char> set, string text)
    {
        foreach (char c in text)
        {
            set.Add(c);
            set.Add(char.ToUpperInvariant(c));
            set.Add(char.ToLowerInvariant(c));
        }
    }

    // Атлас і матеріал — частини файлу шрифту, інакше вони зникнуть після перезапуску редактора
    private static void SaveFontAsset(TMP_FontAsset fontAsset)
    {
        if (!AssetDatabase.IsValidFolder(OutputFolder))
            AssetDatabase.CreateFolder(Path.GetDirectoryName(OutputFolder), Path.GetFileName(OutputFolder));
        if (AssetDatabase.LoadAssetAtPath<Object>(OutputPath) != null) AssetDatabase.DeleteAsset(OutputPath);

        fontAsset.name = Path.GetFileNameWithoutExtension(OutputPath);
        AssetDatabase.CreateAsset(fontAsset, OutputPath);

        foreach (Texture2D atlas in fontAsset.atlasTextures)
        {
            if (atlas == null) continue;
            atlas.name = fontAsset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(atlas, fontAsset);
        }

        fontAsset.material.name = fontAsset.name + " Material";
        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
    }

    // Нові тексти (і ті, що створюють Build HUD / Build Screens) беруть цей шрифт
    private static void SetDefaultFont(TMP_FontAsset fontAsset)
    {
        TMP_Settings settings = TMP_Settings.instance;
        if (settings == null)
        {
            Debug.LogWarning("Setup Font: немає TMP Settings, шрифт за замовчуванням не змінено");
            return;
        }

        var serialized = new SerializedObject(settings);
        serialized.FindProperty("m_defaultFontAsset").objectReferenceValue = fontAsset;
        serialized.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }

    private static int ApplyToOpenScene(TMP_FontAsset fontAsset)
    {
        TMP_Text[] texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
        foreach (TMP_Text text in texts)
        {
            Undo.RecordObject(text, "Setup Font");
            text.font = fontAsset;
            text.fontSharedMaterial = fontAsset.material;
            EditorUtility.SetDirty(text);
        }

        if (texts.Length > 0) EditorSceneManager.MarkSceneDirty(texts[0].gameObject.scene);
        return texts.Length;
    }
}
