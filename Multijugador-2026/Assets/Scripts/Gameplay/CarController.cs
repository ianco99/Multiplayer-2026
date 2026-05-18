using UnityEngine;

public class CarController : MonoBehaviour
{
    [Header("Car Settings")]
    public float moveSpeed = 50f;
    public float turnSpeed = 100f;

    private Rigidbody rb;
    
    // Variables to store input
    private float moveInput;
    private float turnInput;

    void Awake()
    {
        // Grabs the Rigidbody from this object (or its children)
        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = GetComponentInChildren<Rigidbody>();
    }

    void Update()
    {
        // 1. Gather Input in Update
        // GetAxis handles WASD and arrow keys automatically, and adds a nice smoothing effect.
        moveInput = Input.GetAxis("Vertical");   // W and S
        turnInput = Input.GetAxis("Horizontal"); // A and D
    }

    void FixedUpdate()
    {
        // 2. Apply Physics in FixedUpdate
        Movement();
    }

    private void Movement()
    {
        // Forward & Backward Movement
        if (Mathf.Abs(moveInput) > 0.05f)
        {
            // Apply force forward/backward
            rb.AddForce(rb.transform.forward * moveInput * moveSpeed, ForceMode.Acceleration);
        }

        // Steering (Turning)
        if (Mathf.Abs(turnInput) > 0.05f)
        {
            // Apply torque around the Y axis (transform.up) to steer
            rb.AddTorque(rb.transform.up * turnInput * turnSpeed, ForceMode.VelocityChange);
        }
    }
}