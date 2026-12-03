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
    [Tooltip("Keep the boat upright by locking X and Z rotation so bumps cannot flip it.")]
    public bool lockUpright = true;
    [Tooltip("Top horizontal speed of the boat. Prevents runaway acceleration.")]
    public float maxSpeed = 16f;
    [Tooltip("Water drag applied to the Rigidbody so the boat glides to a smooth stop when you let go of W/S.")]
    public float waterDrag = 2.5f;
    [Tooltip("Turn damping applied to the Rigidbody so the boat stops spinning promptly when you let go of A/D.")]
    public float turnDamping = 6f;
    [Tooltip("Top yaw turn speed in radians per second (~2.2 = ~125 deg/s) so turns stay predictable.")]
    public float maxTurnSpeed = 2.2f;
    [Tooltip("Remove friction from the hull colliders so the boat slides along rocks and edges instead of sticking to them.")]
    public bool slipperyHull = true;
    [Tooltip("Top speed physics may use to push the boat out of a collider it overlaps (for example a room or door that appears on top of it). Low values stop the boat being flung.")]
    public float maxDepenetrationSpeed = 5f;
    [Header("Boost (Hold Shift)")]
    [Tooltip("Forward/reverse thrust multiplier while holding Shift for extra gas.")]
    public float boostMultiplier = 2f;
    [Tooltip("Top speed multiplier while holding Shift.")]
    public float boostSpeedMultiplier = 1.6f;
    public bool power = false;
    [Header("Chat control (Streamer.bot)")]
    [Tooltip("While on, chat's !accel / !turn / !power commands are added to the keyboard input. Press C to switch it on or off.")]
    public bool chatControl = true;
    [Tooltip("Seconds a chat !accel or !turn value is held before it falls back to zero. 0 holds it until chat sends a new value.")]
    public float chatInputHoldSeconds = 0f;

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
    bool boosting;
    bool driving;
    GenerateLevel level;
    BoatVoteEffect voteEffect;

    // Chat state. accel is -1..1; turn is stored as -1..1 (chat sends 0..1 with 0.5 = straight).
    float chatAccel;
    float chatTurn;
    float chatAccelTime;
    float chatTurnTime;

    public bool ChatControlEnabled => chatControl;

    public void SetChatAccel(float value)
    {
        chatAccel = Mathf.Clamp(value, -1f, 1f);
        chatAccelTime = Time.time;
    }

    public void SetChatTurn(float value01)
    {
        chatTurn = Mathf.Clamp01(value01) * 2f - 1f;
        chatTurnTime = Time.time;
    }

    // Chat's !power drives the same engine switch as the Space key, like the VR lever did.
    // Ignored while chat control is off (C key).
    public void SetChatPower(bool on)
    {
        if (!chatControl)
            return;
        power = on;
    }

    public void ForcePowerOff()
    {
        power = false;
    }

    void Start()
    {
        level = FindAnyObjectByType<GenerateLevel>();
        ConfigureRigidbody();
    }

    void ConfigureRigidbody()
    {
        if (rb == null)
            return;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearDamping = waterDrag;
        rb.angularDamping = turnDamping;
        rb.maxDepenetrationVelocity = maxDepenetrationSpeed;

        if (slipperyHull)
        {
            // A boat on water does not grip. Zero friction (and the Minimum combine mode) lets the hull
            // slide along rocks and edges instead of catching on them.
            PhysicsMaterial slippery = new PhysicsMaterial("BoatSlippery")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            foreach (Collider hullCollider in rb.GetComponentsInChildren<Collider>())
            {
                if (!hullCollider.isTrigger)
                    hullCollider.sharedMaterial = slippery;
            }
        }

        if (lockUpright)
        {
            rb.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            Vector3 euler = rb.rotation.eulerAngles;
            rb.rotation = Quaternion.Euler(0f, euler.y, 0f);
        }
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
            level.EnemyHit(collision);
    }

    void Update()
    {
        if (voteEffect == null)
            voteEffect = GetComponent<BoatVoteEffect>();
        bool engineCut = voteEffect != null && voteEffect.BlocksPowerOn;

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.cKey.wasPressedThisFrame)
        {
            chatControl = !chatControl;
            if (level != null)
                level.RefreshScore();
        }

        if (engineCut)
            ForcePowerOff();
        else if (jump.action.WasPressedThisFrame())
            power = !power;

        if (chatInputHoldSeconds > 0f)
        {
            if (Time.time - chatAccelTime > chatInputHoldSeconds)
                chatAccel = 0f;
            if (Time.time - chatTurnTime > chatInputHoldSeconds)
                chatTurn = 0f;
        }

        // Keyboard and chat input add together, so both can steer at once.
        bool chatActive = chatControl && power;
        Vector2 keyboardInput = power ? move.action.ReadValue<Vector2>() : Vector2.zero;
        Vector2 chatInput = chatActive ? new Vector2(chatTurn, chatAccel) : Vector2.zero;
        moveInput = new Vector2(
            Mathf.Clamp(keyboardInput.x + chatInput.x, -1f, 1f),
            Mathf.Clamp(keyboardInput.y + chatInput.y, -1f, 1f));
        if (voteEffect != null && voteEffect.InvertSteering)
            moveInput.x = -moveInput.x;

        driving = power || chatActive;
        boosting = power && kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed);
    }

    // Forces go in FixedUpdate so thrust does not scale with frame rate; maxaccel/maxturn are tuned for that.
    void FixedUpdate()
    {
        if (!driving || rb == null)
            return;

        float accel = boosting ? maxaccel * boostMultiplier : maxaccel;
        float speedLimit = boosting ? maxSpeed * boostSpeedMultiplier : maxSpeed;

        // A/D turns the boat and also pushes it sideways; W/S drives forward and back.
        rb.AddTorque(Vector3.up * (moveInput.x * maxturn), ForceMode.Acceleration);
        rb.AddRelativeForce(Vector3.forward * (moveInput.y * accel), ForceMode.Acceleration);
        rb.AddRelativeForce(Vector3.right * (moveInput.x * maxstrafe), ForceMode.Acceleration);

        // Sideways grip: bleed off lateral velocity so the boat stops drifting when input is released.
        float lateralSpeed = Vector3.Dot(rb.linearVelocity, transform.right);
        rb.AddForce(-transform.right * (lateralSpeed * lateralGrip), ForceMode.Acceleration);

        // Cap horizontal speed and yaw rate so steering stays steady and predictable.
        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        if (flatVel.sqrMagnitude > speedLimit * speedLimit)
        {
            flatVel = flatVel.normalized * speedLimit;
            rb.linearVelocity = new Vector3(flatVel.x, rb.linearVelocity.y, flatVel.z);
        }

        Vector3 angVel = rb.angularVelocity;
        if (Mathf.Abs(angVel.y) > maxTurnSpeed)
        {
            angVel.y = Mathf.Sign(angVel.y) * maxTurnSpeed;
            rb.angularVelocity = angVel;
        }
    }
}