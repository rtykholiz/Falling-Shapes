using System;
using System.Collections.Generic;
using UnityEngine;

// Параметри одного рівня (елемент LEVELS з прототипу)
[Serializable]
public class LevelData
{
    [Tooltip("Номер рівня, який бачить гравець")]
    [SerializeField, Min(1)] private int _difficulty = 1;

    [Tooltip("Скільки очок треба набрати, щоб пройти рівень")]
    [SerializeField, Min(0)] private int _target = 20;

    [Tooltip("Ознаки, які мають усі збігтися, щоб фігури з'єдналися")]
    [SerializeField] private MatchAttributes _matchRule = MatchAttributes.Color | MatchAttributes.Shape;

    [Tooltip("Форми, що випадково падають")]
    [SerializeField] private ShapeKind[] _shapes = { ShapeKind.Sphere };

    [Tooltip("Кольори, випадково для будь-якої форми")]
    [SerializeField] private ShapeColor[] _colors = { ShapeColor.Blue };

    [Tooltip("Числа, одне з яких випадково з'являється на фігурі")]
    [SerializeField] private int[] _numbers = { 1, 2, 3 };

    [Tooltip("Випадкова швидкість падіння фігури (1 = FallSpeedUnit з GameConfig)")]
    [SerializeField] private float[] _fallSpeeds = { 2f };

    [Tooltip("Випадкова сила відштовхування фігури (1 = ReboundUnit з GameConfig)")]
    [SerializeField] private float[] _reboundForces = { 2f };

    [Tooltip("Суми, які приймаються: група з такою сумою чисел зникає й додає її до очок")]
    [SerializeField] private int[] _availableSums = { 4, 5, 6 };

    [Tooltip("Секунд між появою фігур")]
    [SerializeField, Min(0.05f)] private float _spawnInterval = 1.5f;

    [Tooltip("На скільки швидше падає група за кожну додану фігуру (0.1 = +10%)")]
    [SerializeField, Min(0f)] private float _groupSpeedPerPart = 0.1f;

    [Tooltip("Чи можуть фігури обертатися")]
    [SerializeField] private bool _allowRotation;

    [Tooltip("Чи є на рівні кнопка-«бомба»")]
    [SerializeField] private bool _hasSkill = true;

    [SerializeField] private SkillSettings _skill = new SkillSettings();

    public int Difficulty => _difficulty;
    public int Target => _target;
    public MatchAttributes MatchRule => _matchRule;
    public IReadOnlyList<ShapeKind> Shapes => _shapes;
    public IReadOnlyList<ShapeColor> Colors => _colors;
    public IReadOnlyList<int> Numbers => _numbers;
    public IReadOnlyList<float> FallSpeeds => _fallSpeeds;
    public IReadOnlyList<float> ReboundForces => _reboundForces;
    public IReadOnlyList<int> AvailableSums => _availableSums;
    public float SpawnInterval => _spawnInterval;
    public float GroupSpeedPerPart => _groupSpeedPerPart;
    public bool AllowRotation => _allowRotation;
    public bool HasSkill => _hasSkill;
    public SkillSettings Skill => _skill;

    // Зі спавну береться випадковий елемент кожного списку, тому порожній список зламає рівень
    public string FindEmptyList()
    {
        if (IsEmpty(_shapes)) return "Shapes";
        if (IsEmpty(_colors)) return "Colors";
        if (IsEmpty(_numbers)) return "Numbers";
        if (IsEmpty(_fallSpeeds)) return "Fall Speeds";
        if (IsEmpty(_reboundForces)) return "Rebound Forces";
        if (IsEmpty(_availableSums)) return "Available Sums";
        return null;
    }

    private static bool IsEmpty<T>(T[] list)
    {
        return list == null || list.Length == 0;
    }
}
