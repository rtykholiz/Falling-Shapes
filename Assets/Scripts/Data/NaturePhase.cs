using System;
using UnityEngine;

// Одна фаза доби: небо, світло й колір хмар
[Serializable]
public class NaturePhase
{
    // Світло на фігурах майже не змінюється, бо фігури збираються за кольором
    public const float MaxSunChange = 0.15f;

    [SerializeField] private string _name = "Day";
    [SerializeField] private DayPeriod _period = DayPeriod.Day;

    [Tooltip("Секунд триває фаза (разом з переходом у наступну)")]
    [SerializeField, Min(1f)] private float _duration = 60f;

    [Tooltip("Варіанти неба (Cubemap); на початку фази береться випадковий")]
    [SerializeField] private Cubemap[] _skies;

    [SerializeField, Range(0f, 8f)] private float _exposure = 1f;
    [SerializeField] private Color _cloudTint = Color.white;

    [Tooltip("Колір сонця, до якого зсувається світло сцени")]
    [SerializeField] private Color _sunColor = Color.white;

    [Tooltip("Наскільки світло зсувається до кольору сонця")]
    [SerializeField, Range(0f, MaxSunChange)] private float _sunColorWeight;

    [Tooltip("Яскравість сонця відносно початкової")]
    [SerializeField, Range(1f - MaxSunChange, 1f)] private float _sunIntensity = 1f;

    public string Name => _name;
    public DayPeriod Period => _period;
    public float Duration => _duration;
    public float Exposure => _exposure;
    public Color CloudTint => _cloudTint;
    public Color SunColor => _sunColor;
    public float SunColorWeight => _sunColorWeight;
    public float SunIntensity => _sunIntensity;
    public bool HasSkies => _skies != null && _skies.Length > 0;

    public Cubemap PickSky()
    {
        if (!HasSkies) return null;
        return _skies[UnityEngine.Random.Range(0, _skies.Length)];
    }
}
