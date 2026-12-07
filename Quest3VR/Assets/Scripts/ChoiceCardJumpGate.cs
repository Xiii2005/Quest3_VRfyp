using Oculus.Interaction.Input;
using Oculus.Interaction.Locomotion;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ChoiceCardJumpGate : MonoBehaviour
{
    public LocomotionActionsBroadcaster jumpBroadcaster;
    public ChoiceCard[] cards;

    private bool jumpRequested;

    public void RequestJump()
    {
        if (isActiveAndEnabled && !RightHandHoldsCard())
            jumpRequested = true;
    }

    private void LateUpdate()
    {
        if (!jumpRequested) return;
        jumpRequested = false;

        // Check after grab processing, including a grab begun on this frame.
        if (jumpBroadcaster != null && !RightHandHoldsCard())
            jumpBroadcaster.Jump();
    }

    private bool RightHandHoldsCard()
    {
        if (cards == null) return false;

        foreach (var card in cards)
        {
            if (card != null && card.IsHeldByController(Handedness.Right))
                return true;
        }

        return false;
    }

    private void OnDisable()
    {
        jumpRequested = false;
    }
}
