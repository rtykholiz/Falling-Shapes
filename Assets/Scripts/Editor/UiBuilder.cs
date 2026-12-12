using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

// Меню «Falling Shapes → Build HUD»: збирає Canvas з хедером і кнопками під ним та прив'язує посилання.
// Розміри й кольори — з CSS прототипу; вигляд далі правиться в редакторі
public static partial class UiBuilder
{
    private const string CanvasName = "UI";
    // Масштаб за висотою: хедер ~6% висоти екрана і на телефоні, і на ПК, як у прототипі
    private static readonly Vector2 ReferenceResolution = new Vector2(1000f, 1000f);
    private const float MatchHeight = 1f;

    private const float HeaderHeight = 56f;
    private const float HeaderPadding = 16f;
    private const float HeaderButtonSize = 40f;
    private const float HeaderButtonGap = 15f;
    private const float SkillSize = 56f;
    private const float SkillMargin = 16f;
    private const float RingThickness = 6f;
    private const string BombIconPath = "Assets/GameSettings/Themes/Images/bomb.png";
    private const string BombBackgroundPath = "Assets/GameSettings/Themes/Images/bomb-button-bg.png";
    private const string SkillShapePath = "Assets/GameSettings/Themes/Images/skill-shape.png";
    private const string SettingsIconPath = "Assets/GameSettings/Themes/Images/sound-settings.png";
    private const string HelpButtonPath = "Assets/GameSettings/Themes/Images/hint-button.png";

    private static readonly Color Panel = Hex(0x111827);
    private static readonly Color Text = Hex(0xF1F5F9);
    private static readonly Color Muted = Hex(0x94A3B8);
    private static readonly Color ButtonFill = new Color(1f, 1f, 1f, 0.06f);
    private static readonly Color RingLine = Hex(0xFFC94A);
    private static readonly Color RingEdge = Hex(0x2C303A);
    private static readonly Color Shade = new Color(0f, 0f, 0f, 0.68f);
    private static readonly Color BombFill = Hex(0x5B55FF);
    private static readonly Color HelpFill = Hex(0x334155);

    [MenuItem("Falling Shapes/Build HUD")]
    private static void BuildHud()
    {
        var session = Object.FindAnyObjectByType<GameSession>();
        var bomb = Object.FindAnyObjectByType<BombSkill>();
        var playArea = Object.FindAnyObjectByType<PlayArea>();
        if (session == null || bomb == null || playArea == null)
        {
            EditorUtility.DisplayDialog("Build HUD", "У сцені мають бути GameSession, BombSkill і PlayArea.", "OK");
            return;
        }

        if (!RemoveOldCanvas()) return;

        EnsureEventSystem();
        Transform safeArea = CreateCanvas();
        RectTransform header = CreateHeader(safeArea, session);
        CreateBombButton(safeArea, bomb);
        CreateHelpButton(safeArea);

        SetReference(playArea, "_header", header);
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
        Debug.Log("Build HUD: Canvas «UI» створено");
    }

    // Повторна збірка замінює старий Canvas (з Undo)
    private static bool RemoveOldCanvas()
    {
        var oldHud = Object.FindAnyObjectByType<HudView>();
        if (oldHud == null) return true;

        Canvas oldCanvas = oldHud.GetComponentInParent<Canvas>();
        GameObject root = oldCanvas != null ? oldCanvas.rootCanvas.gameObject : oldHud.gameObject;
        if (!EditorUtility.DisplayDialog("Build HUD", $"«{root.name}» уже є. Замінити?", "Замінити", "Скасувати"))
            return false;

        Undo.DestroyObjectImmediate(root);
        return true;
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindAnyObjectByType<EventSystem>() != null) return;

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        Undo.RegisterCreatedObjectUndo(eventSystem, "Create EventSystem");
    }

    private static Transform CreateCanvas()
    {
        var canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas),
            typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Build HUD");

        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = MatchHeight;

        RectTransform safeArea = CreateRect("SafeArea", canvasObject.transform);
        Stretch(safeArea);
        safeArea.gameObject.AddComponent<SafeAreaFitter>();
        return safeArea;
    }

    private static RectTransform CreateHeader(Transform parent, GameSession session)
    {
        RectTransform header = CreateRect("Header", parent);
        header.anchorMin = new Vector2(0f, 1f);
        header.anchorMax = new Vector2(1f, 1f);
        header.pivot = new Vector2(0.5f, 1f);
        header.sizeDelta = new Vector2(0f, HeaderHeight);
        header.anchoredPosition = Vector2.zero;
        AddImage(header, Panel);

        TMP_Text score = CreateScoreGroup(header, out TMP_Text target);
        TMP_Text level = CreateCenterGroup(header, out TMP_Text timer);
        CreateHeaderButtons(header);

        var hud = header.gameObject.AddComponent<HudView>();
        SetReference(hud, "_session", session);
        SetReference(hud, "_scoreText", score);
        SetReference(hud, "_targetText", target);
        SetReference(hud, "_levelText", level);
        SetReference(hud, "_timerText", timer);

        var fitter = header.gameObject.AddComponent<HeaderFitter>();
        SetReference(fitter, "_left", header.Find("Score"));
        SetReference(fitter, "_center", header.Find("Center"));
        SetReference(fitter, "_right", header.Find("Buttons"));
        return header;
    }

    // Зліва: «POINTS 0 / 20»
    private static TMP_Text CreateScoreGroup(RectTransform header, out TMP_Text target)
    {
        RectTransform group = CreateRect("Score", header);
        group.anchorMin = new Vector2(0f, 0f);
        group.anchorMax = new Vector2(0.5f, 1f);
        group.pivot = new Vector2(0f, 0.5f);
        group.offsetMin = new Vector2(HeaderPadding, 0f);
        group.offsetMax = Vector2.zero;
        AddRow(group, TextAnchor.MiddleLeft, 8f);

        Localize(CreateText("Label", group, "Points", 14f, Muted, false), "points");
        TMP_Text value = CreateText("Value", group, "0", 22f, Text, true);
        target = CreateText("Target", group, "/ 0", 14f, Muted, false);
        return value;
    }

    // По центру: рівень і суми, під ними таймер
    private static TMP_Text CreateCenterGroup(RectTransform header, out TMP_Text timer)
    {
        RectTransform group = CreateRect("Center", header);
        group.anchorMin = new Vector2(0.5f, 0f);
        group.anchorMax = new Vector2(0.5f, 1f);
        group.sizeDelta = new Vector2(400f, 0f);
        var column = group.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        column.childAlignment = TextAnchor.MiddleCenter;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = false;
        column.childForceExpandHeight = false;

        TMP_Text level = CreateText("Level", group, "LEVEL 1", 14f, Muted, false);
        level.alignment = TextAlignmentOptions.Center;
        // Як text-transform: uppercase у CSS прототипу
        level.fontStyle = FontStyles.UpperCase;
        timer =CreateText("Timer", group, "00:00", 22f, Text, true);
        timer.alignment = TextAlignmentOptions.Center;
        return level;
    }

    // Справа: налаштування звуку й меню; Build Screens знаходить їх за назвою
    private static void CreateHeaderButtons(RectTransform header)
    {
        RectTransform group = CreateRect("Buttons", header);
        group.anchorMin = new Vector2(0.5f, 0f);
        group.anchorMax = new Vector2(1f, 1f);
        group.pivot = new Vector2(1f, 0.5f);
        group.offsetMin = Vector2.zero;
        group.offsetMax = new Vector2(-HeaderPadding, 0f);
        AddRow(group, TextAnchor.MiddleRight, HeaderButtonGap);

        UnityEngine.UI.Button settings = CreateButton("SettingsButton", group, HeaderButtonSize, ButtonFill);
        // Іконка на всю кнопку, як background-size: contain у прототипі
        SetIconSprite(CreateIcon(settings.transform, 1f), SettingsIconPath);
        UnityEngine.UI.Button menu = CreateButton("MenuButton", group, HeaderButtonSize, ButtonFill);
        CreateBurger(menu.transform);
    }

    private static void CreateBurger(Transform button)
    {
        RectTransform bars = CreateRect("Bars", button);
        Stretch(bars);
        var column = bars.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        column.childAlignment = TextAnchor.MiddleCenter;
        column.spacing = 5f;
        column.childControlWidth = false;
        column.childControlHeight = false;
        column.childForceExpandWidth = false;
        column.childForceExpandHeight = false;

        for (int i = 0; i < 3; i++)
        {
            RectTransform bar = CreateRect("Bar", bars);
            bar.sizeDelta = new Vector2(18f, 2f);
            AddImage(bar, Text).raycastTarget = false;
        }
    }

    // Лівий верхній кут поля під хедером
    private static void CreateBombButton(Transform parent, BombSkill bomb)
    {
        RectTransform root = CreateRect("BombButton", parent);
        PlaceUnderHeader(root, 0);

        RectTransform content = CreateRect("Content", root);
        Stretch(content);

        Sprite circleSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        RectTransform edge = CreateRect("RingEdge", content);
        Stretch(edge, -RingThickness);
        AddImage(edge, RingEdge).raycastTarget = false;

        RectTransform ringRect = CreateRect("Ring", content);
        Stretch(ringRect, -RingThickness);
        UnityEngine.UI.Image ring = AddFilledImage(ringRect, RingLine, circleSprite, true);

        UnityEngine.UI.Button button = CreateButton("Button", content, SkillSize, Color.white);
        Stretch((RectTransform)button.transform);
        SetButtonBackground(button, BombBackgroundPath, BombFill);
        UnityEngine.UI.Image icon = CreateIcon(button.transform, 0.8f);
        SetIconSprite(icon, BombIconPath);

        // Затемнення тієї ж форми, що й фон, щоб не виступало за заокруглені кути
        var shapeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkillShapePath);
        RectTransform shadeRect = CreateRect("Shade", button.transform);
        Stretch(shadeRect);
        UnityEngine.UI.Image shade = AddFilledImage(shadeRect, Shade, shapeSprite != null ? shapeSprite : circleSprite, false);

        TMP_Text time = CreateText("Time", button.transform, string.Empty, 20f, Color.white, true);
        Stretch(time.rectTransform);
        time.alignment = TextAlignmentOptions.Center;

        var view = root.gameObject.AddComponent<BombButtonView>();
        SetReference(view, "_bomb", bomb);
        SetReference(view, "_content", content.gameObject);
        SetReference(view, "_button", button);
        SetReference(view, "_ring", ring);
        SetReference(view, "_shade", shade);
        SetReference(view, "_icon", icon);
        SetReference(view, "_timeText", time);
    }

    // Під бомбою; Build Screens прив'язує її до вікна підказок за назвою
    private static void CreateHelpButton(Transform parent)
    {
        RectTransform root = CreateRect("HelpButton", parent);
        PlaceUnderHeader(root, 1);
        UnityEngine.UI.Button button = CreateButton("Button", root, SkillSize, Color.white);
        Stretch((RectTransform)button.transform);
        // Картинка — це вся кнопка разом з фоном
        SetButtonBackground(button, HelpButtonPath, HelpFill);
        CreateIcon(button.transform, 0.6f);
    }

    private static void PlaceUnderHeader(RectTransform rect, int row)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(SkillSize, SkillSize);
        float top = HeaderHeight + SkillMargin + row * (SkillSize + SkillMargin);
        rect.anchoredPosition = new Vector2(SkillMargin, -top);
    }

    private static RectTransform CreateRect(string objectName, Transform parent)
    {
        var gameObject = new GameObject(objectName, typeof(RectTransform));
        gameObject.layer = LayerMask.NameToLayer("UI");
        var rect = (RectTransform)gameObject.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void AddRow(RectTransform rect, TextAnchor alignment, float spacing)
    {
        var row = rect.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        row.childAlignment = alignment;
        row.spacing = spacing;
        row.childControlWidth = false;
        row.childControlHeight = false;
        row.childForceExpandWidth = false;
        row.childForceExpandHeight = false;
    }

    private static UnityEngine.UI.Image AddImage(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = color;
        return image;
    }

    // Image, що заповнюється по колу від верху; clockwise = false — від кінця лінії до верху
    private static UnityEngine.UI.Image AddFilledImage(RectTransform rect, Color color, Sprite sprite, bool clockwise)
    {
        UnityEngine.UI.Image image = AddImage(rect, color);
        image.sprite = sprite;
        image.type = UnityEngine.UI.Image.Type.Filled;
        image.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
        image.fillOrigin = (int)UnityEngine.UI.Image.Origin360.Top;
        image.fillClockwise = clockwise;
        image.fillAmount = 1f;
        image.raycastTarget = false;
        return image;
    }

    private static UnityEngine.UI.Button CreateButton(string objectName, Transform parent, float size, Color color)
    {
        RectTransform rect = CreateRect(objectName, parent);
        rect.sizeDelta = new Vector2(size, size);
        UnityEngine.UI.Image image = AddImage(rect, color);
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        return button;
    }

    // Місце для іконки: спрайт призначається в редакторі
    private static UnityEngine.UI.Image CreateIcon(Transform parent, float sizeRatio)
    {
        RectTransform rect = CreateRect("Icon", parent);
        float inset = (1f - sizeRatio) / 2f;
        rect.anchorMin = new Vector2(inset, inset);
        rect.anchorMax = new Vector2(1f - inset, 1f - inset);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        UnityEngine.UI.Image image = AddImage(rect, Color.white);
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    // Градієнти з прототипу запечені в PNG, бо uGUI не малює градієнти
    private static void SetButtonBackground(UnityEngine.UI.Button button, string path, Color fallback)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        var image = (UnityEngine.UI.Image)button.targetGraphic;
        if (sprite == null)
        {
            Debug.LogWarning($"Build HUD: немає спрайта {path}, фон лишається суцільним");
            image.color = fallback;
            return;
        }

        image.sprite = sprite;
    }

    // Без спрайта іконка лишається вимкненою, щоб не було білого квадрата
    private static void SetIconSprite(UnityEngine.UI.Image icon, string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            Debug.LogWarning($"Build HUD: немає спрайта {path} (Texture Type має бути Sprite)");
            return;
        }

        icon.sprite = sprite;
        icon.enabled = true;
    }

    private static TMP_Text CreateText(string objectName, Transform parent, string text, float size, Color color, bool bold)
    {
        RectTransform rect = CreateRect(objectName, parent);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        // У рядку, що не керує шириною дітей, розмір під текст, щоб сусіди не налазили один на одного
        var row = parent.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
        if (row != null && !row.childControlWidth)
        {
            rect.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().horizontalFit =
                UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        }

        rect.sizeDelta = new Vector2(rect.sizeDelta.x, size * 1.3f);
        return label;
    }

    // Текст береться з таблиці локалізації за ключем
    private static TMP_Text Localize(TMP_Text text, string key)
    {
        text.gameObject.AddComponent<LocalizedText>().SetKey(key);
        return text;
    }

    // Спільне з SceneBuilder: поля [SerializeField] private заповнюємо через SerializedObject
    internal static void SetReference(Object target, string fieldName, Object value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(fieldName);
        if (property == null)
        {
            Debug.LogError($"UiBuilder: у{target.GetType().Name} немає поля {fieldName}", target);
            return;
        }

        property.objectReferenceValue = value;
        serialized.ApplyModifiedProperties();
    }

    private static Color Hex(uint rgb)
    {
        return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 0xFF);
    }
}
