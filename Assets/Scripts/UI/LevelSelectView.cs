using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Сітка кнопок рівнів, що переноситься на нові ряди за шириною вікна (renderLevelGrid з прототипу)
public class LevelSelectView : MonoBehaviour
{
    [SerializeField] private LevelDatabase _levels;
    [SerializeField] private GridLayoutGroup _grid;
    [SerializeField] private LevelButtonView _template;
    [Tooltip("Найменший розмір кнопки: у ряд стає стільки кнопок, скільки влазить, і вони розтягуються на всю ширину")]
    [SerializeField, Min(1f)] private float _minCellSize = 80f;

    private readonly List<LevelButtonView> _buttons = new List<LevelButtonView>();
    private RectTransform _gridRect;
    private float _gridWidth = -1f;

    public event Action<int> LevelChosen;

    private void Awake()
    {
        if (_levels == null || _grid == null || _template == null)
        {
            Debug.LogError($"{name}: не задано LevelDatabase, сітку або шаблон кнопки", this);
            return;
        }

        _gridRect = (RectTransform)_grid.transform;
        _template.gameObject.SetActive(false);
        CreateButtons();
    }

    // Кількість колонок і розмір клітинки залежать від ширини вікна (як flex-wrap / auto-fill у CSS)
    private void Update()
    {
        if (_gridRect == null) return;

        float width = _gridRect.rect.width;
        if (Mathf.Approximately(width, _gridWidth)) return;

        _gridWidth = width;
        FitCells(width, CountColumns(width));
    }

    private int CountColumns(float width)
    {
        int columns = Mathf.FloorToInt((width + _grid.spacing.x) / (_minCellSize + _grid.spacing.x));
        return Mathf.Max(1, columns);
    }

    public void Refresh(int unlockedLevel)
    {
        foreach (LevelButtonView button in _buttons)
            button.Show(unlockedLevel);
    }

    private void CreateButtons()
    {
        for (int number = 1; number <= _levels.Count; number++)
        {
            LevelData level = _levels.GetLevel(number);
            if (level == null) continue;

            LevelButtonView button = Instantiate(_template, _grid.transform);
            button.gameObject.SetActive(true);
            button.name = $"Level {number}";
            button.Init(number, level.Difficulty, OnLevelChosen);
            _buttons.Add(button);
        }
    }

    private void FitCells(float width, int columns)
    {
        float cell = (width - _grid.spacing.x * (columns - 1)) / columns;
        _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        _grid.constraintCount = columns;
        _grid.cellSize = new Vector2(cell, cell);
    }

    private void OnLevelChosen(int number)
    {
        LevelChosen?.Invoke(number);
    }
}
