using System;
using UnityEngine;

// Межі ігрового поля на площині Z=0 за тим, що бачить камера (перспективна чи ортографічна).
// Поле — на всю ширину безпечної зони екрана під хедером; стіни й підлога підлаштовуються під екран.
// Камера має дивитися прямо вздовж осі Z, інакше поле стане трапецією.
public class PlayArea : MonoBehaviour
{
    // Товсті стіни, щоб швидко кинута фігура не проскочила крізь них
    private const float WallThicknessRatio = 0.5f;
    // Наскільки стіни виступають над верхом поля: фігури з'являються над ним
    private const float WallExtraHeightRatio = 1f;

    private static readonly Plane FieldPlane = new Plane(Vector3.forward, Vector3.zero);

    [SerializeField] private Camera _camera;
    [SerializeField] private GameConfig _config;

    [Tooltip("Хедер UI: поле починається під ним. Порожньо — поле на весь екран")]
    [SerializeField] private RectTransform _header;

    [Tooltip("Підйом підлоги над низом безпечної зони, частка висоти екрана. " +
             "Перспективна камера показує передню грань фігури нижче за підлогу, тому без запасу фігури вилазять")]
    [SerializeField, Range(0f, 0.1f)] private float _bottomMarginRatio = 0.02f;

    private readonly Vector3[] _headerCorners = new Vector3[4];
    private Camera _headerCamera;
    private BoxCollider _leftWall;
    private BoxCollider _rightWall;
    private BoxCollider _floor;
    private PhysicsMaterial _wallMaterial;
    private PhysicsMaterial _floorMaterial;
    private Vector2Int _screenSize;
    private Rect _safeArea;
    private float _fieldTopPx;

    // Прямокутник поля у світових координатах (x, y на площині Z=0)
    public Rect Bounds { get; private set; }

    // Скільки одиниць Unity в одному px прототипу
    public float UnitsPerPixel { get; private set; }

    // Ширина поля в px прототипу (для розміру фігур, як у прототипі)
    public float WidthPx => Bounds.width / UnitsPerPixel;

    // Змінився розмір екрана — спавнер і фігури перераховують свої межі
    public event Action Changed;

    public float PxToUnits(float px)
    {
        return px * UnitsPerPixel;
    }

    public bool IsFloor(Collider other)
    {
        return other == _floor;
    }

    private void Awake()
    {
        if (_camera == null) _camera = Camera.main;
        if (_camera == null) Debug.LogError($"{name}: не знайдено камеру", this);
        if (_config == null) Debug.LogError($"{name}: не задано GameConfig", this);

        CacheHeaderCamera();
        CreateWalls();
        Recalculate();
    }

    private void Update()
    {
        if (HasScreenChanged()) Recalculate();
    }

    private void OnDestroy()
    {
        if (_wallMaterial != null) Destroy(_wallMaterial);
        if (_floorMaterial != null) Destroy(_floorMaterial);
    }

    private void CacheHeaderCamera()
    {
        if (_header == null) return;

        Canvas canvas = _header.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError($"{name}: хедер {_header.name} не лежить у Canvas", this);
            return;
        }

        // Для Screen Space Overlay камера не потрібна
        _headerCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
    }

    private void CreateWalls()
    {
        _leftWall = CreateWall("LeftWall");
        _rightWall = CreateWall("RightWall");
        _floor = CreateWall("Floor");
        ApplyMaterials();
    }

    // Пружність стін і підлоги з GameConfig; тертя об підлогу рахує ShapeMotion
    private void ApplyMaterials()
    {
        if (_config == null) return;

        _wallMaterial = PhysicsMaterialFactory.CreateBouncy("Wall", _config.WallBounce);
        _floorMaterial = PhysicsMaterialFactory.CreateBouncy("Floor", _config.Restitution);
        _leftWall.sharedMaterial = _wallMaterial;
        _rightWall.sharedMaterial = _wallMaterial;
        _floor.sharedMaterial = _floorMaterial;
    }

    private BoxCollider CreateWall(string wallName)
    {
        var wall = new GameObject(wallName);
        wall.transform.SetParent(transform, false);
        return wall.AddComponent<BoxCollider>();
    }

    // Хедер може змінитися після розкладки UI, а безпечна зона — після повороту екрана, тому перевіряємо і їх
    private bool HasScreenChanged()
    {
        var screenSize = new Vector2Int(Screen.width, Screen.height);
        return screenSize != _screenSize || Screen.safeArea != _safeArea
            || !Mathf.Approximately(GetFieldTopPx(), _fieldTopPx);
    }

    // Низ і боки поля — по безпечній зоні, щоб фігури не ховалися під системними кнопками й вирізами телефона;
    // на вебі й ПК безпечна зона — увесь екран
    private void Recalculate()
    {
        if (_camera == null || _config == null) return;

        _screenSize = new Vector2Int(Screen.width, Screen.height);
        _safeArea = Screen.safeArea;
        _fieldTopPx = GetFieldTopPx();

        float bottomPx = _safeArea.yMin + Screen.height * _bottomMarginRatio;
        Vector3 bottomLeft = ScreenToField(new Vector2(_safeArea.xMin, bottomPx));
        Vector3 topRight = ScreenToField(new Vector2(_safeArea.xMax, _fieldTopPx));
        // Хедер ще не розкладений або нижчий за підлогу: поле вийшло б від'ємним, а з ним і розмір фігур
        if (topRight.y <= bottomLeft.y) return;

        Bounds = Rect.MinMaxRect(bottomLeft.x, bottomLeft.y, topRight.x, topRight.y);
        UnitsPerPixel = Bounds.height / _config.ReferenceFieldHeight;

        PlaceWalls();
        Changed?.Invoke();
    }

    // Верх поля в пікселях екрана: низ хедера або верх екрана
    private float GetFieldTopPx()
    {
        if (_header == null) return Screen.height;

        _header.GetWorldCorners(_headerCorners);
        Vector2 headerBottom = RectTransformUtility.WorldToScreenPoint(_headerCamera, _headerCorners[0]);
        return Mathf.Clamp(headerBottom.y, 0f, Screen.height);
    }

    // Точка екрана (px) на площині поля Z=0
    public Vector3 ScreenToField(Vector2 screenPoint)
    {
        Ray ray = _camera.ScreenPointToRay(screenPoint);
        if (FieldPlane.Raycast(ray, out float distance)) return ray.GetPoint(distance);

        Debug.LogError($"{name}: камера {_camera.name} не бачить площину Z=0", this);
        return Vector3.zero;
    }

    private void PlaceWalls()
    {
        Rect field = Bounds;
        float thickness = field.height * WallThicknessRatio;
        float depth = field.height;
        float wallHeight = field.height * (1f + WallExtraHeightRatio);
        float wallCenterY = field.yMin + wallHeight / 2f;

        PlaceBox(_leftWall, new Vector3(field.xMin - thickness / 2f, wallCenterY), new Vector3(thickness, wallHeight, depth));
        PlaceBox(_rightWall, new Vector3(field.xMax + thickness / 2f, wallCenterY), new Vector3(thickness, wallHeight, depth));
        PlaceBox(_floor, new Vector3(field.center.x, field.yMin - thickness / 2f), new Vector3(field.width + thickness * 2f, thickness, depth));
    }

    private static void PlaceBox(BoxCollider box, Vector3 position, Vector3 size)
    {
        box.transform.position = position;
        box.size = size;
    }
}
