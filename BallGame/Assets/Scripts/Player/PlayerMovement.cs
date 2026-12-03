using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    //Èû
    [SerializeField] private float rollForce = 10f;
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float jumpForce = 5f;

    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D rb;

    private float moveInput;

    private bool isJump;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        moveInput = Input.GetAxisRaw("Horizontal");

        if (Input.GetKeyDown(KeyCode.Space))
        {
            isJump= true;
        }
    }

    private void FixedUpdate()
    {
        //ÁÂ¿ìÀÌµ¿ ¹× È¸Àü
        rb.AddForce(Vector2.right * (moveInput * moveSpeed), ForceMode2D.Force);
        rb.AddTorque(-moveInput * rollForce, ForceMode2D.Force);

        if (isJump)
        {
            isJump = false;

            bool isGrounded = Physics2D.Raycast(
                rb.position, Vector2.down, 0.92f, groundLayer
            ).collider != null;

            if (isGrounded && rb.linearVelocityY <= 0.1f)
            {
                rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
            }
        }
    }
}
