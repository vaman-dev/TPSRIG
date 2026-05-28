using UnityEngine;

[RequireComponent(typeof(Animator))]
public class RootMotionRelay : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerController playerController;

    [Header("Root Motion")]
    [SerializeField] private bool useRootMotionMovement = true;
    [SerializeField] private bool useRootMotionRotation = false;
    [SerializeField] private bool ignoreRootMotionY = true;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (playerController == null)
            playerController = GetComponentInParent<PlayerController>();

        if (animator != null)
            animator.applyRootMotion = true;
    }

    private void OnAnimatorMove()
    {
        if (!useRootMotionMovement)
            return;

        if (animator == null || playerController == null)
            return;

        Vector3 deltaPosition = animator.deltaPosition;

        if (ignoreRootMotionY)
            deltaPosition.y = 0f;

        playerController.ApplyRootMotionMovement(deltaPosition);

        if (useRootMotionRotation)
            playerController.ApplyRootMotionRotation(animator.deltaRotation);
    }
}