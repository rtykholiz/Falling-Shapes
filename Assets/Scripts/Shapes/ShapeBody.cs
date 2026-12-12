using System.Collections.Generic;
using UnityEngine;

// Тіло з однієї або кількох фігур, що рухаються як одне ціле (Body з прототипу).
// Група — це один Rigidbody, а фігури-частини лежать у ньому дочірніми об'єктами
[RequireComponent(typeof(Rigidbody), typeof(ShapeMotion))]
public class ShapeBody : MonoBehaviour
{
    // Група, що зникає, збільшується на 40%, як у прототипі
    private const float ClearScaleGrowth = 0.4f;

    private static int _nextId = 1;

    private readonly List<Shape> _parts = new List<Shape>();
    private Rigidbody _rigidbody;
    private ShapeMotion _motion;
    private ShapeRegistry _registry;
    private ShapeCollisionRules _rules;
    private float _clearDuration;
    private float _clearTime;

    // Номер тіла: з двох тіл дотик обробляє те, у якого номер менший
    public int Id { get; private set; }
    public IReadOnlyList<Shape> Parts => _parts;
    public int Size => _parts.Count;
    public float FallSpeed { get; private set; }
    public float ReboundForce { get; private set; }
    public Rigidbody Rigidbody => _rigidbody;
    public ShapeMotion Motion => _motion;

    // Тіло влилося в інше й чекає знищення
    public bool IsMerged { get; private set; }

    // Іде анімація зникнення: тіло вже не грає
    public bool IsClearing => _clearDuration > 0f;

    public int Sum
    {
        get
        {
            int sum = 0;
            foreach (Shape part in _parts) sum += part.Number;
            return sum;
        }
    }

    private void Awake()
    {
        Id = _nextId++;
        _rigidbody = GetComponent<Rigidbody>();
        _motion = GetComponent<ShapeMotion>();
        GetComponentsInChildren(_parts);
        if (_parts.Count == 0) Debug.LogError($"{name}: у тілі немає жодної Shape", this);
    }

    private void Update()
    {
        if (IsClearing) UpdateClearing();
    }

    private void OnDestroy()
    {
        if (_registry != null) _registry.Unregister(this);
    }

    private void OnCollisionEnter(Collision collision)
    {
        Report(collision, true);
    }

    private void OnCollisionStay(Collision collision)
    {
        Report(collision, false);
    }

    public void Init(ShapeRegistry registry, ShapeCollisionRules rules, float fallSpeed, float reboundForce)
    {
        _registry = registry;
        _rules = rules;
        FallSpeed = fallSpeed;
        ReboundForce = reboundForce;
        if (_registry != null) _registry.Register(this);
    }

    // Забирає фігури іншого тіла собі; порожнє тіло знищується.
    // offset — зсув фігур, що приєднуються, щоб між групою і ними не лишилось щілини
    public void Absorb(ShapeBody other, Vector3 offset)
    {
        foreach (Shape part in other._parts)
        {
            part.transform.SetParent(transform, true);
            part.transform.position += offset;
            _parts.Add(part);
        }

        other._parts.Clear();
        other.IsMerged = true;
        Destroy(other.gameObject);
        _motion.RefreshParts();
    }

    // Група зникає (зібрана сума або бомба): без фізики й дотиків, потім знищується
    public void StartClearing(float duration)
    {
        if (IsClearing) return;
        if (duration <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        _clearDuration = duration;
        _clearTime = 0f;
        _motion.enabled = false;
        _rigidbody.isKinematic = true;
        foreach (Shape part in _parts)
        {
            if (part.Collider != null) part.Collider.enabled = false;
        }
    }

    public Shape FindPart(Collider partCollider)
    {
        foreach (Shape part in _parts)
        {
            if (part.Collider == partCollider) return part;
        }

        return null;
    }

    private void UpdateClearing()
    {
        _clearTime += Time.deltaTime;
        float progress = Mathf.Clamp01(_clearTime / _clearDuration);
        transform.localScale = Vector3.one * (1f + ClearScaleGrowth * progress);
        if (progress >= 1f) Destroy(gameObject);
    }

    private void Report(Collision collision, bool isNew)
    {
        if (_rules == null || _registry == null || IsMerged || IsClearing || collision.rigidbody == null) return;
        if (!_registry.TryGetBody(collision.rigidbody, out ShapeBody other)) return;
        if (Id > other.Id) return;

        ContactPoint contact = collision.GetContact(0);
        Shape part = FindPart(contact.thisCollider);
        Shape otherPart = other.FindPart(contact.otherCollider);
        _rules.HandleContact(this, part, other, otherPart, collision.relativeVelocity.magnitude, isNew);
    }
}
