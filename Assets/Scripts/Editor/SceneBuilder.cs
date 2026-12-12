using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Меню «Falling Shapes → Build Scene»: створює ігрові об'єкти сцени (поле, спавнер, системи гри, вибух)
// і проставляє посилання між ними. Префаби фігур — усі префаби проєкту з ShapeBody; звуки — з папки за назвами файлів
public static class SceneBuilder
{
    private const string Title = "Build Scene";
    private const string SoundsFolder = "Assets/Audio/Effects";
    private const string PopupPrefabPath = "Assets/GameSettings/Prefabs/ScorePopup.prefab";
    private const string ParticleMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";
    private const float PopupFontSize = 3f;
    private static readonly Vector2 PopupSize = new Vector2(4f, 1f);

    // Префікс назви файлу звуку → SoundId (positive_1.wav, positive_long_2.wav...)
    private static readonly (SoundId Id, string Prefix)[] SoundFiles =
    {
        (SoundId.Positive, "positive"),
        (SoundId.PositiveLong, "positive_long"),
        (SoundId.LevelComplete, "positive_level_complete"),
        (SoundId.Negative, "negative"),
        (SoundId.GameOver, "negative_game_overt"),
        (SoundId.Explosion, "explosion"),
    };

    [MenuItem("Falling Shapes/Build Scene")]
    private static void BuildScene()
    {
        var config = FindAsset<GameConfig>();
        var levels = FindAsset<LevelDatabase>();
        if (config == null || levels == null)
        {
            EditorUtility.DisplayDialog(Title, "У проєкті мають бути GameConfig і LevelDatabase.", "OK");
            return;
        }

        if (!RemoveOldObjects()) return;

        EnsureCamera();
        EnsureLight();

        var playArea = CreateObject<PlayArea>("PlayArea");
        UiBuilder.SetReference(playArea, "_config", config);

        GameObject game = CreateGameObject("Game");
        var registry = game.AddComponent<ShapeRegistry>();
        var rules = game.AddComponent<ShapeCollisionRules>();
        var drag = game.AddComponent<DragController>();
        var session = game.AddComponent<GameSession>();
        var bomb = game.AddComponent<BombSkill>();
        var sounds = game.AddComponent<GameSounds>();
        var popups = game.AddComponent<ScorePopups>();
        var effects = game.AddComponent<ParticleEffects>();

        var spawner = CreateObject<ShapeSpawner>("Spawner");

        LinkRules(rules, config, playArea);
        LinkDrag(drag, config, playArea, registry);
        LinkSession(session, config, levels, spawner, rules, registry, drag);
        LinkBomb(bomb, config, session, registry, rules, drag);
        LinkSounds(sounds, config, session, bomb);
        LinkPopups(popups, config, session, playArea);
        LinkEffects(effects, session, bomb, playArea);
        LinkSpawner(spawner, config, playArea, rules, registry);
        CreateExplosion(config, playArea, bomb);

        EditorSceneManager.MarkSceneDirty(game.scene);
        Debug.Log("Build Scene: об'єкти створено. Далі — Build HUD і Build Screens");
    }

    // Повторна збірка замінює старі об'єкти (з Undo); UI після цього треба зібрати заново
    private static bool RemoveOldObjects()
    {
        var old = new List<GameObject>();
        AddOwner<GameSession>(old);
        AddOwner<PlayArea>(old);
        AddOwner<ShapeSpawner>(old);
        AddOwner<ExplosionEffect>(old);
        if (old.Count == 0) return true;

        if (!EditorUtility.DisplayDialog(Title, "Ігрові об'єкти вже є в сцені. Замінити? Після цього заново запусти Build HUD і Build Screens.", "Замінити", "Скасувати"))
            return false;

        foreach (GameObject gameObject in old) Undo.DestroyObjectImmediate(gameObject);
        return true;
    }

    private static void AddOwner<T>(List<GameObject> owners) where T : Component
    {
        var component = Object.FindAnyObjectByType<T>();
        if (component != null && !owners.Contains(component.gameObject)) owners.Add(component.gameObject);
    }

    // Поле — площина Z = 0, тож камера перспективна й дивиться вздовж +Z
    private static void EnsureCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = CreateGameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        }

        Undo.RecordObject(camera, Title);
        camera.orthographic = false;
    }

    private static void EnsureLight()
    {
        if (Object.FindAnyObjectByType<Light>() != null) return;

        GameObject lightObject = CreateGameObject("Directional Light");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static void LinkRules(ShapeCollisionRules rules, GameConfig config, PlayArea playArea)
    {
        UiBuilder.SetReference(rules, "_config", config);
        UiBuilder.SetReference(rules, "_playArea", playArea);
    }

    private static void LinkDrag(DragController drag, GameConfig config, PlayArea playArea, ShapeRegistry registry)
    {
        UiBuilder.SetReference(drag, "_config", config);
        UiBuilder.SetReference(drag, "_playArea", playArea);
        UiBuilder.SetReference(drag, "_registry", registry);
    }

    private static void LinkSession(GameSession session, GameConfig config, LevelDatabase levels, ShapeSpawner spawner,
        ShapeCollisionRules rules, ShapeRegistry registry, DragController drag)
    {
        UiBuilder.SetReference(session, "_config", config);
        UiBuilder.SetReference(session, "_levels", levels);
        UiBuilder.SetReference(session, "_spawner", spawner);
        UiBuilder.SetReference(session, "_collisionRules", rules);
        UiBuilder.SetReference(session, "_registry", registry);
        UiBuilder.SetReference(session, "_drag", drag);
    }

    private static void LinkBomb(BombSkill bomb, GameConfig config, GameSession session, ShapeRegistry registry,
        ShapeCollisionRules rules, DragController drag)
    {
        UiBuilder.SetReference(bomb, "_config", config);
        UiBuilder.SetReference(bomb, "_session", session);
        UiBuilder.SetReference(bomb, "_registry", registry);
        UiBuilder.SetReference(bomb, "_collisionRules", rules);
        UiBuilder.SetReference(bomb, "_drag", drag);
    }

    // Масиви префабів заповнюються вручну в інспекторі
    private static void LinkEffects(ParticleEffects effects, GameSession session, BombSkill bomb, PlayArea playArea)
    {
        UiBuilder.SetReference(effects, "_session", session);
        UiBuilder.SetReference(effects, "_bomb", bomb);
        UiBuilder.SetReference(effects, "_playArea", playArea);
    }

    private static void LinkSounds(GameSounds sounds, GameConfig config, GameSession session, BombSkill bomb)
    {
        UiBuilder.SetReference(sounds, "_config", config);
        UiBuilder.SetReference(sounds, "_session", session);
        UiBuilder.SetReference(sounds, "_bomb", bomb);
        FillSounds(sounds);
    }

    private static void FillSounds(GameSounds sounds)
    {
        var serialized = new SerializedObject(sounds);
        SerializedProperty list = serialized.FindProperty("_sounds");
        list.arraySize = SoundFiles.Length;
        for (int i = 0; i < SoundFiles.Length; i++)
        {
            SerializedProperty entry = list.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("_id").enumValueIndex = (int)SoundFiles[i].Id;
            SetObjectArray(entry.FindPropertyRelative("_clips"), LoadClips(SoundFiles[i].Prefix));
        }

        serialized.ApplyModifiedProperties();
    }

    // Точний збіг «префікс_число», щоб positive не забрав positive_long_1
    private static List<AudioClip> LoadClips(string prefix)
    {
        var clips = new List<AudioClip>();
        var pattern = new Regex($"^{Regex.Escape(prefix)}_\\d+$");
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SoundsFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (pattern.IsMatch(Path.GetFileNameWithoutExtension(path)))
                clips.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
        }

        if (clips.Count == 0) Debug.LogWarning($"Build Scene: немає звуків {prefix}_N у {SoundsFolder}");
        return clips;
    }

    private static void LinkPopups(ScorePopups popups, GameConfig config, GameSession session, PlayArea playArea)
    {
        UiBuilder.SetReference(popups, "_config", config);
        UiBuilder.SetReference(popups, "_session", session);
        UiBuilder.SetReference(popups, "_playArea", playArea);
        UiBuilder.SetReference(popups, "_popupPrefab", GetOrCreatePopupPrefab());
    }

    // Спливаючий +N/−N: окремий префаб, щоб шрифт і розмір правити в редакторі
    private static TextMeshPro GetOrCreatePopupPrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<TextMeshPro>(PopupPrefabPath);
        if (existing != null) return existing;

        var popupObject = new GameObject("ScorePopup");
        var text = popupObject.AddComponent<TextMeshPro>();
        text.fontSize = PopupFontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta = PopupSize;

        Directory.CreateDirectory(Path.GetDirectoryName(PopupPrefabPath));
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(popupObject, PopupPrefabPath);
        Object.DestroyImmediate(popupObject);
        Debug.Log($"Build Scene: створено {PopupPrefabPath}");
        return prefab.GetComponent<TextMeshPro>();
    }

    private static void LinkSpawner(ShapeSpawner spawner, GameConfig config, PlayArea playArea,
        ShapeCollisionRules rules, ShapeRegistry registry)
    {
        UiBuilder.SetReference(spawner, "_config", config);
        UiBuilder.SetReference(spawner, "_playArea", playArea);
        UiBuilder.SetReference(spawner, "_collisionRules", rules);
        UiBuilder.SetReference(spawner, "_registry", registry);

        List<ShapeBody> prefabs = FindShapePrefabs();
        var serialized = new SerializedObject(spawner);
        SetObjectArray(serialized.FindProperty("_prefabs"), prefabs);
        serialized.ApplyModifiedProperties();

        if (prefabs.Count == 0)
            Debug.LogWarning("Build Scene: не знайдено префабів з ShapeBody — додай його на корінь кожної фігури і запусти меню ще раз");
    }

    private static List<ShapeBody> FindShapePrefabs()
    {
        var prefabs = new List<ShapeBody>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (prefab != null && prefab.TryGetComponent(out ShapeBody body)) prefabs.Add(body);
        }

        return prefabs;
    }

    // Частинки вибуху бомби; решту налаштувань ExplosionEffect задає сам
    private static void CreateExplosion(GameConfig config, PlayArea playArea, BombSkill bomb)
    {
        var explosion = CreateObject<ExplosionEffect>("Explosion");
        UiBuilder.SetReference(explosion, "_config", config);
        UiBuilder.SetReference(explosion, "_playArea", playArea);
        UiBuilder.SetReference(explosion, "_bomb", bomb);

        var material = AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath);
        if (material == null) Debug.LogWarning($"Build Scene: не знайдено {ParticleMaterialPath} — признач матеріал частинок вручну");
        else explosion.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
    }

    private static T CreateObject<T>(string objectName) where T : Component
    {
        return CreateGameObject(objectName).AddComponent<T>();
    }

    private static GameObject CreateGameObject(string objectName)
    {
        var gameObject = new GameObject(objectName);
        Undo.RegisterCreatedObjectUndo(gameObject, Title);
        return gameObject;
    }

    private static void SetObjectArray<T>(SerializedProperty array, List<T> values) where T : Object
    {
        array.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    private static T FindAsset<T>() where T : Object
    {
        string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}");
        return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
    }
}
