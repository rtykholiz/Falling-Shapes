using UnityEngine;

// Хмари з PNG пливуть за полем; та, що вийшла за край екрана, з'являється з іншого боку з новими параметрами.
// Усі хмари створюються один раз; зайві за погодою ховаються, коли допливуть до краю
public class CloudLayer
{
    private class Cloud
    {
        public SpriteRenderer Renderer;
        public float Speed;
        public float Alpha;
        public float Depth;
        public bool IsVisible;
    }

    private readonly CloudSettings _settings;
    private readonly Camera _camera;
    private readonly Cloud[] _clouds;
    private int _activeCount;
    private Color _tint = Color.white;

    public CloudLayer(CloudSettings settings, Camera camera, Transform parent)
    {
        _settings = settings;
        _camera = camera;
        int count = settings.HasSprites ? settings.Count : 0;
        _clouds = new Cloud[count];
        _activeCount = count;

        for (int i = 0; i < count; i++)
        {
            _clouds[i] = CreateCloud(parent, i);
            // На старті хмари вже розкидані по небу, а не випливають з краю
            Respawn(_clouds[i], false);
        }
    }

    // Частка хмар, яку видно (0..1)
    public void SetDensity(float density)
    {
        _activeCount = Mathf.RoundToInt(_clouds.Length * Mathf.Clamp01(density));
    }

    public void SetTint(Color tint)
    {
        _tint = tint;
    }

    public void Update(float deltaTime)
    {
        for (int i = 0; i < _clouds.Length; i++)
            UpdateCloud(_clouds[i], i < _activeCount, deltaTime);
    }

    private Cloud CreateCloud(Transform parent, int index)
    {
        var cloudObject = new GameObject($"Cloud {index}");
        cloudObject.transform.SetParent(parent, false);
        return new Cloud { Renderer = cloudObject.AddComponent<SpriteRenderer>() };
    }

    private void UpdateCloud(Cloud cloud, bool isWanted, float deltaTime)
    {
        if (!cloud.IsVisible)
        {
            if (isWanted) Respawn(cloud, true);
            return;
        }

        GetEdges(cloud.Depth, out float left, out float right);
        float width = right - left;
        Transform transform = cloud.Renderer.transform;
        Vector3 position = transform.position;
        position.x += _settings.Direction * cloud.Speed * width * GetParallax(cloud.Depth) * deltaTime;
        transform.position = position;
        ApplyColor(cloud);

        if (!HasLeftScreen(cloud, left, right)) return;
        if (isWanted) Respawn(cloud, true);
        else Hide(cloud);
    }

    // atEdge — з'являється за краєм, звідки дме вітер; інакше в довільному місці екрана
    private void Respawn(Cloud cloud, bool atEdge)
    {
        Sprite sprite = _settings.Sprites[Random.Range(0, _settings.Sprites.Length)];
        cloud.Renderer.sprite = sprite;
        cloud.Depth = RandomIn(_settings.DepthRange);
        cloud.Speed = RandomIn(_settings.SpeedRange);
        cloud.Alpha = RandomIn(_settings.AlphaRange);

        GetEdges(cloud.Depth, out float left, out float right);
        float width = (right - left) * RandomIn(_settings.WidthRange);
        float spriteWidth = sprite != null ? sprite.bounds.size.x : 0f;
        float scale = spriteWidth > 0f ? width / spriteWidth : 1f;
        cloud.Renderer.transform.localScale = Vector3.one * scale;

        float x = atEdge ? GetStartX(left, right, width / 2f) : Random.Range(left, right);
        float y = ViewportToWorld(0.5f, RandomIn(_settings.HeightRange), cloud.Depth).y;
        cloud.Renderer.transform.position = new Vector3(x, y, cloud.Depth);

        cloud.IsVisible = true;
        cloud.Renderer.enabled = true;
        ApplyColor(cloud);
    }

    private void Hide(Cloud cloud)
    {
        cloud.IsVisible = false;
        cloud.Renderer.enabled = false;
    }

    private float GetStartX(float left, float right, float halfWidth)
    {
        return _settings.Direction > 0 ? left - halfWidth : right + halfWidth;
    }

    private bool HasLeftScreen(Cloud cloud, float left, float right)
    {
        float halfWidth = cloud.Renderer.bounds.extents.x;
        float x = cloud.Renderer.transform.position.x;
        return _settings.Direction > 0 ? x - halfWidth > right : x + halfWidth < left;
    }

    private void ApplyColor(Cloud cloud)
    {
        Color color = _tint;
        color.a = cloud.Alpha;
        cloud.Renderer.color = color;
    }

    // Ближня хмара пливе з повною швидкістю, дальня — повільніше
    private float GetParallax(float depth)
    {
        return depth > 0f ? _settings.DepthRange.x / depth : 1f;
    }

    private void GetEdges(float depth, out float left, out float right)
    {
        left = ViewportToWorld(0f, 0.5f, depth).x;
        right = ViewportToWorld(1f, 0.5f, depth).x;
    }

    private Vector3 ViewportToWorld(float x, float y, float depth)
    {
        float distance = depth - _camera.transform.position.z;
        return _camera.ViewportToWorldPoint(new Vector3(x, y, distance));
    }

    private static float RandomIn(Vector2 range)
    {
        return Random.Range(range.x, range.y);
    }
}
