using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Вікно налаштувань звуку: повзунок гучності 0–10 і число поруч (renderVolume з прототипу)
public class SettingsView : MonoBehaviour
{
    [SerializeField] private GameSounds _sounds;
    [SerializeField] private Slider _volumeSlider;
    [SerializeField] private TMP_Text _volumeText;

    private void Awake()
    {
        if (_sounds == null || _volumeSlider == null || _volumeText == null)
        {
            Debug.LogError($"{name}: не задано GameSounds, повзунок або текст гучності", this);
            return;
        }

        _volumeSlider.wholeNumbers = true;
        _volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
    }

    private void OnDestroy()
    {
        if (_volumeSlider != null) _volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
    }

    // Гучність могла змінитись поза вікном (збереження, крок 10)
    private void OnEnable()
    {
        if (_sounds == null || _volumeSlider == null) return;

        _volumeSlider.SetValueWithoutNotify(_sounds.Volume);
        ShowVolume(_sounds.Volume);
    }

    private void OnVolumeChanged(float value)
    {
        int volume = Mathf.RoundToInt(value);
        _sounds.SetVolume(volume);
        ShowVolume(volume);
    }

    private void ShowVolume(int volume)
    {
        _volumeText.text = volume.ToString();
    }
}
