using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BallSlingshot2D : MonoBehaviour
{
    [SerializeField] private Camera aimCamera;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float centerClickRadius = 48f;
    [SerializeField] private float groundCheckDistance = 0.55f;
    [SerializeField] private float launchMultiplier = 5f;
    [SerializeField] private float maxLaunchSpeed = 15f;
    [SerializeField, Range(0.05f, 1f)] private float aimTimeScale = 0.2f;

    [SerializeField] private SpriteRenderer trajectoryDotPrefab;
    [SerializeField, Min(1)] private int dotCount = 18;
    [SerializeField, Min(1)] private int stepsPerDot = 4;

    private SpriteRenderer[] trajectoryDots;

    private Rigidbody2D body;
    private Vector2 dragStart;
    private Vector2 launchVelocity;
    private bool isAiming;
    private bool isSlowingTime;
    private float savedTimeScale;
    private float savedFixedDeltaTime;
    private float dragWorldUnitsPerPixel;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();

        if (aimCamera == null)
            aimCamera = Camera.main;

        CreateTrajectoryDots();
    }

    private void Update()
    {
        if (aimCamera == null)
            return;

        Vector2 mouse = Input.mousePosition;

        if (!isAiming && Input.GetMouseButtonDown(0))
        {
            isAiming = true;
            dragStart = mouse;
            dragWorldUnitsPerPixel = 2f * aimCamera.orthographicSize / aimCamera.pixelHeight;
            launchVelocity = Vector2.zero;

            if (IsAirborne())
            {
                savedTimeScale = Time.timeScale;
                savedFixedDeltaTime = Time.fixedDeltaTime;
                Time.timeScale = savedTimeScale * aimTimeScale;
                Time.fixedDeltaTime = savedFixedDeltaTime * aimTimeScale;
                isSlowingTime = true;
            }
        }

        if (!isAiming)
            return;

        Vector2 pull = (dragStart - mouse) * dragWorldUnitsPerPixel;
        launchVelocity = Vector2.ClampMagnitude(pull * launchMultiplier, maxLaunchSpeed);

        if (Input.GetMouseButtonUp(0))
        {
            if (launchVelocity.sqrMagnitude > 0.01f)
                body.linearVelocity = launchVelocity;

            EndAim();
        }
    }

    private bool IsAirborne()
    {
        if (body.linearVelocity.y > 0.1f)
            return true;

        return Physics2D.Raycast(
            body.position, Vector2.down, groundCheckDistance, groundLayer
        ).collider == null;
    }

    private void EndAim()
    {
        isAiming = false;

        HideTrajectoryDots();

        if (!isSlowingTime)
            return;

        Time.timeScale = savedTimeScale;
        Time.fixedDeltaTime = savedFixedDeltaTime;
        isSlowingTime = false;
    }

    private void OnDisable()
    {
        EndAim();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            EndAim();
    }

    private void CreateTrajectoryDots()
    {
        if (trajectoryDotPrefab == null)
            return;

        trajectoryDots = new SpriteRenderer[dotCount];

        for (int i = 0; i < trajectoryDots.Length; i++)
        {
            trajectoryDots[i] = Instantiate(trajectoryDotPrefab, transform);
            trajectoryDots[i].enabled = false;
        }
    }

    private void LateUpdate()
    {
        if (trajectoryDots == null || !isAiming ||
            launchVelocity.sqrMagnitude <= 0.01f)
        {
            HideTrajectoryDots();
            return;
        }

        Vector2 position = body.position;
        Vector2 velocity = launchVelocity;
        Vector2 gravity = Physics2D.gravity * body.gravityScale;
        float step = isSlowingTime ? savedFixedDeltaTime : Time.fixedDeltaTime;
        float z = body.transform.position.z;

        foreach (SpriteRenderer dot in trajectoryDots)
        {
            for (int i = 0; i < stepsPerDot; i++)
            {
                velocity += gravity * step;
                position += velocity * step;
            }

            dot.transform.position = new Vector3(position.x, position.y, z);
            dot.enabled = true;
        }
    }

    private void HideTrajectoryDots()
    {
        if (trajectoryDots == null)
            return;

        foreach (SpriteRenderer dot in trajectoryDots)
            dot.enabled = false;
    }
}