// Статистика рівня для вікна результатів
public class SessionStats
{
    public int Earned { get; private set; }
    public int Merges { get; private set; }
    public int Collisions { get; private set; }
    public int Biggest { get; private set; } = 1;
    public int Collected { get; private set; }

    public void Reset()
    {
        Earned = 0;
        Merges = 0;
        Collisions = 0;
        Biggest = 1;
        Collected = 0;
    }

    public void AddEarned(int amount)
    {
        Earned += amount;
    }

    public void AddMerge(int groupSize)
    {
        Merges++;
        if (groupSize > Biggest) Biggest = groupSize;
    }

    public void AddCollision()
    {
        Collisions++;
    }

    public void AddCollected()
    {
        Collected++;
    }
}
