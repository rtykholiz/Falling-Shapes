using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;

// Спливаючі «+N» / «−N» над місцем, де змінилися очки: піднімаються й тьмяніють
public class ScorePopups : MonoBehaviour
{
    // px/с, як у прототипі
    private const float RiseSpeedPx = 40f;

    private struct Popup
    {
        public TextMeshPro Text;
        public float Life;
    }

    [SerializeField] private GameSession _session;
    [SerializeField] private PlayArea _playArea;
    [SerializeField] private GameConfig _config;

    [Tooltip("Префаб тексту: TextMeshPro (3D), не UI")]
    [SerializeField] private TextMeshPro _popupPrefab;

    [SerializeField] private Color _gainColor = new Color32(0x4A, 0xDE, 0x80, 0xFF);
    [SerializeField] private Color _lossColor = new Color32(0xF8, 0x71, 0x71, 0xFF);

    [Tooltip("Зсув по Z до камери, щоб текст був над фігурами")]
    [SerializeField] private float _depthOffset = -1f;

    private readonly List<Popup> _active = new List<Popup>();
    private ObjectPool<TextMeshPro> _pool;

    private void Awake()
    {
        if (_session == null) Debug.LogError($"{name}: не задано GameSession", this);
        if (_playArea == null) Debug.LogError($"{name}: не задано PlayArea", this);
        if (_config == null) Debug.LogError($"{name}: не задано GameConfig", this);
        if (_popupPrefab == null) Debug.LogError($"{name}: не задано префаб тексту", this);

        _pool = new ObjectPool<TextMeshPro>(CreatePopup, OnGetPopup, OnReleasePopup, OnDestroyPopup);
    }

    private void OnEnable()
    {
        if (_session == null) return;
        _session.ScoreChanged += Show;
        _session.LevelStarted += ReleaseAll;
    }

    private void OnDisable()
    {
        if (_session == null) return;
        _session.ScoreChanged -= Show;
        _session.LevelStarted -= ReleaseAll;
    }

    // Ігровий час: на паузі й після кінця рівня текст завмирає, як у прототипі
    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || _active.Count == 0) return;

        Vector3 rise = Vector3.up * (_playArea.PxToUnits(RiseSpeedPx) * dt);
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Popup popup = _active[i];
            popup.Life -= dt;
            if (popup.Life <= 0f)
            {
                _pool.Release(popup.Text);
                _active.RemoveAt(i);
                continue;
            }

            popup.Text.transform.position += rise;
            popup.Text.alpha = popup.Life / _config.PopupDuration;
            _active[i] = popup;
        }
    }

    private void Show(int delta, Vector3 position)
    {
        if (_popupPrefab == null || _config.PopupDuration <= 0f || delta == 0) return;

        TextMeshPro text = _pool.Get();
        text.text = delta > 0 ? $"+{delta}" : $"−{-delta}";
        text.color = delta > 0 ? _gainColor : _lossColor;
        text.transform.position = new Vector3(position.x, position.y, _depthOffset);
        _active.Add(new Popup { Text = text, Life = _config.PopupDuration });
    }

    private void ReleaseAll()
    {
        foreach (Popup popup in _active) _pool.Release(popup.Text);
        _active.Clear();
    }

    private TextMeshPro CreatePopup()
    {
        return Instantiate(_popupPrefab, transform);
    }

    private static void OnGetPopup(TextMeshPro text)
    {
        text.gameObject.SetActive(true);
    }

    private static void OnReleasePopup(TextMeshPro text)
    {
        text.gameObject.SetActive(false);
    }

    private static void OnDestroyPopup(TextMeshPro text)
    {
        Destroy(text.gameObject);
    }
}
