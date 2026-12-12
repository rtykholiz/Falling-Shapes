using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UI = UnityEngine.UI;

// Меню «Falling Shapes → Build Screens»: додає в Canvas з Build HUD вікна (правила, рівні, пауза, результат,
// налаштування) і ScreenManager. Тексти — ключі таблиці локалізації UI; англійський текст лише до її завантаження
public static partial class UiBuilder
{
    private const string ScreensName = "Screens";
    private const int ModalPadding = 24;
    private const float ModalSpacing = 12f;
    private const float ModalWidth = 360f;
    private const float WideModalWidth = 520f;
    private const float ButtonHeight = 44f;
    private const float TitleSize = 24f;
    private const float BodySize = 16f;
    private const float RowHeight = 24f;
    private const float LevelGap = 12f;
    private const float LevelTextSize = 22f;
    private const float LevelCellSize = 80f;
    private const float ScrollbarWidth = 6f;
    private const float ScrollbarSpacing = 6f;
    private const float ScrollSensitivity = 30f;
    private const float SettingsRowHeight = 30f;
    private const float SettingsLabelWidth = 100f;
    private const float VolumeValueWidth = 24f;
    private const float SliderHeight = 20f;
    private const float DropdownHeight = 30f;
    private const int MaxVolume = 10;
    private const float AdImageHeight = 200f;
    private const float HintsParagraphSpacing = 8f;
    private const string AdsConfigPath = "Assets/Data/AdsConfig.asset";

    private static readonly Color OverlayFill = new Color(2f / 255f, 6f / 255f, 23f / 255f, 0.6f);
    private static readonly Color Accent = Hex(0x38BDF8);
    private static readonly Color AccentText = Hex(0x0B1120);
    private static readonly Color LevelFill = new Color(1f, 1f, 1f, 0.04f);
    private static readonly Color LevelBorder = new Color(1f, 1f, 1f, 0.15f);

    [MenuItem("Falling Shapes/Build Screens")]
    private static void BuildScreens()
    {
        var hud = Object.FindAnyObjectByType<HudView>();
        var session = Object.FindAnyObjectByType<GameSession>();
        var sounds = Object.FindAnyObjectByType<GameSounds>();
        if (hud == null || session == null || sounds == null)
        {
            EditorUtility.DisplayDialog("Build Screens", "Спершу запустіть Build HUD. У сцені мають бути GameSession і GameSounds.", "OK");
            return;
        }

        var levels = GetReference<LevelDatabase>(session, "_levels");
        if (levels == null)
        {
            EditorUtility.DisplayDialog("Build Screens", "У GameSession не задано LevelDatabase.", "OK");
            return;
        }

        Transform safeArea = hud.transform.parent;
        if (!RemoveOldScreens(safeArea)) return;

        RectTransform root = CreateRect(ScreensName, safeArea);
        Stretch(root);
        // Вікна під хедером, щоб не закривали рахунок і кнопки меню
        root.offsetMax = new Vector2(0f, -HeaderHeight);
        var manager = root.gameObject.AddComponent<ScreenManager>();
        SetReference(manager, "_session", session);
        SetReference(manager, "_headerMenuButton", FindButton(hud.transform, "Buttons/MenuButton"));
        SetReference(manager, "_headerSettingsButton", FindButton(hud.transform, "Buttons/SettingsButton"));

        BuildStartScreen(root, manager);
        BuildLevelsScreen(root, manager, levels);
        BuildMenuScreen(root, manager);
        BuildResultScreen(root, manager, session);
        BuildSettingsScreen(root, manager, sounds);
        BuildHintsScreen(root, manager, session, safeArea);
        // Останнім, щоб вікно реклами було поверх результату
        BuildAdWindow(root, session);

        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Screens");
        EditorSceneManager.MarkSceneDirty(session.gameObject.scene);
        Debug.Log("Build Screens: вікна створено");
    }

    private static bool RemoveOldScreens(Transform safeArea)
    {
        Transform old = safeArea.Find(ScreensName);
        if (old == null) return true;
        if (!EditorUtility.DisplayDialog("Build Screens", $"«{ScreensName}» уже є. Замінити?", "Замінити", "Скасувати"))
            return false;

        Undo.DestroyObjectImmediate(old.gameObject);
        return true;
    }

    // Правила; на старті без «Назад», з меню й результату — з нею
    private static void BuildStartScreen(Transform root, ScreenManager manager)
    {
        RectTransform screen = CreateScreen("Start", root, ModalWidth, out RectTransform modal);
        CreateTitle(modal, "Falling Shapes", "title");
        TMP_Text rules = Localize(CreateText("Rules", modal, "Rules", BodySize, Text, false), "rules");
        rules.textWrappingMode = TextWrappingModes.Normal;
        rules.alignment = TextAlignmentOptions.TopLeft;

        SetReference(manager, "_startScreen", screen.gameObject);
        SetReference(manager, "_startButton", CreateTextButton(modal, "StartButton", "Start game", "startGame", true));
        SetReference(manager, "_rulesBackButton", CreateTextButton(modal, "BackButton", "Back", "back", false));
    }

    private static void BuildLevelsScreen(Transform root, ScreenManager manager, LevelDatabase levels)
    {
        RectTransform screen = CreateScreen("Levels", root, WideModalWidth, out RectTransform modal);
        CreateTitle(modal, "Levels", "levels");

        RectTransform gridRect = CreateScrollArea(screen, modal);
        var grid = gridRect.gameObject.AddComponent<UI.GridLayoutGroup>();
        grid.spacing = new Vector2(LevelGap, LevelGap);
        grid.cellSize = new Vector2(LevelCellSize, LevelCellSize);
        grid.constraint = UI.GridLayoutGroup.Constraint.FixedColumnCount;
        LevelButtonView template = CreateLevelButton(gridRect);

        var view = screen.gameObject.AddComponent<LevelSelectView>();
        SetReference(view, "_levels", levels);
        SetReference(view, "_grid", grid);
        SetReference(view, "_template", template);

        SetReference(manager, "_levelsScreen", screen.gameObject);
        SetReference(manager, "_levelSelect", view);
    }

    // Прокрутка, коли вміст не влазить в екран; повертає Content, у який кладуться елементи
    private static RectTransform CreateScrollArea(RectTransform screen, RectTransform modal)
    {
        RectTransform scrollRect = CreateRect("Scroll", modal);
        scrollRect.gameObject.AddComponent<UI.LayoutElement>();

        RectTransform viewport = CreateRect("Viewport", scrollRect);
        Stretch(viewport);
        // Місце під смугу завжди зарезервоване: якщо ширина міняється з появою смуги, кнопки перераховуються
        // і смуга мерехтить (з'являється-зникає щокадру)
        viewport.offsetMax = new Vector2(-(ScrollbarWidth + ScrollbarSpacing), 0f);
        viewport.gameObject.AddComponent<UI.RectMask2D>();
        // Прозорий фон, щоб гортати можна було й між кнопками
        AddImage(viewport, Color.clear);

        RectTransform content = CreateRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        content.gameObject.AddComponent<UI.ContentSizeFitter>().verticalFit = UI.ContentSizeFitter.FitMode.PreferredSize;

        var scroll = scrollRect.gameObject.AddComponent<UI.ScrollRect>();
        scroll.horizontal = false;
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.movementType = UI.ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = ScrollSensitivity;
        scroll.verticalScrollbar = CreateScrollbar(scrollRect);
        scroll.verticalScrollbarVisibility = UI.ScrollRect.ScrollbarVisibility.AutoHide;

        var fitter = scrollRect.gameObject.AddComponent<ScrollHeightFitter>();
        SetReference(fitter, "_content", content);
        SetReference(fitter, "_window", modal);
        SetReference(fitter, "_bounds", screen);
        return content;
    }

    private static UI.Scrollbar CreateScrollbar(RectTransform parent)
    {
        var resources = new UI.DefaultControls.Resources
        {
            standard = BuiltinSprite("UISprite"),
            background = BuiltinSprite("Background"),
        };
        GameObject scrollbarObject = UI.DefaultControls.CreateScrollbar(resources);
        scrollbarObject.name = "Scrollbar";
        scrollbarObject.transform.SetParent(parent, false);

        var rect = (RectTransform)scrollbarObject.transform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(ScrollbarWidth, 0f);

        var scrollbar = scrollbarObject.GetComponent<UI.Scrollbar>();
        scrollbar.direction = UI.Scrollbar.Direction.BottomToTop;
        scrollbarObject.GetComponent<UI.Image>().color = ButtonFill;
        if (scrollbar.handleRect != null) scrollbar.handleRect.GetComponent<UI.Image>().color = Muted;
        return scrollbar;
    }

    // Шаблон кнопки рівня; LevelSelectView копіює його для кожного рівня
    private static LevelButtonView CreateLevelButton(Transform grid)
    {
        RectTransform rect = CreateRect("LevelButtonTemplate", grid);
        UI.Image background = AddImage(rect, LevelFill);
        Round(background);
        var border = rect.gameObject.AddComponent<UI.Outline>();
        border.effectColor = LevelBorder;

        var button = rect.gameObject.AddComponent<UI.Button>();
        button.targetGraphic = background;
        // Закриту кнопку затемнює CanvasGroup, а не відтінок кнопки
        UI.ColorBlock colors = button.colors;
        colors.disabledColor = Color.white;
        button.colors = colors;
        var canvasGroup = rect.gameObject.AddComponent<CanvasGroup>();

        TMP_Text label = CreateText("Label", rect, "1", LevelTextSize, Text, true);
        Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Center;

        var view = rect.gameObject.AddComponent<LevelButtonView>();
        SetReference(view, "_button", button);
        SetReference(view, "_background", background);
        SetReference(view, "_border", border);
        SetReference(view, "_label", label);
        SetReference(view, "_canvasGroup", canvasGroup);
        return view;
    }

    private static void BuildMenuScreen(Transform root, ScreenManager manager)
    {
        RectTransform screen = CreateScreen("Menu", root, ModalWidth, out RectTransform modal);
        CreateTitle(modal, "Pause", "pause");

        SetReference(manager, "_menuScreen", screen.gameObject);
        SetReference(manager, "_resumeButton", CreateTextButton(modal, "ContinueButton", "Continue", "continue", true));
        SetReference(manager, "_restartButton", CreateTextButton(modal, "RestartButton", "Start over", "restart", false));
        SetReference(manager, "_menuLevelsButton", CreateTextButton(modal, "LevelsButton", "Levels", "levels", false));
        SetReference(manager, "_menuRulesButton", CreateTextButton(modal, "RulesButton", "Game rules", "rulesButton", false));
    }

    private static void BuildResultScreen(Transform root, ScreenManager manager, GameSession session)
    {
        RectTransform screen = CreateScreen("Result", root, ModalWidth, out RectTransform modal);
        var canvasGroup = screen.gameObject.AddComponent<CanvasGroup>();
        // Заголовок складає ResultView (номер рівня, перемога чи програш)
        TMP_Text title = CreateTitle(modal, "Level 1 complete", null);

        var view = screen.gameObject.AddComponent<ResultView>();
        SetReference(view, "_session", session);
        SetReference(view, "_canvasGroup", canvasGroup);
        SetReference(view, "_modal", modal);
        SetReference(view, "_titleText", title);
        SetReference(view, "_levelText", CreateStatRow(modal, "Level", "level", out TMP_Text levelLabel));
        SetReference(view, "_levelLabel", levelLabel);
        SetReference(view, "_earnedText", CreateStatRow(modal, "Points earned", "score", out _));
        SetReference(view, "_timeText", CreateStatRow(modal, "Time", "time", out _));
        SetReference(view, "_mergesText", CreateStatRow(modal, "Merges", "merges", out _));
        SetReference(view, "_collisionsText", CreateStatRow(modal, "Collisions", "collisions", out _));
        SetReference(view, "_biggestText", CreateStatRow(modal, "Largest group", "largestGroup", out _));
        SetReference(view, "_collectedText", CreateStatRow(modal, "Groups cleared", "groupsCleared", out _));

        UI.Button next = CreateTextButton(modal, "NextButton", "Next level", "nextLevel", true);
        UI.Button retry = CreateTextButton(modal, "RetryButton", "Try again", "tryAgain", true);
        SetReference(view, "_nextButton", next.gameObject);
        SetReference(view, "_retryButton", retry.gameObject);

        SetReference(manager, "_resultScreen", screen.gameObject);
        SetReference(manager, "_result", view);
        SetReference(manager, "_nextButton", next);
        SetReference(manager, "_retryButton", retry);
        SetReference(manager, "_resultLevelsButton", CreateTextButton(modal, "LevelsButton", "Levels", "levels", false));
        SetReference(manager, "_resultRulesButton", CreateTextButton(modal, "RulesButton", "Game rules", "rulesButton", false));
    }

    private static void BuildSettingsScreen(Transform root, ScreenManager manager, GameSounds sounds)
    {
        RectTransform screen = CreateScreen("Settings", root, ModalWidth, out RectTransform modal);
        CreateTitle(modal, "Settings", "settings");

        RectTransform volumeRow = CreateSettingsRow(modal, "Volume", "volume");
        UI.Slider slider = CreateVolumeSlider(volumeRow);
        TMP_Text value = CreateText("Value", volumeRow, MaxVolume.ToString(), BodySize, Text, true);
        value.alignment = TextAlignmentOptions.MidlineRight;
        value.gameObject.AddComponent<UI.LayoutElement>().minWidth = VolumeValueWidth;

        RectTransform languageRow = CreateSettingsRow(modal, "Language", "language");
        TMP_Dropdown dropdown = CreateLanguageDropdown(languageRow);

        var view = screen.gameObject.AddComponent<SettingsView>();
        SetReference(view, "_sounds", sounds);
        SetReference(view, "_volumeSlider", slider);
        SetReference(view, "_volumeText", value);
        var language = screen.gameObject.AddComponent<LanguageView>();
        SetReference(language, "_dropdown", dropdown);

        SetReference(manager, "_settingsScreen", screen.gameObject);
        SetReference(manager, "_settingsBackButton", CreateTextButton(modal, "BackButton", "Back", "back", false));
    }

    // Текст підказок складає HintsView з чисел і сум поточного рівня
    private static void BuildHintsScreen(Transform root, ScreenManager manager, GameSession session, Transform safeArea)
    {
        RectTransform screen = CreateScreen("Hints", root, ModalWidth, out RectTransform modal);
        CreateTitle(modal, "Hints", "hints");

        TMP_Text body = CreateText("Body", modal, string.Empty, BodySize, Text, false);
        body.textWrappingMode = TextWrappingModes.Normal;
        body.alignment = TextAlignmentOptions.TopLeft;
        body.paragraphSpacing = HintsParagraphSpacing;

        var view = screen.gameObject.AddComponent<HintsView>();
        SetReference(view, "_session", session);
        SetReference(view, "_bodyText", body);

        SetReference(manager, "_hintsScreen", screen.gameObject);
        SetReference(manager, "_hints", view);
        SetReference(manager, "_helpButton", FindButton(safeArea, "HelpButton/Button"));
        SetReference(manager, "_hintsBackButton", CreateTextButton(modal, "BackButton", "Back", "back", false));
    }

    // Власне вікно реклами і AdService, який вирішує, коли його показати
    private static void BuildAdWindow(Transform root, GameSession session)
    {
        RectTransform screen = CreateScreen("AdWindow", root, ModalWidth, out RectTransform modal);
        CreateTitle(modal, "Advertisement", "ad");

        RectTransform imageRect = CreateRect("Image", modal);
        UI.Image image = AddImage(imageRect, Color.white);
        image.preserveAspect = true;
        image.raycastTarget = false;
        imageRect.gameObject.AddComponent<UI.LayoutElement>().preferredHeight = AdImageHeight;

        TMP_Text text = Localize(CreateText("Text", modal, "Your ad could be here", BodySize, Text, false), "adText");
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;

        // Напис кнопки (відлік секунд) задає AdWindowView
        UI.Button close = CreateTextButton(modal, "CloseButton", "Close", null, false);

        var window = screen.gameObject.AddComponent<AdWindowView>();
        SetReference(window, "_closeButton", close);
        SetReference(window, "_closeText", close.GetComponentInChildren<TMP_Text>());
        SetReference(window, "_image", image);
        SetReference(window, "_textBlock", text.gameObject);

        var ads = root.gameObject.AddComponent<AdService>();
        SetReference(ads, "_session", session);
        SetReference(ads, "_config", GetOrCreateAdsConfig());
        SetReference(ads, "_window", window);
    }

    private static AdsConfig GetOrCreateAdsConfig()
    {
        string[] guids = AssetDatabase.FindAssets($"t:{nameof(AdsConfig)}");
        if (guids.Length > 0) return AssetDatabase.LoadAssetAtPath<AdsConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));

        var config = ScriptableObject.CreateInstance<AdsConfig>();
        AssetDatabase.CreateAsset(config, AdsConfigPath);
        Debug.Log($"Build Screens: створено {AdsConfigPath}");
        return config;
    }

    // Рядок налаштувань: підпис фіксованої ширини, далі елемент керування на решту ширини
    private static RectTransform CreateSettingsRow(Transform parent, string text, string key)
    {
        RectTransform row = CreateRect(text, parent);
        var layout = row.gameObject.AddComponent<UI.HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.spacing = ModalSpacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        row.gameObject.AddComponent<UI.LayoutElement>().preferredHeight = SettingsRowHeight;

        TMP_Text label = Localize(CreateText("Label", row, text, BodySize, Text, false), key);
        label.gameObject.AddComponent<UI.LayoutElement>().preferredWidth = SettingsLabelWidth;
        return row;
    }

    // Затемнення на весь екран і вікно по центру, висота під вміст
    private static RectTransform CreateScreen(string objectName, Transform parent, float maxWidth, out RectTransform modal)
    {
        RectTransform screen = CreateRect(objectName, parent);
        Stretch(screen);
        AddImage(screen, OverlayFill);

        modal = CreateRect("Modal", screen);
        modal.anchorMin = new Vector2(0.5f, 0.5f);
        modal.anchorMax = new Vector2(0.5f, 0.5f);
        modal.sizeDelta = new Vector2(maxWidth, 0f);
        Round(AddImage(modal, Panel));

        var column = modal.gameObject.AddComponent<UI.VerticalLayoutGroup>();
        column.padding = new RectOffset(ModalPadding, ModalPadding, ModalPadding, ModalPadding);
        column.spacing = ModalSpacing;
        column.childAlignment = TextAnchor.UpperCenter;
        column.childControlWidth = true;
        column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        modal.gameObject.AddComponent<UI.ContentSizeFitter>().verticalFit = UI.ContentSizeFitter.FitMode.PreferredSize;

        var fitter = modal.gameObject.AddComponent<MaxWidthFitter>();
        SetFloat(fitter, "_maxWidth", maxWidth);

        screen.gameObject.SetActive(false);
        return screen;
    }

    // key = null — текст задає скрипт вікна
    private static TMP_Text CreateTitle(Transform modal, string text, string key)
    {
        TMP_Text title = CreateText("Title", modal, text, TitleSize, Text, true);
        title.alignment = TextAlignmentOptions.Center;
        title.textWrappingMode = TextWrappingModes.Normal;
        if (key != null) Localize(title, key);
        return title;
    }

    // Основна кнопка — з акцентним фоном, інші — напівпрозорі; key = null — напис задає скрипт
    private static UI.Button CreateTextButton(Transform parent, string objectName, string text, string key, bool isPrimary)
    {
        UI.Button button = CreateButton(objectName, parent, ButtonHeight, isPrimary ? Accent : ButtonFill);
        Round((UI.Image)button.targetGraphic);
        button.gameObject.AddComponent<UI.LayoutElement>().preferredHeight = ButtonHeight;

        TMP_Text label = CreateText("Label", button.transform, text, BodySize, isPrimary ? AccentText : Text, true);
        Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Center;
        if (key != null) Localize(label, key);
        return button;
    }

    // Рядок статистики: назва зліва, значення справа
    private static TMP_Text CreateStatRow(Transform parent, string text, string key, out TMP_Text label)
    {
        RectTransform row = CreateRect(text, parent);
        row.gameObject.AddComponent<UI.LayoutElement>().preferredHeight = RowHeight;

        label = Localize(CreateText("Label", row, text, BodySize, Muted, false), key);
        Stretch(label.rectTransform);
        TMP_Text value = CreateText("Value", row, "0", BodySize, Text, true);
        Stretch(value.rectTransform);
        value.alignment = TextAlignmentOptions.MidlineRight;
        return value;
    }

    private static UI.Slider CreateVolumeSlider(Transform parent)
    {
        var resources = new UI.DefaultControls.Resources
        {
            standard = BuiltinSprite("UISprite"),
            background = BuiltinSprite("Background"),
            knob = BuiltinSprite("Knob"),
        };
        GameObject sliderObject = UI.DefaultControls.CreateSlider(resources);
        sliderObject.transform.SetParent(parent, false);

        var slider = sliderObject.GetComponent<UI.Slider>();
        slider.minValue = 0f;
        slider.maxValue = MaxVolume;
        slider.wholeNumbers = true;
        slider.value = MaxVolume;
        if (slider.fillRect != null) slider.fillRect.GetComponent<UI.Image>().color = Accent;

        var layout = sliderObject.AddComponent<UI.LayoutElement>();
        layout.flexibleWidth = 1f;
        layout.preferredHeight = SliderHeight;
        return slider;
    }

    // Пункти списку заповнює LanguageView з доступних мов
    private static TMP_Dropdown CreateLanguageDropdown(Transform parent)
    {
        var resources = new TMP_DefaultControls.Resources
        {
            standard = BuiltinSprite("UISprite"),
            background = BuiltinSprite("Background"),
            inputField = BuiltinSprite("InputFieldBackground"),
            knob = BuiltinSprite("Knob"),
            checkmark = BuiltinSprite("Checkmark"),
            dropdown = BuiltinSprite("DropdownArrow"),
            mask = BuiltinSprite("UIMask"),
        };
        GameObject dropdownObject = TMP_DefaultControls.CreateDropdown(resources);
        dropdownObject.transform.SetParent(parent, false);

        var dropdown = dropdownObject.GetComponent<TMP_Dropdown>();
        dropdown.ClearOptions();
        var layout = dropdownObject.AddComponent<UI.LayoutElement>();
        layout.flexibleWidth = 1f;
        // Без явної висоти рядок стискає поле до висоти фонового спрайта
        layout.preferredHeight = DropdownHeight;
        return dropdown;
    }

    private static Sprite BuiltinSprite(string spriteName)
    {
        return AssetDatabase.GetBuiltinExtraResource<Sprite>($"UI/Skin/{spriteName}.psd");
    }

    // Вбудований спрайт з округлими кутами, як border-radius у прототипі
    private static void Round(UI.Image image)
    {
        image.sprite = BuiltinSprite("UISprite");
        image.type = UI.Image.Type.Sliced;
    }

    private static UI.Button FindButton(Transform root, string path)
    {
        Transform child = root.Find(path);
        UI.Button button = child != null ? child.GetComponent<UI.Button>() : null;
        if (button == null) Debug.LogError($"Build Screens: не знайдено кнопку {path} у {root.name}", root);
        return button;
    }

    private static T GetReference<T>(Object target, string fieldName) where T : Object
    {
        SerializedProperty property = new SerializedObject(target).FindProperty(fieldName);
        return property != null ? property.objectReferenceValue as T : null;
    }

    private static void SetFloat(Object target, string fieldName, float value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(fieldName);
        if (property == null)
        {
            Debug.LogError($"UiBuilder: у {target.GetType().Name} немає поля {fieldName}", target);
            return;
        }

        property.floatValue = value;
        serialized.ApplyModifiedProperties();
    }
}
