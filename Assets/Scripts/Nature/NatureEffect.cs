using System.Collections.Generic;
using UnityEngine;

// Живий фон: цикл доби (небо, що обертається й плавно змінюється, світло, колір хмар), хмари й погода.
// Повністю окремий від гри: не знає про ігрові класи, не має колайдерів, не чіпає Time.timeScale.
// Йде за реальним часом, тож живе й на паузі та в меню
public class NatureEffect : MonoBehaviour
{
    // Після згортання застосунку unscaledDeltaTime буває в хвилини — без обмеження фаза перескочила б
    private const float MaxDeltaTime = 0.1f;
    private const float FullCircle = 360f;

    private static readonly int TexAId = Shader.PropertyToID("_TexA");
    private static readonly int TexBId = Shader.PropertyToID("_TexB");
    private static readonly int BlendId = Shader.PropertyToID("_Blend");
    private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
    private static readonly int RotationId = Shader.PropertyToID("_Rotation");

    [SerializeField] private NatureSettings _settings;

    private IReadOnlyList<NaturePhase> _phases;
    private Camera _camera;
    private Light _sun;
    private Color _sunBaseColor;
    private float _sunBaseIntensity;
    private Material _sky;
    private CloudLayer _clouds;
    private WeatherCycle _weather;

    private int _phaseIndex;
    private int _nextIndex;
    private float _phaseTime;
    private float _rotation;

    private NaturePhase Phase => _phases[_phaseIndex];
    private NaturePhase NextPhase => _phases[_nextIndex];

    private void Awake()
    {
        if (!HasValidSettings())
        {
            enabled = false;
            return;
        }

        _phases = _settings.Phases;
        CacheSun();
        CreateSky();
        _clouds = new CloudLayer(_settings.Clouds, _camera, transform);
        _weather = new WeatherCycle(_settings.Weathers, _settings.WeatherTransition, transform);
        StartPhase(PickStartPhase());
    }

    private void OnDestroy()
    {
        if (_sky != null) Destroy(_sky);
    }

    private void Update()
    {
        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, MaxDeltaTime);
        AdvanceClock(deltaTime);

        float blend = GetBlend();
        _weather.Update(deltaTime, blend < 0.5f ? Phase.Period : NextPhase.Period);
        ApplySky(blend, deltaTime);
        ApplySun(blend);
        ApplyClouds(blend);
        _clouds.Update(deltaTime);
    }

    private bool HasValidSettings()
    {
        _camera = Camera.main;
        if (_camera == null) Debug.LogError($"{name}: у сцені немає Main Camera", this);
        if (_settings == null) Debug.LogError($"{name}: не задано NatureSettings", this);
        else if (_settings.SkyMaterial == null) Debug.LogError($"{name}: у NatureSettings не задано матеріал неба", this);
        else if (_settings.Phases.Count == 0) Debug.LogError($"{name}: у NatureSettings немає фаз доби", this);
        else if (!_settings.Clouds.HasSprites) Debug.LogWarning($"{name}: у NatureSettings немає PNG хмар — хмар не буде", this);

        return _camera != null && _settings != null && _settings.SkyMaterial != null && _settings.Phases.Count > 0;
    }

    // Сонце — з налаштувань освітлення, інакше перше спрямоване світло; без нього небо працює, а світло не змінюється
    private void CacheSun()
    {
        _sun = RenderSettings.sun;
        if (_sun == null)
        {
            foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type != LightType.Directional) continue;
                _sun = light;
                break;
            }
        }

        if (_sun == null) return;
        _sunBaseColor = _sun.color;
        _sunBaseIntensity = _sun.intensity;
    }

    // Копія матеріалу, щоб у редакторі не змінювався сам файл
    private void CreateSky()
    {
        _sky = new Material(_settings.SkyMaterial);
        RenderSettings.skybox = _sky;
        _camera.clearFlags = CameraClearFlags.Skybox;
    }

    private int PickStartPhase()
    {
        int start = _settings.StartPhase;
        return start >= 0 && start < _phases.Count ? start : Random.Range(0, _phases.Count);
    }

    private void StartPhase(int index)
    {
        _phaseIndex = index;
        _nextIndex = (index + 1) % _phases.Count;
        _phaseTime = 0f;
        _sky.SetTexture(TexAId, Phase.PickSky());
        _sky.SetTexture(TexBId, NextPhase.PickSky());
    }

    // Небо, у яке йшов перехід, стає поточним, а наступне обирається заново
    private void EnterNextPhase()
    {
        Texture reached = _sky.GetTexture(TexBId);
        _phaseIndex = _nextIndex;
        _nextIndex = (_phaseIndex + 1) % _phases.Count;
        _sky.SetTexture(TexAId, reached);
        _sky.SetTexture(TexBId, NextPhase.PickSky());
    }

    private void AdvanceClock(float deltaTime)
    {
        _phaseTime += deltaTime;
        while (_phaseTime >= Phase.Duration)
        {
            _phaseTime -= Phase.Duration;
            EnterNextPhase();
        }
    }

    // 0 — поточна фаза, 1 — наступна; перехід займає кінець фази
    private float GetBlend()
    {
        float transition = Mathf.Min(_settings.Transition, Phase.Duration);
        if (transition <= 0f) return 0f;

        float progress = (_phaseTime - (Phase.Duration - transition)) / transition;
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress));
    }

    private void ApplySky(float blend, float deltaTime)
    {
        _rotation = Mathf.Repeat(_rotation + _settings.RotationSpeed * deltaTime, FullCircle);
        _sky.SetFloat(RotationId, _rotation);
        _sky.SetFloat(BlendId, blend);
        _sky.SetFloat(ExposureId, Mathf.Lerp(Phase.Exposure, NextPhase.Exposure, blend));
    }

    private void ApplySun(float blend)
    {
        if (_sun == null) return;

        Color sunColor = Color.Lerp(Phase.SunColor, NextPhase.SunColor, blend);
        float colorWeight = Mathf.Lerp(Phase.SunColorWeight, NextPhase.SunColorWeight, blend);
        _sun.color = Color.Lerp(_sunBaseColor, sunColor, colorWeight);
        _sun.intensity = _sunBaseIntensity * Mathf.Lerp(Phase.SunIntensity, NextPhase.SunIntensity, blend);
    }

    private void ApplyClouds(float blend)
    {
        Color tint = Color.Lerp(Phase.CloudTint, NextPhase.CloudTint, blend);
        _clouds.SetTint(Color.Lerp(tint, Color.black, _weather.CloudDarken));
        _clouds.SetDensity(_weather.CloudDensity);
    }
}
