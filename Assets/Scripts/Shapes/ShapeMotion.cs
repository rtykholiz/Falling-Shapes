using UnityEngine;

// Рух фігури як у прототипі: своя гравітація, опір повітря по горизонталі,
// тертя об підлогу й обмеження швидкості падіння
[RequireComponent(typeof(Rigidbody))]
public class ShapeMotion : MonoBehaviour
{
    private Rigidbody _rigidbody;
    private Collider[] _colliders;
    private ShapeBody _body;
    private PhysicsMaterial _material;
    private GameConfig _config;
    private PlayArea _playArea;
    private LevelData _level;
    private bool _isOnFloor;
    private float _thrownTime;

    public Rigidbody Body => _rigidbody;

    // Гравець зараз тримає фігуру
    public bool IsHeld { get; private set; }

    // Фігуру щойно кинув гравець: зіткнення ще рахуються як його дія
    public bool IsThrown => _thrownTime > 0f;

    // Найбільша швидкість падіння, од./с
    public float MaxFallSpeed =>
        _body.FallSpeed * _config.FallSpeedUnit * _playArea.Bounds.height * GroupSpeedMultiplier;

    // Що більша група, то швидше падає
    private float GroupSpeedMultiplier => 1f + _level.GroupSpeedPerPart * (_body.Size - 1);

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _colliders = GetComponentsInChildren<Collider>();
        _body = GetComponent<ShapeBody>();
        if (_body == null) Debug.LogError($"{name}: немає компонента ShapeBody", this);
        if (_colliders.Length == 0) Debug.LogError($"{name}: немає колайдера", this);
    }

    public void Init(GameConfig config, PlayArea playArea, LevelData level, PhysicsMaterial material)
    {
        _config = config;
        _playArea = playArea;
        _level = level;
        _material = material;

        ConfigureBody();
        ApplyMaterial();
    }

    // Після з'єднання в тілі нові колайдери й більша маса
    public void RefreshParts()
    {
        _colliders = GetComponentsInChildren<Collider>();
        ApplyMaterial();
        _rigidbody.mass = CalculateMass();
    }

    // Після відштовхування кинута фігура вже не вважається дією гравця
    public void ClearThrown()
    {
        _thrownTime = 0f;
    }

    // Kinematic — «нескінченна маса» з прототипу: розштовхує інших, а її не зрушити
    public void Hold()
    {
        IsHeld = true;
        _thrownTime = 0f;
        _rigidbody.isKinematic = true;
    }

    public void Release(Vector3 velocity, float thrownWindow)
    {
        IsHeld = false;
        _rigidbody.isKinematic = false;
        _rigidbody.linearVelocity = velocity;
        _thrownTime = thrownWindow;
    }

    // Межі всіх колайдерів фігури (у групі їх кілька)
    public Bounds GetBounds()
    {
        Bounds bounds = _colliders[0].bounds;
        for (int i = 1; i < _colliders.Length; i++) bounds.Encapsulate(_colliders[i].bounds);
        return bounds;
    }

    private void FixedUpdate()
    {
        if (_config == null || IsHeld) return;

        float dt = Time.fixedDeltaTime;
        if (_thrownTime > 0f) _thrownTime -= dt;

        Vector3 velocity = _rigidbody.linearVelocity;
        velocity = ApplyGravity(velocity, dt);
        velocity = ApplyAirDrag(velocity, dt);
        velocity = ApplyFloorFriction(velocity, dt);
        velocity = Vector3.ClampMagnitude(velocity, _playArea.PxToUnits(_config.MaxThrowSpeed));
        velocity = LimitFallSpeed(velocity);
        _rigidbody.linearVelocity = velocity;

        // Дотик до підлоги приходить заново з кожним кроком фізики
        _isOnFloor = false;
    }

    private void OnCollisionStay(Collision collision)
    {
        if (_playArea != null && _playArea.IsFloor(collision.collider)) _isOnFloor = true;
    }

    private void ConfigureBody()
    {
        _rigidbody.useGravity = false;
        _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        _rigidbody.constraints = _level.AllowRotation
            ? RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY
            : RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        _rigidbody.mass = CalculateMass();
    }

    // Маса ~ площі фігур, як у прототипі; ділимо на найбільший радіус, щоб маса фігури була близько 1
    private float CalculateMass()
    {
        float mass = 0f;
        foreach (Shape part in _body.Parts)
        {
            float ratio = part.Radius / _playArea.UnitsPerPixel / _config.RadiusMax;
            mass += ratio * ratio;
        }

        return mass;
    }

    private void ApplyMaterial()
    {
        foreach (Collider shapeCollider in _colliders) shapeCollider.sharedMaterial = _material;
    }

    private Vector3 ApplyGravity(Vector3 velocity, float dt)
    {
        velocity.y -= _playArea.PxToUnits(_config.Gravity) * dt;
        return velocity;
    }

    private Vector3 ApplyAirDrag(Vector3 velocity, float dt)
    {
        velocity.x *= Mathf.Max(0f, 1f - _config.AirDrag * dt);
        return velocity;
    }

    private Vector3 ApplyFloorFriction(Vector3 velocity, float dt)
    {
        if (_isOnFloor) velocity.x *= Mathf.Max(0f, 1f - _config.FloorFriction * dt);
        return velocity;
    }

    private Vector3 LimitFallSpeed(Vector3 velocity)
    {
        velocity.y = Mathf.Max(velocity.y, -MaxFallSpeed);
        return velocity;
    }
}
