using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float rollForce = 10f;
    [SerializeField] private float moveSpeed = 8f;

    private Rigidbody2D rb;

    private float moveInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        moveInput = Input.GetAxisRaw("Horizontal");
    }

    private void FixedUpdate()
    {
        rb.AddForce(Vector2.right * (moveInput * moveSpeed), ForceMode2D.Force);
        rb.AddTorque(-moveInput * rollForce, ForceMode2D.Force);
    }
}
