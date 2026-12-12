using TMPro;
using UnityEngine;

// Одна фігура-частина: модель, колайдер і число. Форма задається префабом,
// колір, число й розмір — спавнером. Рухає її ShapeBody, у якому вона лежить
public class Shape : MonoBehaviour
{
    [SerializeField] private ShapeKind _kind;

    [Tooltip("Радіус моделі при масштабі 1 (стандартна сфера/куб Unity — 0.5)")]
    [SerializeField, Min(0.01f)] private float _modelRadius = 0.5f;

    [SerializeField] private Renderer _renderer;
    [SerializeField] private TMP_Text _numberText;

    private Collider _collider;

    public ShapeKind Kind => _kind;
    public ShapeColor Color { get; private set; }
    public int Number { get; private set; }
    public float Radius { get; private set; }
    public Collider Collider => _collider;

    // Матеріал префаба — основа для матеріалів кожного кольору
    public Material SharedMaterial => _renderer != null ? _renderer.sharedMaterial : null;

    private void Awake()
    {
        _collider = GetComponent<Collider>();
        if (_collider == null) Debug.LogError($"{name}: немає колайдера на об'єкті з Shape", this);
        if (_renderer == null) Debug.LogError($"{name}: не задано Renderer", this);
        if (_numberText == null) Debug.LogError($"{name}: не задано текст числа", this);
    }

    // Число завжди рівне, навіть якщо фігура обертається
    private void LateUpdate()
    {
        if (_numberText != null) _numberText.transform.rotation = Quaternion.identity;
    }

    public void Init(ShapeColor color, Material material, int number, float radius)
    {
        Color = color;
        Number = number;
        Radius = radius;

        ApplyLook(material);
        ApplySize();
    }

    private void ApplyLook(Material material)
    {
        if (_renderer != null) _renderer.sharedMaterial = material;
        if (_numberText != null) _numberText.text = Number.ToString();
    }

    private void ApplySize()
    {
        transform.localScale = Vector3.one * (Radius / _modelRadius);
    }
}
