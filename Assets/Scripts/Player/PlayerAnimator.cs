using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAnimator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;

    [Header("Locomotion Parameter Names")]
    [SerializeField] private string moveXParameter = "MoveX";
    [SerializeField] private string moveZParameter = "MoveZ";
    [SerializeField] private string speedParameter = "Speed";
    [SerializeField] private string isMovingParameter = "IsMoving";
    [SerializeField] private string isSprintingParameter = "IsSprinting";

    [Header("Jump Parameter Names")]
    [SerializeField] private string jumpParameter = "Jump";
    [SerializeField] private string isGroundedParameter = "IsGrounded";

    [Header("Dive Roll Parameter Names")]
    [SerializeField] private string diveRollParameter = "DiveRoll";
    [SerializeField] private string isDiveRollingParameter = "IsDiveRolling";

    [Header("Locomotion Speed Values")]
    [SerializeField] private float idleSpeedValue = 0f;
    [SerializeField] private float walkSpeedValue = 0.5f;
    [SerializeField] private float sprintSpeedValue = 1f;

    [Header("Animation Smoothing")]
    [SerializeField] private float dampSpeed = 12f;

    private int moveXHash;
    private int moveZHash;
    private int speedHash;
    private int isMovingHash;
    private int isSprintingHash;
    private int jumpHash;
    private int isGroundedHash;
    private int diveRollHash;
    private int isDiveRollingHash;

    private float currentMoveX;
    private float currentMoveZ;
    private float currentSpeed;

    public Animator UnityAnimator => animator;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        moveXHash = Animator.StringToHash(moveXParameter);
        moveZHash = Animator.StringToHash(moveZParameter);
        speedHash = Animator.StringToHash(speedParameter);
        isMovingHash = Animator.StringToHash(isMovingParameter);
        isSprintingHash = Animator.StringToHash(isSprintingParameter);

        jumpHash = Animator.StringToHash(jumpParameter);
        isGroundedHash = Animator.StringToHash(isGroundedParameter);

        diveRollHash = Animator.StringToHash(diveRollParameter);
        isDiveRollingHash = Animator.StringToHash(isDiveRollingParameter);
    }

    public void UpdateLocomotion(Vector2 moveInput, bool isSprinting)
    {
        if (animator == null)
            return;

        bool isMoving = moveInput.sqrMagnitude > 0.01f;

        Vector2 clampedInput = Vector2.ClampMagnitude(moveInput, 1f);

        float locomotionValue = idleSpeedValue;

        if (isMoving)
        {
            locomotionValue = isSprinting ? sprintSpeedValue : walkSpeedValue;
        }

        float targetMoveX = clampedInput.x * locomotionValue;
        float targetMoveZ = clampedInput.y * locomotionValue;
        float targetSpeed = locomotionValue;

        if (!isMoving)
        {
            targetMoveX = 0f;
            targetMoveZ = 0f;
            targetSpeed = idleSpeedValue;
        }

        float t = 1f - Mathf.Exp(-dampSpeed * Time.deltaTime);

        currentMoveX = Mathf.Lerp(currentMoveX, targetMoveX, t);
        currentMoveZ = Mathf.Lerp(currentMoveZ, targetMoveZ, t);
        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, t);

        animator.SetFloat(moveXHash, currentMoveX);
        animator.SetFloat(moveZHash, currentMoveZ);
        animator.SetFloat(speedHash, currentSpeed);
        animator.SetBool(isMovingHash, isMoving);
        animator.SetBool(isSprintingHash, isSprinting && isMoving);
    }

    public void SetJumpTrigger()
    {
        if (animator == null)
            return;

        animator.ResetTrigger(diveRollHash);
        animator.SetTrigger(jumpHash);
    }

    public void SetDiveRollTrigger()
    {
        if (animator == null)
            return;

        animator.ResetTrigger(jumpHash);
        animator.SetTrigger(diveRollHash);
    }

    public void SetGrounded(bool isGrounded)
    {
        if (animator == null)
            return;

        animator.SetBool(isGroundedHash, isGrounded);
    }

    public void SetDiveRolling(bool isDiveRolling)
    {
        if (animator == null)
            return;

        animator.SetBool(isDiveRollingHash, isDiveRolling);
    }

    public void ResetLocomotion()
    {
        if (animator == null)
            return;

        currentMoveX = 0f;
        currentMoveZ = 0f;
        currentSpeed = 0f;

        animator.SetFloat(moveXHash, 0f);
        animator.SetFloat(moveZHash, 0f);
        animator.SetFloat(speedHash, 0f);
        animator.SetBool(isMovingHash, false);
        animator.SetBool(isSprintingHash, false);
    }
}