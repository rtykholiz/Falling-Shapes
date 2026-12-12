using System.Collections.Generic;
using UnityEngine;

// Випадкова зміна погоди за вагами; частинки кожної погоди створюються один раз і лише вмикаються/вимикаються.
// Густота й затемнення хмар змінюються плавно
public class WeatherCycle
{
    // Без погоди хмари видно всі й без затемнення
    private const float DefaultDensity = 1f;

    private readonly IReadOnlyList<WeatherData> _weathers;
    private readonly ParticleSystem[] _effects;
    private readonly float _transition;
    private int _current = -1;
    private float _timeLeft;

    public float CloudDensity { get; private set; } = DefaultDensity;
    public float CloudDarken { get; private set; }

    public WeatherCycle(IReadOnlyList<WeatherData> weathers, float transition, Transform parent)
    {
        _weathers = weathers;
        _transition = transition;
        _effects = new ParticleSystem[weathers.Count];
        for (int i = 0; i < weathers.Count; i++)
            _effects[i] = CreateEffect(weathers[i], parent);
    }

    public void Update(float deltaTime, DayPeriod period)
    {
        _timeLeft -= deltaTime;
        if (_current < 0 || _timeLeft <= 0f || !_weathers[_current].Allows(period)) Switch(period);

        BlendClouds(deltaTime);
    }

    private void Switch(DayPeriod period)
    {
        int next = PickWeather(period);
        if (next != _current)
        {
            StopEffect(_current);
            PlayEffect(next);
            _current = next;
        }

        _timeLeft = _current >= 0 ? _weathers[_current].PickDuration() : 0f;
    }

    private void BlendClouds(float deltaTime)
    {
        float targetDensity = _current >= 0 ? _weathers[_current].CloudDensity : DefaultDensity;
        float targetDarken = _current >= 0 ? _weathers[_current].CloudDarken : 0f;
        float step = deltaTime / _transition;
        CloudDensity = Mathf.MoveTowards(CloudDensity, targetDensity, step);
        CloudDarken = Mathf.MoveTowards(CloudDarken, targetDarken, step);
    }

    // Випадкова за вагою серед дозволених у цю частину доби; -1 — жодна не підходить
    private int PickWeather(DayPeriod period)
    {
        float total = 0f;
        for (int i = 0; i < _weathers.Count; i++)
        {
            if (_weathers[i].Allows(period)) total += _weathers[i].Weight;
        }

        if (total <= 0f) return -1;

        float roll = Random.Range(0f, total);
        int last = -1;
        for (int i = 0; i < _weathers.Count; i++)
        {
            if (!_weathers[i].Allows(period) || _weathers[i].Weight <= 0f) continue;

            last = i;
            roll -= _weathers[i].Weight;
            if (roll <= 0f) return i;
        }

        return last;
    }

    // Частинки йдуть за реальним часом (фон живе й на паузі) і не зіштовхуються з фігурами
    private static ParticleSystem CreateEffect(WeatherData weather, Transform parent)
    {
        if (weather.Effect == null) return null;

        GameObject effect = Object.Instantiate(weather.Effect, parent);
        effect.transform.position = weather.EffectPosition;
        ParticleSystem[] systems = effect.GetComponentsInChildren<ParticleSystem>();
        if (systems.Length == 0)
        {
            Debug.LogWarning($"Погода {weather.Name}: у префабі {weather.Effect.name} немає ParticleSystem");
            Object.Destroy(effect);
            return null;
        }

        foreach (ParticleSystem system in systems) MakeHarmless(system);
        systems[0].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        return systems[0];
    }

    private static void MakeHarmless(ParticleSystem system)
    {
        ParticleSystem.MainModule main = system.main;
        main.useUnscaledTime = true;
        main.playOnAwake = false;
        // Частинки вмикаються знову при поверненні погоди, тож знищувати їх не можна
        main.stopAction = ParticleSystemStopAction.None;
        ParticleSystem.CollisionModule collision = system.collision;
        collision.enabled = false;
        ParticleSystem.TriggerModule trigger = system.trigger;
        trigger.enabled = false;
    }

    private void PlayEffect(int index)
    {
        if (index >= 0 && _effects[index] != null) _effects[index].Play(true);
    }

    // Нові частинки не з'являються, наявні догорають — без різкого зникнення
    private void StopEffect(int index)
    {
        if (index >= 0 && _effects[index] != null) _effects[index].Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}
