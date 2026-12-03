using UnityEngine;
using UnityEngine.InputSystem;

public class BoatControllerKB : MonoBehaviour
{
    public Rigidbody rb;
    public float maxaccel = 5f;
    public float maxturn = 10f;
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

    //void FixedUpdate()
    //{
    //    if (!power || rb == null)
    //        return;

    //    rb.AddTorque(Vector3.up * (moveInput.x * maxturn), ForceMode.Acceleration);
    //    rb.AddRelativeForce(Vector3.forward * (moveInput.y * maxaccel), ForceMode.Acceleration);
    //}


    void FixedUpdate()
    {
        if (!power || rb == null)
            return;

        rb.AddRelativeForce(Vector3.forward * (moveInput.y * maxaccel), ForceMode.Acceleration);

        Vector3 ang = rb.angularVelocity;
        ang.x = 0f;
        ang.z = 0f;
        ang.y = moveInput.x * 2f;
        rb.angularVelocity = ang;
    }

}