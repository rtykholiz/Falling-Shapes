using System;

// Ознаки, які мають усі збігтися, щоб фігури з'єдналися (своє правило на кожному рівні)
[Flags]
public enum MatchAttributes
{
    None = 0,
    Color = 1 << 0,
    Shape = 1 << 1,
    Number = 1 << 2
}
