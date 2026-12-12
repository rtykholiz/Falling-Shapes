using System.Collections.Generic;
using UnityEngine;

// Вибух бомби: з кожної фігури розлітаються частинки її кольору (js/particles.js з прототипу).
// Один ParticleSystem на всі вибухи — частинки береться з його власного пулу
[RequireComponent(typeof(ParticleSystem))]
public class ExplosionEffect : MonoBehaviour
{
    // Мінімум частинок з фігури, навіть якщо фігур дуже багато
    private const int MinPerPart = 2;
    // Ліміт швидкості не потрібен — модуль увімкнено лише заради опору
    private const float NoSpeedLimit = 100000f;

    [SerializeField] private GameConfig _config;
    [SerializeField] private PlayArea _playArea;
    [SerializeField] private BombSkill _bomb;

    private ParticleSystem _particles;
    private ParticleSystem.EmitParams _emitParams;

    private void Awake()
    {
        _particles = GetComponent<ParticleSystem>();
        if (_config == null) Debug.LogError($"{name}: не задано GameConfig", this);
        if (_playArea == null) Debug.LogError($"{name}: не задано PlayArea", this);
        if (_bomb == null) Debug.LogError($"{name}: не задано BombSkill", this);

        if (_config != null) Configure();
    }

    private void OnEnable()
    {
        if (_bomb != null) _bomb.Exploded += Explode;
    }

    private void OnDisable()
    {
        if (_bomb != null) _bomb.Exploded -= Explode;
    }

    private void Configure()
    {
        ParticleSystem.MainModule main = _particles.main;
        main.maxParticles = Application.isMobilePlatform ? _config.ExplosionMaxMobile : _config.ExplosionMax;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;

        ParticleSystem.EmissionModule emission = _particles.emission;
        emission.enabled = false;

        ParticleSystem.LimitVelocityOverLifetimeModule limit = _particles.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = NoSpeedLimit;
        limit.drag = _config.ExplosionDrag;
    }

    private void Explode(IReadOnlyList<ShapeBody> bodies)
    {
        int partCount = CountParts(bodies);
        if (partCount == 0) return;

        UpdateGravity();
        int perPart = Mathf.Max(MinPerPart, Mathf.Min(_config.ExplosionPerPart, _particles.main.maxParticles / partCount));
        foreach (ShapeBody body in bodies)
        {
            foreach (Shape part in body.Parts) ExplodePart(part, perPart);
        }

        if (!_particles.isPlaying) _particles.Play();
    }

    private static int CountParts(IReadOnlyList<ShapeBody> bodies)
    {
        int count = 0;
        foreach (ShapeBody body in bodies) count += body.Size;
        return count;
    }

    // Гравітація частинок задана в px, а розмір поля залежить від екрана
    private void UpdateGravity()
    {
        float physicsGravity = Physics.gravity.magnitude;
        if (physicsGravity <= 0f) return;

        ParticleSystem.MainModule main = _particles.main;
        main.gravityModifier = _playArea.PxToUnits(_config.ExplosionGravity) / physicsGravity;
    }

    // Половина частинок основного кольору, половина — світлого
    private void ExplodePart(Shape part, int count)
    {
        if (!_config.TryGetColor(part.Color, out ColorEntry color)) return;

        Vector3 position = part.transform.position;
        float size = part.Radius * _config.ExplosionSize * 2f;
        int half = (count + 1) / 2;
        EmitBurst(position, half, color.Fill, size);
        EmitBurst(position, count - half, color.Light, size);
    }

    private void EmitBurst(Vector3 position, int count, Color color, float size)
    {
        float lift = _playArea.PxToUnits(_config.ExplosionLift);
        for (int i = 0; i < count; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float speed = _playArea.PxToUnits(Random.Range(_config.ExplosionSpeedMin, _config.ExplosionSpeedMax));

            _emitParams.position = position;
            _emitParams.velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + lift, 0f);
            _emitParams.startColor = color;
            _emitParams.startSize = size;
            _emitParams.startLifetime = Random.Range(_config.ExplosionLifeMin, _config.ExplosionLifeMax);
            _particles.Emit(_emitParams, 1);
        }
    }
}
