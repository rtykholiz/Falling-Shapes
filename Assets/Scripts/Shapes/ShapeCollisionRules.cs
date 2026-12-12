using System;
using System.Collections.Generic;
using UnityEngine;

// Правила дотику фігур (handleCollisions з прототипу): однакові з'єднуються в групу,
// різні відштовхуються, а якщо одну тримає гравець — знімаються очки
public class ShapeCollisionRules : MonoBehaviour
{
    // Як часто прибирати застарілі паузи між штрафами, с
    private const float CooldownCleanupInterval = 5f;
    private const float MinRepelDistance = 0.0001f;

    [SerializeField] private GameConfig _config;
    [SerializeField] private PlayArea _playArea;

    // Пара тіл → до якого часу її не штрафувати
    private readonly Dictionary<long, float> _pairCooldowns = new Dictionary<long, float>();
    private readonly List<long> _expiredPairs = new List<long>();

    private LevelData _level;
    private float _nextCleanupTime;

    // Тіла з'єдналися; група — тіло, яке тримав гравець
    public event Action<ShapeBody> Merged;

    // Штраф: число на зачепленій фігурі й де його показати
    public event Action<int, Vector3> Penalized;

    private void Awake()
    {
        if (_config == null) Debug.LogError($"{name}: не задано GameConfig", this);
        if (_playArea == null) Debug.LogError($"{name}: не задано PlayArea", this);
    }

    private void Update()
    {
        if (Time.time < _nextCleanupTime) return;

        _nextCleanupTime = Time.time + CooldownCleanupInterval;
        RemoveExpiredCooldowns();
    }

    public void SetLevel(LevelData level)
    {
        _level = level;
        _pairCooldowns.Clear();
    }

    // Поле очищено (бомба): старі паузи між штрафами вже не потрібні
    public void ClearCooldowns()
    {
        _pairCooldowns.Clear();
    }

    public void HandleContact(ShapeBody a, Shape partA, ShapeBody b, Shape partB, float impact, bool isNew)
    {
        if (_level == null || _config == null || partA == null || partB == null) return;
        if (a.IsMerged || b.IsMerged || a.IsClearing || b.IsClearing) return;

        if (Matches(partA, partB))
        {
            // Зливаються лише тоді, коли одне з тіл тримає гравець
            if (a.Motion.IsHeld || b.Motion.IsHeld) Merge(a, partA, b, partB);
            return;
        }

        if (isNew) HandleDifferentContact(a, partA, b, partB, impact);
    }

    // Порівнюємо лише фігури, що торкнулися: у групі всі фігури однакові за ознаками правила
    private bool Matches(Shape a, Shape b)
    {
        MatchAttributes rule = _level.MatchRule;
        if ((rule & MatchAttributes.Color) != 0 && a.Color != b.Color) return false;
        if ((rule & MatchAttributes.Shape) != 0 && a.Kind != b.Kind) return false;
        if ((rule & MatchAttributes.Number) != 0 && a.Number != b.Number) return false;
        return true;
    }

    // Група — тіло, яке тримають: гравець і далі тягне його
    private void Merge(ShapeBody a, Shape partA, ShapeBody b, Shape partB)
    {
        bool isAHeld = a.Motion.IsHeld;
        ShapeBody held = isAHeld ? a : b;
        ShapeBody other = isAHeld ? b : a;
        Vector3 gap = GapBetween(isAHeld ? partA : partB, isAHeld ? partB : partA);
        held.Absorb(other, gap);
        Merged?.Invoke(held);
    }

    // Контакт у режимі Continuous Speculative приходить наперед, коли між фігурами ще є щілина.
    // Повертає зсув, що ставить приєднувану фігуру впритул; далекий контакт не чіпаємо, щоб фігура не стрибала
    private static Vector3 GapBetween(Shape heldPart, Shape otherPart)
    {
        if (heldPart.Collider == null || otherPart.Collider == null) return Vector3.zero;

        Vector3 onOther = otherPart.Collider.ClosestPoint(heldPart.transform.position);
        Vector3 onHeld = heldPart.Collider.ClosestPoint(onOther);
        Vector3 gap = onHeld - onOther;
        // Поле пласке (Z = 0): зсуваємо лише в його площині
        gap.z = 0f;
        return gap.magnitude <= otherPart.Radius ? gap : Vector3.zero;
    }

    private void HandleDifferentContact(ShapeBody a, Shape partA, ShapeBody b, Shape partB, float impact)
    {
        bool byPlayer = IsPlayerInvolved(a) || IsPlayerInvolved(b);
        if (!byPlayer && impact < _playArea.PxToUnits(_config.PenaltyMinImpact)) return;

        long key = PairKey(a, b);
        if (_pairCooldowns.TryGetValue(key, out float until) && until > Time.time) return;
        _pairCooldowns[key] = Time.time + _config.PairCooldown;

        Repel(a, partA, b, partB, byPlayer ? 1f : _config.PassiveRepelFactor);
        a.Motion.ClearThrown();
        b.Motion.ClearThrown();

        // Штраф — число на фігурі, яку зачепило утримуване тіло
        if (a.Motion.IsHeld) Penalize(partB);
        else if (b.Motion.IsHeld) Penalize(partA);
    }

    private static bool IsPlayerInvolved(ShapeBody body)
    {
        return body.Motion.IsHeld || body.Motion.IsThrown;
    }

    // Кожне тіло отримує поштовх із силою reboundForce іншого; утримуване не зсувається
    private void Repel(ShapeBody a, Shape partA, ShapeBody b, Shape partB, float factor)
    {
        Vector3 direction = partA.transform.position - partB.transform.position;
        direction.z = 0f;
        direction = direction.sqrMagnitude > MinRepelDistance ? direction.normalized : Vector3.up;

        Push(a, direction * ReboundSpeed(b) * factor);
        Push(b, -direction * ReboundSpeed(a) * factor);
    }

    private static void Push(ShapeBody body, Vector3 velocityChange)
    {
        if (body.Motion.IsHeld) return;
        body.Rigidbody.AddForce(velocityChange, ForceMode.VelocityChange);
    }

    private float ReboundSpeed(ShapeBody body)
    {
        return _playArea.PxToUnits(body.ReboundForce * _config.ReboundUnit);
    }

    private void Penalize(Shape touched)
    {
        Penalized?.Invoke(touched.Number, touched.transform.position);
    }

    private static long PairKey(ShapeBody a, ShapeBody b)
    {
        int min = Mathf.Min(a.Id, b.Id);
        int max = Mathf.Max(a.Id, b.Id);
        return ((long)min << 32) | (uint)max;
    }

    private void RemoveExpiredCooldowns()
    {
        _expiredPairs.Clear();
        foreach (KeyValuePair<long, float> pair in _pairCooldowns)
        {
            if (pair.Value < Time.time) _expiredPairs.Add(pair.Key);
        }

        foreach (long key in _expiredPairs) _pairCooldowns.Remove(key);
    }
}
