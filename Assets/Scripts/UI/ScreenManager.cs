using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Перемикає вікна (правила, рівні, пауза, результат, налаштування, підказки) і передає натискання кнопок у GameSession.
// Логіка — як showOverlay / openOverGame / closeOverGame у прототипі
public class ScreenManager : MonoBehaviour
{
    [SerializeField] private GameSession _session;
    [SerializeField] private LevelSelectView _levelSelect;
    [SerializeField] private ResultView _result;
    [SerializeField] private HintsView _hints;

    [Header("Вікна")]
    [SerializeField] private GameObject _startScreen;
    [SerializeField] private GameObject _levelsScreen;
    [SerializeField] private GameObject _menuScreen;
    [SerializeField] private GameObject _resultScreen;
    [SerializeField] private GameObject _settingsScreen;
    [SerializeField] private GameObject _hintsScreen;

    [Header("Хедер")]
    [SerializeField] private Button _headerMenuButton;
    [SerializeField] private Button _headerSettingsButton;

    [Header("Правила")]
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _rulesBackButton;

    [Header("Пауза")]
    [SerializeField] private Button _resumeButton;
    [SerializeField] private Button _restartButton;
    [SerializeField] private Button _menuLevelsButton;
    [SerializeField] private Button _menuRulesButton;

    [Header("Результат")]
    [SerializeField] private Button _nextButton;
    [SerializeField] private Button _retryButton;
    [SerializeField] private Button _resultLevelsButton;
    [SerializeField] private Button _resultRulesButton;

    [Header("Налаштування")]
    [SerializeField] private Button _settingsBackButton;

    [Header("Підказки")]
    [SerializeField] private Button _helpButton;
    [SerializeField] private Button _hintsBackButton;

    private GameObject[] _screens;
    private GameObject _visibleScreen;
    // Куди повернутись після вікна поверх гри (налаштування, підказки) і чи продовжити гру
    private GameObject _overReturn;
    private bool _overResume;

    private void Awake()
    {
        if (_session == null || _levelSelect == null || _result == null || _hints == null)
        {
            Debug.LogError($"{name}: не задано GameSession, LevelSelectView, ResultView або HintsView", this);
            enabled = false;
            return;
        }

        _screens = new[] { _startScreen, _levelsScreen, _menuScreen, _resultScreen, _settingsScreen, _hintsScreen };
        BindButtons();
    }

    private void OnEnable()
    {
        _session.StateChanged += OnStateChanged;
        _levelSelect.LevelChosen += OnLevelChosen;
    }

    private void OnDisable()
    {
        _session.StateChanged -= OnStateChanged;
        _levelSelect.LevelChosen -= OnLevelChosen;
    }

    private void Start()
    {
        ShowStart();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) ToggleMenu();
    }

    private void BindButtons()
    {
        Bind(_headerMenuButton, ToggleMenu);
        Bind(_headerSettingsButton, OpenSettings);
        Bind(_startButton, ShowLevels);
        Bind(_rulesBackButton, CloseRules);
        Bind(_resumeButton, _session.Resume);
        Bind(_restartButton, _session.RestartLevel);
        Bind(_menuLevelsButton, ShowLevels);
        Bind(_menuRulesButton, ShowRules);
        Bind(_nextButton, _session.StartNextLevel);
        Bind(_retryButton, _session.RestartLevel);
        Bind(_resultLevelsButton, ShowLevels);
        Bind(_resultRulesButton, ShowRules);
        Bind(_settingsBackButton, CloseOverGame);
        Bind(_helpButton, OpenHints);
        Bind(_hintsBackButton, CloseOverGame);
    }

    private void Bind(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
        {
            Debug.LogError($"{name}: не задано одну з кнопок вікон", this);
            return;
        }

        button.onClick.AddListener(action);
    }

    private void OnStateChanged(GameState state)
    {
        switch (state)
        {
            case GameState.Running:
                HideAll();
                break;
            case GameState.Paused:
                // Налаштування відкриваються раніше за паузу — тоді меню не потрібне
                if (_visibleScreen == null) Show(_menuScreen);
                break;
            case GameState.Won:
            case GameState.Lost:
                Show(_resultScreen);
                _result.Show();
                break;
        }
    }

    private void ToggleMenu()
    {
        if (_session.State == GameState.Running) _session.Pause();
        else if (_session.State == GameState.Paused) _session.Resume();
    }

    private void ShowStart()
    {
        _rulesBackButton.gameObject.SetActive(false);
        Show(_startScreen);
    }

    private void ShowRules()
    {
        _rulesBackButton.gameObject.SetActive(true);
        Show(_startScreen);
    }

    // Повертає до меню, якщо гра на паузі, інакше до результату
    private void CloseRules()
    {
        Show(_session.State == GameState.Paused ? _menuScreen : _resultScreen);
    }

    // Поточну гру (якщо була) скасовуємо
    private void ShowLevels()
    {
        if (_session.State != GameState.Idle) _session.StopLevel();
        Show(_levelsScreen);
        _levelSelect.Refresh(_session.UnlockedLevel);
    }

    private void OnLevelChosen(int number)
    {
        HideAll();
        _session.StartLevel(number);
    }

    private void OpenSettings()
    {
        OpenOverGame(_settingsScreen);
    }

    private void OpenHints()
    {
        _hints.CountClick();
        OpenOverGame(_hintsScreen);
    }

    // Якщо гра йде, вона стає на паузу, а CloseOverGame її продовжить.
    // Перемикання між налаштуваннями й підказками не змінює, куди повертатись
    private void OpenOverGame(GameObject screen)
    {
        if (_visibleScreen == screen) return;

        if (!IsOverGame(_visibleScreen))
        {
            _overReturn = _visibleScreen;
            _overResume = _session.State == GameState.Running;
        }

        Show(screen);
        _session.Pause();
    }

    private void CloseOverGame()
    {
        if (_overResume) _session.Resume();
        else if (_overReturn != null) Show(_overReturn);
        else HideAll();
    }

    private bool IsOverGame(GameObject screen)
    {
        return screen != null && (screen == _settingsScreen || screen == _hintsScreen);
    }

    private void Show(GameObject screen)
    {
        HideAll();
        if (screen == null) return;

        screen.SetActive(true);
        _visibleScreen = screen;
    }

    private void HideAll()
    {
        foreach (GameObject screen in _screens)
        {
            if (screen != null) screen.SetActive(false);
        }

        _visibleScreen = null;
    }
}
