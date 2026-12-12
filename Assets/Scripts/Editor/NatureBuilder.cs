using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Меню «Falling Shapes → Build Nature»: створює матеріал неба, NatureSettings з фазами доби (небеса AllSkyFree)
// і погодою (частинки Sherbbs), префаб Nature і ставить його в сцену. Наявні файли не перезаписує — їх правлять вручну
public static class NatureBuilder
{
    private const string Title = "Build Nature";
    private const string ShaderName = "Skybox/CubemapBlend";
    private const string MaterialPath = "Assets/GameSettings/Materials/NatureSky.mat";
    private const string SettingsPath = "Assets/Data/NatureSettings.asset";
    private const string PrefabPath = "Assets/GameSettings/Prefabs/Nature.prefab";
    private const string SkyFolder = "Assets/AllSkyFree/";
    private const string ParticlesFolder = "Assets/Sherbbs Particle Collection/Particles/Atmosphere/";
    private const string CubemapProperty = "_Tex";

    private const DayPeriod AnyPeriod = DayPeriod.Day | DayPeriod.Twilight | DayPeriod.Night;

    private struct PhaseSpec
    {
        public string Name;
        public DayPeriod Period;
        public float Duration;
        public string[] Skies;
        public Color CloudTint;
        public Color SunColor;
        public float SunColorWeight;
        public float SunIntensity;
    }

    private struct WeatherSpec
    {
        public string Name;
        public float Weight;
        public float DurationMin;
        public float DurationMax;
        public float CloudDensity;
        public float CloudDarken;
        public string Effect;
        public DayPeriod Periods;
    }

    // Небо — Equirect-матеріали паку: у них одна кубічна текстура замість шести
    private static readonly PhaseSpec[] Phases =
    {
        new PhaseSpec
        {
            Name = "Day", Period = DayPeriod.Day, Duration = 90f,
            Skies = new[] { "Cartoon Base BlueSky/Day_BlueSky_Nothing Equirect.mat" },
            CloudTint = Color.white, SunColor = Color.white, SunColorWeight = 0f, SunIntensity = 1f,
        },
        new PhaseSpec
        {
            Name = "Sunset", Period = DayPeriod.Twilight, Duration = 30f,
            Skies = new[] { "Epic_BlueSunset/Epic_BlueSunset Equirect.mat", "Epic_GloriousPink/Epic_GloriousPink Equirect.mat" },
            CloudTint = new Color(1f, 0.8f, 0.75f), SunColor = new Color(1f, 0.75f, 0.55f), SunColorWeight = 0.15f, SunIntensity = 0.95f,
        },
        new PhaseSpec
        {
            Name = "Dusk", Period = DayPeriod.Twilight, Duration = 20f,
            Skies = new[] { "Deep Dusk/Deep Dusk Equirect.mat" },
            CloudTint = new Color(0.6f, 0.55f, 0.7f), SunColor = new Color(0.7f, 0.7f, 1f), SunColorWeight = 0.1f, SunIntensity = 0.9f,
        },
        new PhaseSpec
        {
            Name = "Night", Period = DayPeriod.Night, Duration = 60f,
            Skies = new[]
            {
                "Cold Night/Cold Night Equirect.mat",
                "Night MoonBurst/AllSky_Night_MoonBurst Equirect.mat",
                "Cartoon Base NightSky/Cartoon Base NightSky Equirect.mat",
            },
            CloudTint = new Color(0.35f, 0.38f, 0.5f), SunColor = new Color(0.6f, 0.7f, 1f), SunColorWeight = 0.15f, SunIntensity = 0.85f,
        },
        new PhaseSpec
        {
            Name = "Dawn", Period = DayPeriod.Twilight, Duration = 30f,
            Skies = new[] { "Cold Sunset/Cold Sunset Equirect.mat" },
            CloudTint = new Color(1f, 0.85f, 0.8f), SunColor = new Color(1f, 0.8f, 0.65f), SunColorWeight = 0.15f, SunIntensity = 0.95f,
        },
    };

    // Rain (Collision) не береться: його краплі зіштовхуються з об'єктами
    private static readonly WeatherSpec[] Weathers =
    {
        new WeatherSpec { Name = "Clear", Weight = 3f, DurationMin = 40f, DurationMax = 90f, CloudDensity = 0.5f, CloudDarken = 0f, Effect = null, Periods = AnyPeriod },
        new WeatherSpec { Name = "Cloudy", Weight = 2f, DurationMin = 30f, DurationMax = 60f, CloudDensity = 1f, CloudDarken = 0.2f, Effect = "Wind.prefab", Periods = AnyPeriod },
        new WeatherSpec { Name = "Rain", Weight = 1f, DurationMin = 20f, DurationMax = 40f, CloudDensity = 1f, CloudDarken = 0.45f, Effect = "Rain (Basic).prefab", Periods = AnyPeriod },
        new WeatherSpec { Name = "Fireflies", Weight = 2f, DurationMin = 30f, DurationMax = 60f, CloudDensity = 0.3f, CloudDarken = 0f, Effect = "FireFlies.prefab", Periods = DayPeriod.Night },
    };

    [MenuItem("Falling Shapes/Build Nature")]
    private static void BuildNature()
    {
        Material material = GetOrCreateMaterial();
        if (material == null) return;

        NatureSettings settings = GetOrCreateSettings(material);
        GameObject prefab = GetOrCreatePrefab(settings);
        PlaceInScene(prefab);
        AssetDatabase.SaveAssets();
    }

    private static Material GetOrCreateMaterial()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (existing != null) return existing;

        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            EditorUtility.DisplayDialog(Title, $"Не знайдено шейдер {ShaderName}.", "OK");
            return null;
        }

        var material = new Material(shader);
        CreateAsset(material, MaterialPath);
        return material;
    }

    private static NatureSettings GetOrCreateSettings(Material material)
    {
        var existing = AssetDatabase.LoadAssetAtPath<NatureSettings>(SettingsPath);
        if (existing != null) return existing;

        var settings = ScriptableObject.CreateInstance<NatureSettings>();
        CreateAsset(settings, SettingsPath);

        var serialized = new SerializedObject(settings);
        serialized.FindProperty("_skyMaterial").objectReferenceValue = material;
        FillPhases(serialized.FindProperty("_phases"));
        FillWeathers(serialized.FindProperty("_weathers"));
        serialized.ApplyModifiedProperties();
        return settings;
    }

    private static void FillPhases(SerializedProperty list)
    {
        list.arraySize = Phases.Length;
        for (int i = 0; i < Phases.Length; i++)
        {
            PhaseSpec spec = Phases[i];
            SerializedProperty phase = list.GetArrayElementAtIndex(i);
            phase.FindPropertyRelative("_name").stringValue = spec.Name;
            phase.FindPropertyRelative("_period").intValue = (int)spec.Period;
            phase.FindPropertyRelative("_duration").floatValue = spec.Duration;
            phase.FindPropertyRelative("_exposure").floatValue = 1f;
            phase.FindPropertyRelative("_cloudTint").colorValue = spec.CloudTint;
            phase.FindPropertyRelative("_sunColor").colorValue = spec.SunColor;
            phase.FindPropertyRelative("_sunColorWeight").floatValue = spec.SunColorWeight;
            phase.FindPropertyRelative("_sunIntensity").floatValue = spec.SunIntensity;
            FillSkies(phase.FindPropertyRelative("_skies"), spec.Skies);
        }
    }

    private static void FillSkies(SerializedProperty array, string[] materialPaths)
    {
        array.arraySize = materialPaths.Length;
        for (int i = 0; i < materialPaths.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = LoadCubemap(SkyFolder + materialPaths[i]);
    }

    private static Cubemap LoadCubemap(string materialPath)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        var cubemap = material != null ? material.GetTexture(CubemapProperty) as Cubemap : null;
        if (cubemap == null) Debug.LogWarning($"{Title}: не знайдено кубічне небо в {materialPath}");
        return cubemap;
    }

    private static void FillWeathers(SerializedProperty list)
    {
        list.arraySize = Weathers.Length;
        for (int i = 0; i < Weathers.Length; i++)
        {
            WeatherSpec spec = Weathers[i];
            SerializedProperty weather = list.GetArrayElementAtIndex(i);
            weather.FindPropertyRelative("_name").stringValue = spec.Name;
            weather.FindPropertyRelative("_weight").floatValue = spec.Weight;
            weather.FindPropertyRelative("_durationMin").floatValue = spec.DurationMin;
            weather.FindPropertyRelative("_durationMax").floatValue = spec.DurationMax;
            weather.FindPropertyRelative("_cloudDensity").floatValue = spec.CloudDensity;
            weather.FindPropertyRelative("_cloudDarken").floatValue = spec.CloudDarken;
            weather.FindPropertyRelative("_allowedPeriods").intValue = (int)spec.Periods;
            weather.FindPropertyRelative("_effect").objectReferenceValue = LoadEffect(spec.Effect);
        }
    }

    private static GameObject LoadEffect(string fileName)
    {
        if (fileName == null) return null;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ParticlesFolder + fileName);
        if (prefab == null) Debug.LogWarning($"{Title}: не знайдено {ParticlesFolder}{fileName}");
        return prefab;
    }

    private static GameObject GetOrCreatePrefab(NatureSettings settings)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null) return existing;

        var nature = new GameObject("Nature");
        UiBuilder.SetReference(nature.AddComponent<NatureEffect>(), "_settings", settings);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(nature, PrefabPath);
        Object.DestroyImmediate(nature);
        Debug.Log($"{Title}: створено {PrefabPath}");
        return prefab;
    }

    private static void PlaceInScene(GameObject prefab)
    {
        if (Object.FindAnyObjectByType<NatureEffect>() != null)
        {
            Debug.Log($"{Title}: Nature уже є в сцені");
            return;
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        Undo.RegisterCreatedObjectUndo(instance, Title);
        EditorSceneManager.MarkSceneDirty(instance.scene);
        Debug.Log($"{Title}: Nature додано в сцену");
    }

    private static void CreateAsset(Object asset, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        AssetDatabase.CreateAsset(asset, path);
        Debug.Log($"{Title}: створено {path}");
    }
}
