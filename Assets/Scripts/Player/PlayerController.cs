using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInputReader inputReader;
    [SerializeField] private PlayerAnimator playerAnimator;
    [SerializeField] private Transform cameraTransform;

    [Header("Rotation")]
    [SerializeField] private float rotationSharpness = 18f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheckPoint;
    [SerializeField] private float groundCheckRadius = 0.25f;
    [SerializeField] private float groundCheckVerticalOffset = 0.05f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 1.4f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float minJumpStateTime = 0.15f;
    [SerializeField] private float groundIgnoreTimeAfterJump = 0.12f;
    [SerializeField] private float jumpRetriggerBlockTime = 0.25f;

    [Header("Dive Roll")]
    [SerializeField] private float diveRollInputWindow = 0.5f;
    [SerializeField] private float minDiveRollInputDelay = 0.08f;
    [SerializeField] private float minDiveRollStateTime = 0.9f;
    [SerializeField] private float diveStartDownwardVelocity = -3f;

    [Header("Gravity")]
    [SerializeField] private float gravity = -25f;
    [SerializeField] private float groundedGravity = -2f;

    private CharacterController characterController;
    private PlayerStateMachine stateMachine;

    private float verticalVelocity;
    private float coyoteTimer;
    private float groundIgnoreTimer;
    private float nextAllowedJumpTime;
    private float lastJumpStartTime;

    private bool isGrounded;
    private bool jumpConsumed;
    private bool jumpInputLocked;
    private bool diveRollConsumed;
    private int ignoreHorizontalRootMotionFrames;


    public PlayerInputReader InputReader => inputReader;
    public PlayerAnimator PlayerAnimator => playerAnimator;
    public CharacterController CharacterController => characterController;
    public Transform CameraTransform => cameraTransform;

    public bool IsGrounded => isGrounded;
    public float MinJumpStateTime => minJumpStateTime;
    public float MinDiveRollStateTime => minDiveRollStateTime;

  
   
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        if (inputReader == null)
            inputReader = GetComponent<PlayerInputReader>();

        if (playerAnimator == null)
            playerAnimator = GetComponentInChildren<PlayerAnimator>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        stateMachine = new PlayerStateMachine();

        stateMachine.RegisterState(PlayerStateId.Locomotion, new PlayerLocomotionState(this));
        stateMachine.RegisterState(PlayerStateId.Jump, new PlayerJumpState(this));
        stateMachine.RegisterState(PlayerStateId.DiveRoll, new PlayerDiveRollState(this));
    }

    private void Start()
    {
        RefreshGroundCheck();

        if (isGrounded)
            coyoteTimer = coyoteTime;

        if (playerAnimator != null)
            playerAnimator.SetGrounded(isGrounded);

        stateMachine.ChangeState(PlayerStateId.Locomotion);
    }

    private void Update()
    {
        stateMachine.Tick();
    }

    private void LateUpdate()
    {
        UpdateGroundIgnoreTimer();
        RefreshGroundCheck();
        UpdateCoyoteTimer();
        UpdateJumpInputLock();

        if (playerAnimator != null)
            playerAnimator.SetGrounded(isGrounded);
    }

    public void ChangeState(PlayerStateId stateId)
    {
        stateMachine.ChangeState(stateId);
    }

    public bool CanJump()
    {
        if (Time.time < nextAllowedJumpTime)
            return false;

        if (jumpInputLocked)
            return false;

        if (jumpConsumed)
            return false;

        if (coyoteTimer <= 0f)
            return false;

        return true;
    }

    public bool CanStartDiveRoll()
    {
        if (diveRollConsumed)
            return false;

        if (isGrounded)
            return true;

        if (!jumpConsumed)
            return false;

        float timeSinceJump = Time.time - lastJumpStartTime;

        if (timeSinceJump < minDiveRollInputDelay)
            return false;

        if (timeSinceJump > diveRollInputWindow)
            return false;

        return true;
    }

    public void StartJump()
    {
        jumpConsumed = true;
        jumpInputLocked = true;

        nextAllowedJumpTime = Time.time + jumpRetriggerBlockTime;
        lastJumpStartTime = Time.time;

        coyoteTimer = 0f;
        groundIgnoreTimer = groundIgnoreTimeAfterJump;

        verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        isGrounded = false;

        if (playerAnimator != null)
            playerAnimator.SetGrounded(false);
    }

    public void StartDiveRoll()
    {
        diveRollConsumed = true;
        jumpInputLocked = true;

        coyoteTimer = 0f;

        if (verticalVelocity > diveStartDownwardVelocity)
            verticalVelocity = diveStartDownwardVelocity;

        isGrounded = false;

        if (playerAnimator != null)
        {
            playerAnimator.SetGrounded(false);
            playerAnimator.SetDiveRolling(true);
        }
    }

    public void RotateTowardsCameraForward()
    {
        if (cameraTransform == null)
            return;

        Vector3 forward = cameraTransform.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(forward.normalized);
        float t = 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime);

        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, t);
    }

    public Vector3 GetCameraRelativeMoveDirection(Vector2 input)
    {
        if (input.sqrMagnitude < 0.01f)
            return Vector3.zero;

        if (cameraTransform == null)
        {
            Vector3 fallbackDirection = transform.right * input.x + transform.forward * input.y;
            fallbackDirection.y = 0f;
            return fallbackDirection.normalized;
        }

        Vector3 cameraForward = cameraTransform.forward;
        Vector3 cameraRight = cameraTransform.right;

        cameraForward.y = 0f;
        cameraRight.y = 0f;

        cameraForward.Normalize();
        cameraRight.Normalize();

        Vector3 moveDirection = cameraRight * input.x + cameraForward * input.y;
        moveDirection.y = 0f;

        if (moveDirection.sqrMagnitude < 0.01f)
            return Vector3.zero;

        return moveDirection.normalized;
    }

    public void IgnoreHorizontalRootMotionForFrames(int frameCount)
    {
        ignoreHorizontalRootMotionFrames = Mathf.Max(ignoreHorizontalRootMotionFrames, frameCount);
    }
    public void ApplyRootMotionMovement(Vector3 rootMotionDelta)
    {
        ApplyGravity();

        rootMotionDelta.y = 0f;

        if (ignoreHorizontalRootMotionFrames > 0)
        {
            ignoreHorizontalRootMotionFrames--;
            rootMotionDelta.x = 0f;
            rootMotionDelta.z = 0f;
        }

        Vector3 gravityDelta = Vector3.up * verticalVelocity * Time.deltaTime;

        characterController.Move(rootMotionDelta + gravityDelta);
    }

    public void ApplyRootMotionRotation(Quaternion rootMotionRotation)
    {
        transform.rotation *= rootMotionRotation;
    }

    private void ApplyGravity()
    {
        if (isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = groundedGravity;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }
    }

    private void UpdateGroundIgnoreTimer()
    {
        if (groundIgnoreTimer > 0f)
            groundIgnoreTimer -= Time.deltaTime;
    }

    private void RefreshGroundCheck()
    {
        if (groundIgnoreTimer > 0f)
        {
            isGrounded = false;
            return;
        }

        Vector3 checkPosition = GetGroundCheckPosition();

        isGrounded = Physics.CheckSphere(
            checkPosition,
            groundCheckRadius,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );
    }

    private Vector3 GetGroundCheckPosition()
    {
        if (groundCheckPoint != null)
            return groundCheckPoint.position;

        return transform.position + Vector3.up * groundCheckVerticalOffset;
    }

    private void UpdateCoyoteTimer()
    {
        if (isGrounded && verticalVelocity <= 0f)
        {
            coyoteTimer = coyoteTime;
            jumpConsumed = false;
            diveRollConsumed = false;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;

            if (coyoteTimer < 0f)
                coyoteTimer = 0f;
        }
    }

    private void UpdateJumpInputLock()
    {
        if (inputReader == null)
            return;

        if (inputReader.JumpReleasedThisFrame || !inputReader.JumpHeld)
        {
            jumpInputLocked = false;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 checkPosition;

        if (groundCheckPoint != null)
            checkPosition = groundCheckPoint.position;
        else
            checkPosition = transform.position + Vector3.up * groundCheckVerticalOffset;

        Gizmos.DrawWireSphere(checkPosition, groundCheckRadius);
    }
}
