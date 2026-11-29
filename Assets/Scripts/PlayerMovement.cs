using UnityEngine;

/// <summary>
/// Simple smooth WASD Rigidbody movement for the rolling sphere player.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    public float acceleration = 10f;

    private Rigidbody rb;
    private Vector3 moveInput;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        moveInput = new Vector3(horizontal, 0f, vertical);
        if (moveInput.magnitude > 1f)
        {
            moveInput.Normalize();
        }
    }

    void FixedUpdate()
    {
        Vector3 targetVelocity = moveInput * moveSpeed;
        Vector3 currentHorizontal = new Vector3(rb.velocity.x, 0f, rb.velocity.z);
        Vector3 smoothVelocity = Vector3.Lerp(currentHorizontal, targetVelocity, acceleration * Time.fixedDeltaTime);
        Vector3 velocityChange = smoothVelocity - currentHorizontal;

        rb.AddForce(velocityChange, ForceMode.VelocityChange);
    }
}
