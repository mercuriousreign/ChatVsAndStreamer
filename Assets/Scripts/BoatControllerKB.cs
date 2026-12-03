using UnityEngine;
using UnityEngine.InputSystem;

public class BoatControllerKB : MonoBehaviour
{
    public Rigidbody rb;
    public float maxaccel = 40f;
    public float maxturn = 25f;
    [Tooltip("Sideways thrust from A/D, so the boat can move left and right, not only turn.")]
    public float maxstrafe = 30f;
    [Tooltip("How quickly sideways sliding fades after you stop strafing. Higher = stops sooner.")]
    public float lateralGrip = 4f;
    public bool power = false;

    [SerializeField] InputActionReference move;
    [SerializeField] InputActionReference jump;

    void OnEnable()
    {
        move.action.Enable();
        jump.action.Enable();
    }

    void OnDisable()
    {
        move.action.Disable();
        jump.action.Disable();
    }

    Vector2 moveInput;
    GenerateLevel level;

    void Start()
    {
        level = FindAnyObjectByType<GenerateLevel>();
    }

    // Green cubes score; red spheres (SphereEnemy) cost a life. Hits are rate-limited inside GenerateLevel.EnemyHit.
    void OnCollisionEnter(Collision collision)
    {
        // Unity sends collision events to disabled scripts too; only the active controller should score.
        if (!enabled || level == null)
            return;

        string hit = collision.gameObject.name;
        if (hit.Contains("CubePoints"))
            level.Collect(collision.gameObject);
        else if (hit.Contains("SphereEnemy"))
            level.EnemyHit();
    }

    void Update()
    {
        if (jump.action.WasPressedThisFrame())
            power = !power;

        moveInput = power ? move.action.ReadValue<Vector2>() : Vector2.zero;
    }

    // Forces go in FixedUpdate so thrust does not scale with frame rate; maxaccel/maxturn are tuned for that.
    void FixedUpdate()
    {
        if (!power || rb == null)
            return;

        // A/D turns the boat and also pushes it sideways; W/S drives forward and back.
        rb.AddTorque(Vector3.up * (moveInput.x * maxturn), ForceMode.Acceleration);
        rb.AddRelativeForce(Vector3.forward * (moveInput.y * maxaccel), ForceMode.Acceleration);
        rb.AddRelativeForce(Vector3.right * (moveInput.x * maxstrafe), ForceMode.Acceleration);

        // Sideways grip: bleed off lateral velocity so the boat stops drifting when input is released.
        float lateralSpeed = Vector3.Dot(rb.linearVelocity, transform.right);
        rb.AddForce(-transform.right * (lateralSpeed * lateralGrip), ForceMode.Acceleration);
    }
}