using UnityEngine;

public class CarController : MonoBehaviour
{
    public float moveSpeed = 50f;
    public float turnSpeed = 100f;

    private Rigidbody rb;
    
    private float moveInput;
    private float turnInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null) rb = GetComponentInChildren<Rigidbody>();
    }

    void Update()
    {
        moveInput = Input.GetAxis("Vertical");   
        turnInput = Input.GetAxis("Horizontal"); 
    }

    void FixedUpdate()
    {
        Movement();
    }

    private void Movement()
    {
        if (Mathf.Abs(moveInput) > 0.05f)
        {
            rb.AddForce(rb.transform.forward * moveInput * moveSpeed, ForceMode.Acceleration);
        }

        if (Mathf.Abs(turnInput) > 0.05f)
        {
            rb.AddTorque(rb.transform.up * turnInput * turnSpeed, ForceMode.VelocityChange);
        }
    }
}