using UnityEngine;
using UnityEngine.InputSystem;

public class BoatControllerKB : MonoBehaviour
{
    public Rigidbody rb;
    public float maxaccel = 40f;
    public float maxturn = 25f;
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

        rb.AddTorque(Vector3.up * (moveInput.x * maxturn), ForceMode.Acceleration);
        rb.AddRelativeForce(Vector3.forward * (moveInput.y * maxaccel), ForceMode.Acceleration);
    }
}