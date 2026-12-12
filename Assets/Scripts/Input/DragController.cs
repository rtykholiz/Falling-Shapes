using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Тягання фігури пальцем або мишею і кидок при відпусканні (startDrag / endDrag з прототипу)
public class DragController : MonoBehaviour
{
    private const int MaxPickHits = 8;
    // Частка нової швидкості пальця в згладженій (як у прототипі)
    private const float PointerSmoothing = 0.4f;
    // Палець стоїть довше — фігура відпускається без кидка
    private const float StalePointerTime = 0.08f;

    [SerializeField] private PlayArea _playArea;
    [SerializeField] private GameConfig _config;
    [SerializeField] private ShapeRegistry _registry;

    private readonly Collider[] _hits = new Collider[MaxPickHits];
    private ShapeMotion _held;
    private Vector3 _grabOffset;
    private Vector3 _pointerWorld;
    private Vector3 _pointerVelocity;
    private float _lastMoveTime;

    public ShapeMotion Held => _held;

    private void Awake()
    {
        if (_playArea == null) Debug.LogError($"{name}: не задано PlayArea", this);
        if (_config == null) Debug.LogError($"{name}: не задано GameConfig", this);
        if (_registry == null) Debug.LogError($"{name}: не задано ShapeRegistry", this);
    }

    // Гра вимикає керування на паузі й після кінця рівня
    private void OnDisable()
    {
        CancelDrag();
    }

    private void Update()
    {
        Pointer pointer = Pointer.current;
        if (pointer == null || _playArea == null || _config == null || _registry == null) return;

        if (_held == null)
        {
            if (pointer.press.wasPressedThisFrame) TryStartDrag(pointer.position.ReadValue());
            return;
        }

        if (!pointer.press.isPressed)
        {
            EndDrag(true);
            return;
        }

        UpdatePointer(pointer.position.ReadValue());
    }

    private void FixedUpdate()
    {
        if (_held != null) MoveHeld(Time.fixedDeltaTime);
    }

    // Відпустити без кидка: пауза, кінець рівня, бомба
    public void CancelDrag()
    {
        EndDrag(false);
    }

    private void TryStartDrag(Vector2 screenPoint)
    {
        // Натискання на кнопку UI не хапає фігуру під нею
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Vector3 point = _playArea.ScreenToField(screenPoint);
        ShapeMotion target = FindBodyAt(point);
        if (target == null) return;

        _held = target;
        _grabOffset = target.Body.position - point;
        _pointerWorld = point;
        _pointerVelocity = Vector3.zero;
        _lastMoveTime = Time.unscaledTime;
        target.Hold();
    }

    // Найближча до пальця фігура в межах запасу touchPadding
    private ShapeMotion FindBodyAt(Vector3 point)
    {
        float radius = _playArea.PxToUnits(_config.TouchPadding);
        int count = Physics.OverlapSphereNonAlloc(point, radius, _hits);

        ShapeMotion best = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Rigidbody body = _hits[i].attachedRigidbody;
            if (body == null || !_registry.TryGetBody(body, out ShapeBody shapeBody) || shapeBody.IsClearing) continue;

            float distance = (body.position - point).sqrMagnitude;
            if (distance >= bestDistance) continue;

            best = shapeBody.Motion;
            bestDistance = distance;
        }

        return best;
    }

    private void UpdatePointer(Vector2 screenPoint)
    {
        Vector3 point = _playArea.ScreenToField(screenPoint);
        if (point == _pointerWorld) return;

        float now = Time.unscaledTime;
        float dt = now - _lastMoveTime;
        if (dt > 0f) _pointerVelocity = Vector3.Lerp(_pointerVelocity, (point - _pointerWorld) / dt, PointerSmoothing);

        _pointerWorld = point;
        _lastMoveTime = now;
    }

    // Фігура йде за пальцем не швидше за maxDragSpeed і не виходить за межі поля
    private void MoveHeld(float dt)
    {
        Rigidbody body = _held.Body;
        Vector3 target = ClampToField(_pointerWorld + _grabOffset);
        float maxStep = _playArea.PxToUnits(_config.MaxDragSpeed) * dt;
        body.MovePosition(body.position + Vector3.ClampMagnitude(target - body.position, maxStep));
    }

    // Kinematic-тіло проходить крізь стіни, тому межі поля тримаємо самі
    private Vector3 ClampToField(Vector3 target)
    {
        Bounds bounds = _held.GetBounds();
        Vector3 position = _held.Body.position;
        Rect field = _playArea.Bounds;

        target.x = Mathf.Clamp(target.x, field.xMin + (position.x - bounds.min.x), field.xMax - (bounds.max.x - position.x));
        target.y = Mathf.Clamp(target.y, field.yMin + (position.y - bounds.min.y), field.yMax - (bounds.max.y - position.y));
        target.z = 0f;
        return target;
    }

    private void EndDrag(bool throwIt)
    {
        // Фігуру могли знищити, поки її тримали: просто забуваємо посилання
        if (_held == null)
        {
            _held = null;
            return;
        }

        bool isThrow = throwIt && Time.unscaledTime - _lastMoveTime <= StalePointerTime;
        Vector3 velocity = isThrow ? ThrowVelocity() : Vector3.zero;
        _held.Release(velocity, isThrow ? _config.ThrownWindow : 0f);
        _held = null;
    }

    private Vector3 ThrowVelocity()
    {
        Vector3 velocity = _pointerVelocity * _config.ThrowFactor;
        return Vector3.ClampMagnitude(velocity, _playArea.PxToUnits(_config.MaxThrowSpeed));
    }
}
