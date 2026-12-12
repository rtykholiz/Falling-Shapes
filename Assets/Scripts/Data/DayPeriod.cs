using System;

// Частина доби: за нею погода знає, коли їй можна з'являтися (світлячки — лише вночі)
[Flags]
public enum DayPeriod
{
    Day = 1,
    Twilight = 2,
    Night = 4,
}
