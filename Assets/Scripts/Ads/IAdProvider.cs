using System;

// Рекламна мережа платформи (LevelPlay, FBInstant, AdSense). AdService не знає, яка саме підключена
public interface IAdProvider
{
    // Реклама завантажена і її можна показати зараз
    bool IsReady { get; }

    void Initialize();

    // onFinished викликається завжди: після закриття реклами і коли її не вдалося показати
    void Show(Action onFinished);
}
