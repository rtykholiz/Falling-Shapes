using System;
using UnityEngine;

// Хід рівня: очки, таймер, зарахування сум, перемога й програш, пауза (стан гри з прототипу)
public class GameSession : MonoBehaviour
{
    [SerializeField] private GameConfig _config;
    [SerializeField] private LevelDatabase _levels;
    [SerializeField] private ShapeSpawner _spawner;
    [SerializeField] private ShapeCollisionRules _collisionRules;
    [SerializeField] private ShapeRegistry _registry;
    [SerializeField] private DragController _drag;

    public GameState State { get; private set; } = GameState.Idle;

    // Найбільший відкритий рівень; кількість рівнів + 1 — пройдено всі
    public int UnlockedLevel { get; private set; } = 1;
    public int LevelNumber { get; private set; }
    public LevelData Level { get; private set; }
    public int Score { get; private set; }
    public float Elapsed { get; private set; }
    public SessionStats Stats { get; } = new SessionStats();
    public bool IsLastLevel => LevelNumber >= _levels.Count;

    public event Action<GameState> StateChanged;

    // Рівень почався заново: поле порожнє, очки й статистика скинуті
    public event Action LevelStarted;

    // Зміна очок (+ або −) і де її показати
    public event Action<int, Vector3> ScoreChanged;

    // Тіла з'єдналися; true — сума групи зарахована й група зникає
    public event Action<ShapeBody, bool> GroupMerged;

    private void Awake()
    {
        if (_config == null) Debug.LogError($"{name}: не задано GameConfig", this);
        if (_levels == null) Debug.LogError($"{name}: не задано LevelDatabase", this);
        if (_spawner == null) Debug.LogError($"{name}: не задано ShapeSpawner", this);
        if (_collisionRules == null) Debug.LogError($"{name}: не задано ShapeCollisionRules", this);
        if (_registry == null) Debug.LogError($"{name}: не задано ShapeRegistry", this);
        if (_drag == null) Debug.LogError($"{name}: не задано DragController", this);

        if (_drag != null) _drag.enabled = false;
        LoadProgress();
    }

    // Збережений рівень обмежуємо поточною кількістю рівнів (їх могли видалити)
    private void LoadProgress()
    {
        int levelCount = _levels != null ? _levels.Count : 0;
        UnlockedLevel = Mathf.Min(SaveData.LoadUnlockedLevel(), levelCount + 1);
    }

    private void OnEnable()
    {
        if (_collisionRules == null) return;
        _collisionRules.Merged += OnMerged;
        _collisionRules.Penalized += OnPenalized;
    }

    private void OnDisable()
    {
        if (_collisionRules == null) return;
        _collisionRules.Merged -= OnMerged;
        _collisionRules.Penalized -= OnPenalized;
    }

    private void Update()
    {
        if (State != GameState.Running) return;

        Elapsed += Time.deltaTime;
        CheckOverflow();
    }

    // Гра пішла у фон (мобільні, вкладка браузера) — ставимо на паузу
    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused) Pause();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) Pause();
    }

    public void StartLevel(int number)
    {
        LevelData level = _levels.GetLevel(number);
        if (level == null) return;

        LevelNumber = number;
        Level = level;
        Score = _config.StartScore;
        Elapsed = 0f;
        Stats.Reset();

        _registry.DestroyAll();
        _collisionRules.SetLevel(level);
        _spawner.StartLevel(level);
        LevelStarted?.Invoke();
        SetState(GameState.Running);
    }

    public void RestartLevel()
    {
        StartLevel(LevelNumber);
    }

    public void StartNextLevel()
    {
        if (!IsLastLevel) StartLevel(LevelNumber + 1);
    }

    public void Pause()
    {
        if (State == GameState.Running) SetState(GameState.Paused);
    }

    public void Resume()
    {
        if (State == GameState.Paused) SetState(GameState.Running);
    }

    public void TogglePause()
    {
        if (State == GameState.Running) Pause();
        else Resume();
    }

    // Вихід до вибору рівня: поточну гру скасовуємо
    public void StopLevel()
    {
        _registry.DestroyAll();
        SetState(GameState.Idle);
    }

    // Поза грою фізика, спавн і таймер стоять, а керування вимкнене
    private void SetState(GameState state)
    {
        State = state;
        bool isRunning = state == GameState.Running;
        Time.timeScale = isRunning ? 1f : 0f;
        _drag.enabled = isRunning;
        if (state != GameState.Running && state != GameState.Paused) _spawner.Stop();
        if (state == GameState.Won) UnlockLevel(LevelNumber + 1);
        // Рекорд поки не показується (як у прототипі), але зберігається
        if (state == GameState.Won || state == GameState.Lost) SaveData.SaveBestScore(Stats.Earned);

        StateChanged?.Invoke(state);
    }

    private void UnlockLevel(int number)
    {
        int unlocked = Mathf.Max(UnlockedLevel, Mathf.Min(number, _levels.Count + 1));
        if (unlocked == UnlockedLevel) return;

        UnlockedLevel = unlocked;
        SaveData.SaveUnlockedLevel(unlocked);
    }

    private void OnMerged(ShapeBody group)
    {
        if (State != GameState.Running) return;

        Stats.AddMerge(group.Size);
        bool isCollected = IsAvailableSum(group.Sum);
        if (isCollected) Collect(group);
        GroupMerged?.Invoke(group, isCollected);
    }

    private bool IsAvailableSum(int sum)
    {
        foreach (int available in Level.AvailableSums)
        {
            if (available == sum) return true;
        }

        return false;
    }

    // Сума групи є серед дозволених — група зникає, сума йде в очки
    private void Collect(ShapeBody group)
    {
        if (group.Motion.IsHeld) _drag.CancelDrag();

        int sum = group.Sum;
        Vector3 position = group.transform.position;
        group.StartClearing(_config.ClearDuration);
        Stats.AddCollected();
        AddScore(sum, position);
    }

    private void AddScore(int amount, Vector3 position)
    {
        Score += amount;
        Stats.AddEarned(amount);
        // Спершу стан, щоб підписники вже знали, чи рівень пройдено
        if (Score >= Level.Target) SetState(GameState.Won);
        ScoreChanged?.Invoke(amount, position);
    }

    // Програш при 0 і менше; перевіряємо лише при штрафі, бо рівень починається з 0
    private void OnPenalized(int amount, Vector3 position)
    {
        if (State != GameState.Running) return;

        Stats.AddCollision();
        Score -= amount;
        if (Score <= 0) SetState(GameState.Lost);
        ScoreChanged?.Invoke(-amount, position);
    }

    private void CheckOverflow()
    {
        if (_registry.CountElements() >= _config.MaxElements) SetState(GameState.Lost);
    }
}
