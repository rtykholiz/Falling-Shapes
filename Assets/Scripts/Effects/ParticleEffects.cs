using System.Collections.Generic;
using UnityEngine;

// Готові префаби частинок на події гри: на кожну подію — випадковий з її масиву.
// Копія сама знищується, коли частинки догорять
public class ParticleEffects : MonoBehaviour
{
    [SerializeField] private GameSession _session;
    [SerializeField] private BombSkill _bomb;
    [SerializeField] private PlayArea _playArea;

    [Header("Префаби (випадковий з масиву)")]
    [Tooltip("Фігури з'єдналися в групу")]
    [SerializeField] private GameObject[] _mergeEffects;
    [Tooltip("Фігури не підходять: штраф")]
    [SerializeField] private GameObject[] _mismatchEffects;
    [Tooltip("Рівень пройдено; грають і на зупиненій грі")]
    [SerializeField] private GameObject[] _winEffects;
    [Tooltip("Бомба: на кожну фігуру поля")]
    [SerializeField] private GameObject[] _bombEffects;

    [Header("Вигляд")]
    [Tooltip("Множник розміру префабів під масштаб поля")]
    [SerializeField, Min(0.01f)] private float _scale = 1f;
    [Tooltip("Наскільки ближче до камери за фігури, щоб частинки не ховалися в них")]
    [SerializeField, Min(0f)] private float _towardCamera = 1f;
    [Tooltip("Запасне знищення, с: якщо в префабі зациклені частинки")]
    [SerializeField, Min(0.1f)] private float _maxLifetime = 5f;

    private void Awake()
    {
        if (_session == null) Debug.LogError($"{name}: не задано GameSession", this);
        if (_bomb == null) Debug.LogError($"{name}: не задано BombSkill", this);
        if (_playArea == null) Debug.LogError($"{name}: не задано PlayArea", this);
    }

    private void OnEnable()
    {
        if (_session != null)
        {
            _session.GroupMerged += OnGroupMerged;
            _session.ScoreChanged += OnScoreChanged;
            _session.StateChanged += OnStateChanged;
        }

        if (_bomb != null) _bomb.Exploded += OnExploded;
    }

    private void OnDisable()
    {
        if (_session != null)
        {
            _session.GroupMerged -= OnGroupMerged;
            _session.ScoreChanged -= OnScoreChanged;
            _session.StateChanged -= OnStateChanged;
        }

        if (_bomb != null) _bomb.Exploded -= OnExploded;
    }

    public void PlayMerge(Vector3 position)
    {
        Spawn(_mergeEffects, position, false);
    }

    public void PlayMismatch(Vector3 position)
    {
        Spawn(_mismatchEffects, position, false);
    }

    // Після перемоги Time.timeScale = 0, тому частинки йдуть за реальним часом
    public void PlayWin(Vector3 position)
    {
        Spawn(_winEffects, position, true);
    }

    public void PlayBomb(Vector3 position)
    {
        Spawn(_bombEffects, position, false);
    }

    private void OnGroupMerged(ShapeBody group, bool isCollected)
    {
        PlayMerge(group.transform.position);
    }

    // Мінус — штраф за дотик до фігури, що не підходить
    private void OnScoreChanged(int delta, Vector3 position)
    {
        if (delta < 0) PlayMismatch(position);
    }

    private void OnStateChanged(GameState state)
    {
        if (state == GameState.Won && _playArea != null) PlayWin(_playArea.Bounds.center);
    }

    private void OnExploded(IReadOnlyList<ShapeBody> bodies)
    {
        foreach (ShapeBody body in bodies) PlayBomb(body.transform.position);
    }

    private void Spawn(GameObject[] prefabs, Vector3 position, bool unscaledTime)
    {
        GameObject prefab = PickRandom(prefabs);
        if (prefab == null) return;

        position.z -= _towardCamera;
        GameObject effect = Instantiate(prefab, position, prefab.transform.rotation);
        effect.transform.localScale = prefab.transform.localScale * _scale;
        SetupParticles(effect, unscaledTime);
    }

    private static GameObject PickRandom(GameObject[] prefabs)
    {
        if (prefabs == null || prefabs.Length == 0) return null;
        return prefabs[Random.Range(0, prefabs.Length)];
    }

    // Головна система сама знищує копію після останньої частинки; таймер — запас на зациклені префаби
    private void SetupParticles(GameObject effect, bool unscaledTime)
    {
        ParticleSystem[] systems = effect.GetComponentsInChildren<ParticleSystem>();
        if (systems.Length == 0)
        {
            Debug.LogWarning($"{name}: у префабі {effect.name} немає ParticleSystem", this);
            Destroy(effect);
            return;
        }

        foreach (ParticleSystem system in systems)
        {
            ParticleSystem.MainModule main = system.main;
            main.useUnscaledTime = unscaledTime;
            // Інакше _scale змінить лише форму випуску, а не розмір частинок
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        }

        ParticleSystem.MainModule rootMain = systems[0].main;
        rootMain.stopAction = ParticleSystemStopAction.Destroy;
        systems[0].Play(true);

        // На зупиненій грі цей таймер стоїть і спрацює після продовження
        Destroy(effect, _maxLifetime);
    }
}
