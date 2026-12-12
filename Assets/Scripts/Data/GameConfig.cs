using System.Collections.Generic;
using UnityEngine;

// Глобальні налаштування гри (CONFIG з прототипу): баланс змінюється тут, без правок у коді.
// Значення в px — як у прототипі; в одиниці Unity їх переводить ігрове поле.
[CreateAssetMenu(fileName = "GameConfig", menuName = "Falling Shapes/Game Config")]
public class GameConfig : ScriptableObject
{
    [Header("Очки")]
    [Tooltip("Очки на початку рівня")]
    [SerializeField] private int _startScore = 0;

    [Header("Поле")]
    [Tooltip("Стільки фігур на полі — гру завершено (фігура в групі рахується окремо)")]
    [SerializeField, Min(1)] private int _maxElements = 55;
    [Tooltip("Висота поля в px прототипу: через неї px з налаштувань переводяться в одиниці Unity")]
    [SerializeField, Min(1f)] private float _referenceFieldHeight = 800f;

    [Header("Кольори")]
    [SerializeField] private List<ColorEntry> _colors = new List<ColorEntry>
    {
        Entry(ShapeColor.Red, 0xF43F5E, 0xFDA4AF),
        Entry(ShapeColor.Blue, 0x3B82F6, 0x93C5FD),
        Entry(ShapeColor.Green, 0x22C55E, 0x86EFAC),
        Entry(ShapeColor.Yellow, 0xF59E0B, 0xFDE68A),
        Entry(ShapeColor.Purple, 0xA855F7, 0xD8B4FE),
        Entry(ShapeColor.Orange, 0xF97316, 0xFDBA74),
        Entry(ShapeColor.Cyan, 0x06B6D4, 0x67E8F9),
        Entry(ShapeColor.Pink, 0xEC4899, 0xF9A8D4),
    };

    [Header("Одиниці рівнів")]
    [Tooltip("fallSpeed рівня: 1 = така частка висоти поля за секунду")]
    [SerializeField, Min(0f)] private float _fallSpeedUnit = 0.05f;
    [Tooltip("reboundForce рівня: 1 = стільки px/с поштовху")]
    [SerializeField, Min(0f)] private float _reboundUnit = 100f;

    [Header("Розмір фігур")]
    [Tooltip("Радіус відносно ширини поля")]
    [SerializeField, Min(0f)] private float _radiusRatio = 0.032f;
    [Tooltip("px — щоб на телефоні було зручно влучити пальцем")]
    [SerializeField, Min(0f)] private float _radiusMin = 18f;
    [SerializeField, Min(0f)] private float _radiusMax = 28f;
    [Tooltip("Випадкова різниця розміру: 0.15 = ±15%")]
    [SerializeField, Range(0f, 1f)] private float _radiusJitter = 0.15f;
    [Tooltip("На мобільних фігури більші в стільки разів")]
    [SerializeField, Min(1f)] private float _mobileSizeBoost = 1.15f;

    [Header("Фізика (px)")]
    [Tooltip("px/с²")]
    [SerializeField, Min(0f)] private float _gravity = 1400f;
    [Tooltip("Макс. швидкість кинутої фігури (вниз — не швидше за рівень)")]
    [SerializeField, Min(0f)] private float _maxThrowSpeed = 1800f;
    [Tooltip("Макс. швидкість фігури, яку тягнуть")]
    [SerializeField, Min(0f)] private float _maxDragSpeed = 2500f;
    [Tooltip("Гальмування по горизонталі в повітрі")]
    [SerializeField, Min(0f)] private float _airDrag = 1.2f;
    [Tooltip("Пружність зіткнень фігур")]
    [SerializeField, Range(0f, 1f)] private float _restitution = 0.2f;
    [Tooltip("Пружність стін")]
    [SerializeField, Range(0f, 1f)] private float _wallBounce = 0.3f;
    [Tooltip("Тертя об підлогу")]
    [SerializeField, Min(0f)] private float _floorFriction = 6f;

    [Header("Відштовхування різних фігур")]
    [Tooltip("Множник сили, якщо гравець не причетний")]
    [SerializeField, Range(0f, 1f)] private float _passiveRepelFactor = 0.5f;
    [Tooltip("Мін. швидкість удару (px/с) для відштовхування, якщо гравець не причетний")]
    [SerializeField, Min(0f)] private float _penaltyMinImpact = 90f;
    [Tooltip("с — та сама пара не штрафується частіше")]
    [SerializeField, Min(0f)] private float _pairCooldown = 0.8f;
    [Tooltip("с — скільки кинута фігура вважається «кинутою гравцем»")]
    [SerializeField, Min(0f)] private float _thrownWindow = 1f;

    [Header("Керування")]
    [Tooltip("px — запас навколо фігури для захоплення пальцем")]
    [SerializeField, Min(0f)] private float _touchPadding = 8f;
    [Tooltip("Яку частку швидкості пальця отримує відпущена фігура")]
    [SerializeField, Range(0f, 1f)] private float _throwFactor = 0.9f;

    [Header("Ефекти")]
    [Tooltip("с — анімація зникнення групи")]
    [SerializeField, Min(0f)] private float _clearDuration = 0.35f;
    [Tooltip("с — спливаючий текст очок")]
    [SerializeField, Min(0f)] private float _popupDuration = 0.9f;

    [Header("Вибух бомби")]
    [Tooltip("Частинок з однієї фігури (менше, якщо фігур багато)")]
    [SerializeField, Min(1)] private int _explosionPerPart = 10;
    [Tooltip("Максимум частинок одночасно на ПК")]
    [SerializeField, Min(1)] private int _explosionMax = 500;
    [Tooltip("Максимум частинок одночасно на мобільних")]
    [SerializeField, Min(1)] private int _explosionMaxMobile = 250;
    [Tooltip("Розмір частинки відносно радіуса фігури")]
    [SerializeField, Min(0f)] private float _explosionSize = 0.28f;
    [Tooltip("px/с — початкова швидкість")]
    [SerializeField, Min(0f)] private float _explosionSpeedMin = 120f;
    [SerializeField, Min(0f)] private float _explosionSpeedMax = 820f;
    [Tooltip("px/с — додатковий поштовх угору")]
    [SerializeField] private float _explosionLift = 80f;
    [Tooltip("px/с² — частинки падають униз")]
    [SerializeField, Min(0f)] private float _explosionGravity = 700f;
    [Tooltip("Опір повітря частинок")]
    [SerializeField, Min(0f)] private float _explosionDrag = 2.2f;
    [Tooltip("с — скільки живе частинка")]
    [SerializeField, Min(0f)] private float _explosionLifeMin = 0.45f;
    [SerializeField, Min(0f)] private float _explosionLifeMax = 0.85f;

    [Header("Звук")]
    [Tooltip("Гучність за замовчуванням: 0 — вимкнено, 10 — максимум")]
    [SerializeField, Range(0, 10)] private int _defaultVolume = 10;

    public int StartScore => _startScore;
    public int MaxElements => _maxElements;
    public float ReferenceFieldHeight => _referenceFieldHeight;

    public float FallSpeedUnit => _fallSpeedUnit;
    public float ReboundUnit => _reboundUnit;

    public float RadiusRatio => _radiusRatio;
    public float RadiusMin => _radiusMin;
    public float RadiusMax => _radiusMax;
    public float RadiusJitter => _radiusJitter;
    public float MobileSizeBoost => _mobileSizeBoost;

    public float Gravity => _gravity;
    public float MaxThrowSpeed => _maxThrowSpeed;
    public float MaxDragSpeed => _maxDragSpeed;
    public float AirDrag => _airDrag;
    public float Restitution => _restitution;
    public float WallBounce => _wallBounce;
    public float FloorFriction => _floorFriction;

    public float PassiveRepelFactor => _passiveRepelFactor;
    public float PenaltyMinImpact => _penaltyMinImpact;
    public float PairCooldown => _pairCooldown;
    public float ThrownWindow => _thrownWindow;

    public float TouchPadding => _touchPadding;
    public float ThrowFactor => _throwFactor;

    public float ClearDuration => _clearDuration;
    public float PopupDuration => _popupDuration;

    public int ExplosionPerPart => _explosionPerPart;
    public int ExplosionMax => _explosionMax;
    public int ExplosionMaxMobile => _explosionMaxMobile;
    public float ExplosionSize => _explosionSize;
    public float ExplosionSpeedMin => _explosionSpeedMin;
    public float ExplosionSpeedMax => _explosionSpeedMax;
    public float ExplosionLift => _explosionLift;
    public float ExplosionGravity => _explosionGravity;
    public float ExplosionDrag => _explosionDrag;
    public float ExplosionLifeMin => _explosionLifeMin;
    public float ExplosionLifeMax => _explosionLifeMax;

    public int DefaultVolume => _defaultVolume;

    // Dictionary інспектор не показує, тому шукаємо в списку
    public bool TryGetColor(ShapeColor id, out ColorEntry entry)
    {
        foreach (ColorEntry color in _colors)
        {
            if (color.Id != id) continue;
            entry = color;
            return true;
        }

        entry = null;
        return false;
    }

    private static ColorEntry Entry(ShapeColor id, uint fill, uint light)
    {
        return new ColorEntry(id, FromHex(fill), FromHex(light));
    }

    private static Color FromHex(uint rgb)
    {
        return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
