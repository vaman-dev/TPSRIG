using UnityEngine;

public class PlayerDiveRollState : IPlayerState
{
    private readonly PlayerController player;

    private float stateTimer;

    public PlayerDiveRollState(PlayerController player)
    {
        this.player = player;
    }

    public void Enter()
    {
        stateTimer = 0f;

        player.IgnoreHorizontalRootMotionForFrames(1);

        if (player.PlayerAnimator != null)
        {
            player.PlayerAnimator.SetDiveRollTrigger();
            player.PlayerAnimator.SetDiveRolling(true);
        }

        player.StartDiveRoll();
    }

    public void Tick()
    {
        stateTimer += Time.deltaTime;

        Vector2 moveInput = player.InputReader.Move;

        bool isMoving = moveInput.sqrMagnitude > 0.01f;
        bool isSprinting = player.InputReader.SprintHeld && isMoving;

        if (isMoving)
        {
            player.RotateTowardsCameraForward();
        }

        if (player.PlayerAnimator != null)
        {
            player.PlayerAnimator.UpdateLocomotion(moveInput, isSprinting);
        }

        if (stateTimer >= player.MinDiveRollStateTime && player.IsGrounded)
        {
            player.ChangeState(PlayerStateId.Locomotion);
        }
    }

    public void Exit()
    {
        if (player.PlayerAnimator != null)
        {
            player.PlayerAnimator.SetDiveRolling(false);
        }
    }
}