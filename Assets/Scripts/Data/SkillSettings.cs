using System;
using UnityEngine;

// Параметри кнопки-«бомби» на рівні
[Serializable]
public class SkillSettings
{
    [Tooltip("Секунд зарядки; стільки ж кнопка заряджається на початку рівня")]
    [SerializeField, Min(0f)] private float _cooldown = 60f;

    [Tooltip("Увімкнено — після натискання знову заряджається; вимкнено — один раз за рівень")]
    [SerializeField] private bool _reload = true;

    [Tooltip("Увімкнено — кнопка доступна одразу з початку рівня")]
    [SerializeField] private bool _startReady;

    public float Cooldown => _cooldown;
    public bool Reload => _reload;
    public bool StartReady => _startReady;
}
