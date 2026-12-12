using System;
using UnityEngine;

// Хмари з PNG, що пливуть за полем. Розміри й висота — частки екрана, щоб однаково виглядало на будь-якому екрані
[Serializable]
public class CloudSettings
{
    [Tooltip("PNG хмар (Texture Type: Sprite)")]
    [SerializeField] private Sprite[] _sprites;

    [Tooltip("Найбільше хмар одночасно; скільки з них видно — вирішує погода")]
    [SerializeField, Min(0)] private int _count = 8;

    [Tooltip("Швидкість у ширинах екрана за секунду")]
    [SerializeField] private Vector2 _speedRange = new Vector2(0.01f, 0.03f);

    [Tooltip("Ширина хмари — частка ширини екрана")]
    [SerializeField] private Vector2 _widthRange = new Vector2(0.25f, 0.5f);

    [Tooltip("Висота центру хмари: 0 — низ екрана, 1 — верх")]
    [SerializeField] private Vector2 _heightRange = new Vector2(0.55f, 0.95f);

    [SerializeField] private Vector2 _alphaRange = new Vector2(0.6f, 0.9f);

    [Tooltip("Відстань за полем (z); дальші пливуть повільніше")]
    [SerializeField] private Vector2 _depthRange = new Vector2(10f, 30f);

    [Tooltip("Вправо чи вліво")]
    [SerializeField] private bool _moveRight = true;

    public Sprite[] Sprites => _sprites;
    public int Count => _count;
    public Vector2 SpeedRange => _speedRange;
    public Vector2 WidthRange => _widthRange;
    public Vector2 HeightRange => _heightRange;
    public Vector2 AlphaRange => _alphaRange;
    public Vector2 DepthRange => _depthRange;
    public int Direction => _moveRight ? 1 : -1;
    public bool HasSprites => _sprites != null && _sprites.Length > 0;
}
