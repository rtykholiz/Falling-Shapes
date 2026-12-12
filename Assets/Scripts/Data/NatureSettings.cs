using System.Collections.Generic;
using UnityEngine;

// Налаштування фону: цикл доби, небо, хмари, погода. Гри не стосуються
[CreateAssetMenu(fileName = "NatureSettings", menuName = "Falling Shapes/Nature Settings")]
public class NatureSettings : ScriptableObject
{
    [Header("Небо")]
    [Tooltip("Матеріал з шейдером Skybox/CubemapBlend")]
    [SerializeField] private Material _skyMaterial;

    [Tooltip("Градусів за секунду: повільне обертання неба")]
    [SerializeField] private float _rotationSpeed = 1f;

    [Header("Доба")]
    [Tooltip("Секунд плавного переходу в наступну фазу (в кінці кожної фази)")]
    [SerializeField, Min(0f)] private float _transition = 10f;

    [Tooltip("З якої фази почати; -1 — випадкова")]
    [SerializeField, Min(-1)] private int _startPhase = -1;

    [SerializeField] private List<NaturePhase> _phases = new List<NaturePhase>();

    [Header("Хмари")]
    [SerializeField] private CloudSettings _clouds = new CloudSettings();

    [Header("Погода")]
    [Tooltip("Секунд плавної зміни хмар при зміні погоди")]
    [SerializeField, Min(0.1f)] private float _weatherTransition = 5f;

    [SerializeField] private List<WeatherData> _weathers = new List<WeatherData>();

    public Material SkyMaterial => _skyMaterial;
    public float RotationSpeed => _rotationSpeed;
    public float Transition => _transition;
    public int StartPhase => _startPhase;
    public IReadOnlyList<NaturePhase> Phases => _phases;
    public CloudSettings Clouds => _clouds;
    public float WeatherTransition => _weatherTransition;
    public IReadOnlyList<WeatherData> Weathers => _weathers;

    private void OnValidate()
    {
        for (int i = 0; i < _phases.Count; i++)
        {
            if (_phases[i] != null && !_phases[i].HasSkies)
                Debug.LogWarning($"{name}: у фазі {i} ({_phases[i].Name}) немає неба", this);
        }
    }
}
