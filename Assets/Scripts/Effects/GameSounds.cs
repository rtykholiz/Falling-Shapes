using System.Collections.Generic;
using UnityEngine;

// Звуки гри на події рівня (playSound з прототипу); гучність 0–10
[RequireComponent(typeof(AudioSource))]
public class GameSounds : MonoBehaviour
{
    private const int MaxVolume = 10;

    [SerializeField] private GameSession _session;
    [SerializeField] private BombSkill _bomb;
    [SerializeField] private GameConfig _config;
    [SerializeField] private List<SoundEntry> _sounds = new List<SoundEntry>();

    private AudioSource _source;

    // 0 — звук вимкнено
    public int Volume { get; private set; } = MaxVolume;

    private void Awake()
    {
        _source = GetComponent<AudioSource>();
        if (_session == null) Debug.LogError($"{name}: не задано GameSession", this);
        if (_bomb == null) Debug.LogError($"{name}: не задано BombSkill", this);
        if (_config == null) Debug.LogError($"{name}: не задано GameConfig", this);

        int defaultVolume = _config != null ? _config.DefaultVolume : MaxVolume;
        Volume = Mathf.Clamp(SaveData.LoadVolume(defaultVolume), 0, MaxVolume);
    }

    private void OnEnable()
    {
        if (_session != null)
        {
            _session.StateChanged += OnStateChanged;
            _session.GroupMerged += OnGroupMerged;
            _session.ScoreChanged += OnScoreChanged;
        }

        if (_bomb != null) _bomb.Exploded += OnExploded;
    }

    private void OnDisable()
    {
        if (_session != null)
        {
            _session.StateChanged -= OnStateChanged;
            _session.GroupMerged -= OnGroupMerged;
            _session.ScoreChanged -= OnScoreChanged;
        }

        if (_bomb != null) _bomb.Exploded -= OnExploded;
    }

    public void SetVolume(int volume)
    {
        int clamped = Mathf.Clamp(volume, 0, MaxVolume);
        if (clamped == Volume) return;

        Volume = clamped;
        SaveData.SaveVolume(clamped);
    }

    public void Play(SoundId id)
    {
        if (Volume == 0) return;

        SoundEntry entry = FindSound(id);
        if (entry == null || entry.Clips.Count == 0) return;

        AudioClip clip = entry.Clips[Random.Range(0, entry.Clips.Count)];
        if (clip != null) _source.PlayOneShot(clip, (float)Volume / MaxVolume);
    }

    private SoundEntry FindSound(SoundId id)
    {
        foreach (SoundEntry entry in _sounds)
        {
            if (entry.Id == id) return entry;
        }

        return null;
    }

    private void OnStateChanged(GameState state)
    {
        if (state == GameState.Won) Play(SoundId.LevelComplete);
        else if (state == GameState.Lost) Play(SoundId.GameOver);
    }

    // Якщо група дала перемогу, грає лише звук перемоги
    private void OnGroupMerged(ShapeBody group, bool isCollected)
    {
        if (!isCollected) Play(SoundId.Positive);
        else if (_session.State != GameState.Won) Play(SoundId.PositiveLong);
    }

    // Якщо штраф дав програш, грає лише звук програшу
    private void OnScoreChanged(int delta, Vector3 position)
    {
        if (delta < 0 && _session.State != GameState.Lost) Play(SoundId.Negative);
    }

    private void OnExploded(IReadOnlyList<ShapeBody> bodies)
    {
        Play(SoundId.Explosion);
    }
}
