using System.Collections.Generic;
using UnityEngine;

// Усі тіла на полі: пошук тіла за Rigidbody без GetComponent, підрахунок і очищення поля
public class ShapeRegistry : MonoBehaviour
{
    private readonly Dictionary<Rigidbody, ShapeBody> _bodies = new Dictionary<Rigidbody, ShapeBody>();

    public void Register(ShapeBody body)
    {
        _bodies[body.Rigidbody] = body;
    }

    public void Unregister(ShapeBody body)
    {
        if (body.Rigidbody == null) return;
        if (_bodies.TryGetValue(body.Rigidbody, out ShapeBody registered) && registered == body)
            _bodies.Remove(body.Rigidbody);
    }

    public bool TryGetBody(Rigidbody rigidbody, out ShapeBody body)
    {
        return _bodies.TryGetValue(rigidbody, out body);
    }

    // Фігури на полі: фігура в групі рахується окремо, ті, що зникають, — ні
    public int CountElements()
    {
        int count = 0;
        foreach (ShapeBody body in _bodies.Values)
        {
            if (!body.IsClearing) count += body.Size;
        }

        return count;
    }

    // Тіла, що ще грають (без тих, що зникають); список заповнюється без нових алокацій
    public void CollectActive(List<ShapeBody> result)
    {
        result.Clear();
        foreach (ShapeBody body in _bodies.Values)
        {
            if (!body.IsClearing) result.Add(body);
        }
    }

    // Нова гра або рестарт рівня
    public void DestroyAll()
    {
        foreach (ShapeBody body in _bodies.Values) Destroy(body.gameObject);
        _bodies.Clear();
    }
}
