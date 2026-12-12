using System.Collections.Generic;
using UnityEngine;

// Створює фігури над полем за параметрами рівня (spawnElement / randomTraits з прототипу)
public class ShapeSpawner : MonoBehaviour
{
    // Зазор над верхом поля, px прототипу
    private const float SpawnGapPx = 4f;

    [SerializeField] private PlayArea _playArea;
    [SerializeField] private GameConfig _config;
    [SerializeField] private ShapeCollisionRules _collisionRules;
    [SerializeField] private ShapeRegistry _registry;

    [Tooltip("Префаби тіл з однією фігурою, по одному на кожну форму")]
    [SerializeField] private List<ShapeBody> _prefabs = new List<ShapeBody>();

    // Префаб тіла і його фігура для кожної форми; збирається один раз в Awake
    private readonly Dictionary<ShapeKind, (ShapeBody body, Shape part)> _prefabsByKind =
        new Dictionary<ShapeKind, (ShapeBody body, Shape part)>();

    // Один матеріал на пару форма+колір, щоб фігури одного кольору малювались разом
    private readonly Dictionary<(ShapeKind, ShapeColor), Material> _materials =
        new Dictionary<(ShapeKind, ShapeColor), Material>();

    private LevelData _level;
    private PhysicsMaterial _physicsMaterial;
    private float _spawnTimer;
    private bool _isRunning;

    private void Awake()
    {
        if (_playArea == null) Debug.LogError($"{name}: не задано PlayArea", this);
        if (_config == null) Debug.LogError($"{name}: не задано GameConfig", this);
        if (_collisionRules == null) Debug.LogError($"{name}: не задано ShapeCollisionRules", this);
        if (_registry == null) Debug.LogError($"{name}: не задано ShapeRegistry", this);
        if (_prefabs.Count == 0) Debug.LogError($"{name}: список префабів порожній", this);

        CachePrefabs();
        if (_config != null) _physicsMaterial = PhysicsMaterialFactory.CreateBouncy("Shape", _config.Restitution);
    }

    private void Update()
    {
        if (!_isRunning) return;

        // Ігровий час: на паузі (timeScale = 0) спавн теж стоїть
        _spawnTimer -= Time.deltaTime;
        if (_spawnTimer > 0f) return;

        _spawnTimer = _level.SpawnInterval;
        SpawnShape();
    }

    private void OnDestroy()
    {
        foreach (Material material in _materials.Values) Destroy(material);
        _materials.Clear();
        if (_physicsMaterial != null) Destroy(_physicsMaterial);
    }

    public void StartLevel(LevelData level)
    {
        _level = level;
        _spawnTimer = 0f;
        _isRunning = CanSpawn(level);
    }

    public void Stop()
    {
        _isRunning = false;
    }

    private void CachePrefabs()
    {
        foreach (ShapeBody prefab in _prefabs)
        {
            if (prefab == null) continue;

            Shape part = prefab.GetComponentInChildren<Shape>();
            if (part == null)
            {
                Debug.LogError($"{name}: у префабі {prefab.name} немає Shape", this);
                continue;
            }

            _prefabsByKind[part.Kind] = (prefab, part);
        }
    }

    private bool CanSpawn(LevelData level)
    {
        if (level == null || _playArea == null || _config == null) return false;

        string emptyList = level.FindEmptyList();
        if (emptyList == null) return true;

        Debug.LogError($"{name}: у рівні {level.Difficulty} порожній список {emptyList}", this);
        return false;
    }

    private void SpawnShape()
    {
        ShapeKind kind = Pick(_level.Shapes);
        if (!_prefabsByKind.TryGetValue(kind, out (ShapeBody body, Shape part) prefab))
        {
            Debug.LogError($"{name}: немає префаба для форми {kind}", this);
            return;
        }

        ShapeColor color = Pick(_level.Colors);
        Material material = GetMaterial(prefab.part, color);
        if (material == null) return;

        float radius = RandomRadius();
        ShapeBody body = Instantiate(prefab.body, RandomSpawnPosition(radius), Quaternion.identity, transform);
        // Спершу фігура (розмір), потім тіло: маса рахується від розміру фігур
        body.Parts[0].Init(color, material, Pick(_level.Numbers), radius);
        body.Init(_registry, _collisionRules, Pick(_level.FallSpeeds), Pick(_level.ReboundForces));
        body.Motion.Init(_config, _playArea, _level, _physicsMaterial);
        body.Rigidbody.linearVelocity = Vector3.down * body.Motion.MaxFallSpeed;
    }

    private Material GetMaterial(Shape part, ShapeColor color)
    {
        if (_materials.TryGetValue((part.Kind, color), out Material cached)) return cached;

        if (part.SharedMaterial == null)
        {
            Debug.LogError($"{name}: у фігури {part.name} немає матеріалу", this);
            return null;
        }

        if (!_config.TryGetColor(color, out ColorEntry entry))
        {
            Debug.LogError($"{name}: колір {color} не задано в GameConfig", this);
            return null;
        }

        var material = new Material(part.SharedMaterial) { color = entry.Fill };
        _materials.Add((part.Kind, color), material);
        return material;
    }

    // Розмір відносно ширини поля з межами, як у прототипі; на мобільних трохи більший
    private float RandomRadius()
    {
        float basePx = Mathf.Clamp(_playArea.WidthPx * _config.RadiusRatio, _config.RadiusMin, _config.RadiusMax);
        if (Application.isMobilePlatform) basePx *= _config.MobileSizeBoost;

        float jitter = _config.RadiusJitter;
        return _playArea.PxToUnits(basePx * Random.Range(1f - jitter, 1f + jitter));
    }

    private Vector3 RandomSpawnPosition(float radius)
    {
        Rect field = _playArea.Bounds;
        float x = field.width > radius * 2f ? Random.Range(field.xMin + radius, field.xMax - radius) : field.center.x;
        float y = field.yMax + radius + _playArea.PxToUnits(SpawnGapPx);
        return new Vector3(x, y, 0f);
    }

    private static T Pick<T>(IReadOnlyList<T> list)
    {
        return list[Random.Range(0, list.Count)];
    }
}
