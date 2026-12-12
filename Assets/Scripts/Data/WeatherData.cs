using System;
using UnityEngine;

// Одна погода: як часто випадає, скільки триває, що робить з хмарами і які частинки показує
[Serializable]
public class WeatherData
{
    [SerializeField] private string _name = "Clear";

    [Tooltip("Що більше, то частіше випадає")]
    [SerializeField, Min(0f)] private float _weight = 1f;

    [Tooltip("Секунд триває (випадково між)")]
    [SerializeField, Min(1f)] private float _durationMin = 30f;
    [SerializeField, Min(1f)] private float _durationMax = 60f;

    [Tooltip("Частина хмар, що видно (від Count у хмарах)")]
    [SerializeField, Range(0f, 1f)] private float _cloudDensity = 0.5f;

    [Tooltip("Наскільки темніші хмари")]
    [SerializeField, Range(0f, 1f)] private float _cloudDarken;

    [Tooltip("Частинки погоди (дощ, світлячки); порожньо — без частинок. Зіткнення частинок вимикаються")]
    [SerializeField] private GameObject _effect;

    [Tooltip("Де стоять частинки: за полем (z > 0), щоб не закривати фігури")]
    [SerializeField] private Vector3 _effectPosition = new Vector3(0f, 10f, 8f);

    [SerializeField] private DayPeriod _allowedPeriods = DayPeriod.Day | DayPeriod.Twilight | DayPeriod.Night;

    public string Name => _name;
    public float Weight => _weight;
    public float CloudDensity => _cloudDensity;
    public float CloudDarken => _cloudDarken;
    public GameObject Effect => _effect;
    public Vector3 EffectPosition => _effectPosition;

    public bool Allows(DayPeriod period)
    {
        return (_allowedPeriods & period) != 0;
    }

    public float PickDuration()
    {
        return UnityEngine.Random.Range(_durationMin, Mathf.Max(_durationMin, _durationMax));
    }
}
