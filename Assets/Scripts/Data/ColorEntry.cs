using System;
using UnityEngine;

// Відтінки одного кольору: основний для фігури, світлий для відблиску й частинок
[Serializable]
public class ColorEntry
{
    [SerializeField] private ShapeColor _color;
    [SerializeField] private Color _fill = Color.white;
    [SerializeField] private Color _light = Color.white;

    public ShapeColor Id => _color;
    public Color Fill => _fill;
    public Color Light => _light;

    public ColorEntry(ShapeColor color, Color fill, Color light)
    {
        _color = color;
        _fill = fill;
        _light = light;
    }
}
