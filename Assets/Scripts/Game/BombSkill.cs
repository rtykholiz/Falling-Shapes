using System;
using System.Collections.Generic;
using UnityEngine;

// Кнопка-«бомба»: прибирає всі фігури з поля без очок і штрафів, потім перезаряджається
public class BombSkill : MonoBehaviour
{
    [SerializeField] private GameSession _session;
    [SerializeField] private ShapeRegistry _registry;
    [SerializeField] private ShapeCollisionRules _collisionRules;
    [SerializeField] private DragController _drag;
    [SerializeField] private GameConfig _config;

    private readonly List<ShapeBody> _targets = new List<ShapeBody>();

    // Чи є бомба на поточному рівні
    public bool IsAvailable => _session.Level != null && _session.Level.HasSkill;
    public float Cooldown => IsAvailable ? _session.Level.Skill.Cooldown : 0f;
    public float TimeLeft { get; private set; }

    // Одноразова бомба вже спрацювала на цьому рівні
    public bool IsUsed { get; private set; }

    public bool IsReady => IsAvailable && _session.State == GameState.Running && TimeLeft <= 0f && !IsUsed;

    // Бомба спрацювала; список — тіла, що зараз зникнуть (дійсний лише під час виклику)
    public event Action<IReadOnlyList<ShapeBody>> Exploded;

    private void Awake()
    {
        if (_session == null) Debug.LogError($"{name}: не задано GameSession", this);
        if (_registry == null) Debug.LogError($"{name}: не задано ShapeRegistry", this);
        if (_collisionRules == null) Debug.LogError($"{name}: не задано ShapeCollisionRules", this);
        if (_drag == null) Debug.LogError($"{name}: не задано DragController", this);
        if (_config == null) Debug.LogError($"{name}: не задано GameConfig", this);
    }

    private void OnEnable()
    {
        if (_session != null) _session.LevelStarted += ResetSkill;
    }

    private void OnDisable()
    {
        if (_session != null) _session.LevelStarted -= ResetSkill;
    }

    // Перезарядка йде за ігровим часом, тому на паузі стоїть
    private void Update()
    {
        if (_session.State != GameState.Running || TimeLeft <= 0f) return;
        TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
    }

    public void Use()
    {
        if (!IsReady) return;

        _drag.CancelDrag();
        _registry.CollectActive(_targets);
        Exploded?.Invoke(_targets);
        foreach (ShapeBody body in _targets) body.StartClearing(_config.ClearDuration);
        _targets.Clear();
        _collisionRules.ClearCooldowns();

        if (_session.Level.Skill.Reload) TimeLeft = Cooldown;
        else IsUsed = true;
    }

    // На початку рівня кнопка спершу заряджається (або готова одразу, якщо Start Ready)
    private void ResetSkill()
    {
        IsUsed = false;
        TimeLeft = IsAvailable && !_session.Level.Skill.StartReady ? Cooldown : 0f;
    }
}
