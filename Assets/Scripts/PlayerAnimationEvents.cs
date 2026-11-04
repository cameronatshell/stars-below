using UnityEngine;

/// <summary>
/// Receives Starter Assets humanoid <see cref="AnimationEvent"/> callbacks (<c>OnFootstep</c>,
/// <c>OnLand</c>) that remain baked into clips such as Run_N and Walk_N after
/// <c>ThirdPersonController</c> was removed. Add this to the same GameObject as the character
/// <see cref="Animator"/> (e.g. PlayerArmature) so Unity stops logging missing-receiver warnings;
/// optional clips are played through <see cref="AudioManager.PlaySfx"/>.
/// </summary>
public class PlayerAnimationEvents : MonoBehaviour
{
    [Header("Audio")]
    [Tooltip("One clip is chosen at random for each footstep event.")]
    [SerializeField] private AudioClip[] footstepClips;

    [Tooltip("Played when a land animation event fires.")]
    [SerializeField] private AudioClip landClip;

    [Range(0f, 1f)]
    [SerializeField] private float footstepVolume = 0.5f;

    [Range(0f, 1f)]
    [SerializeField] private float landVolume = 0.7f;

    public void OnFootstep(AnimationEvent animationEvent)
    {
        if (animationEvent.animatorClipInfo.weight <= 0.5f)
            return;

        if (footstepClips == null || footstepClips.Length == 0)
            return;

        AudioClip clip = footstepClips[Random.Range(0, footstepClips.Length)];
        if (clip == null || AudioManager.Instance == null)
            return;

        AudioManager.Instance.PlaySfx(clip, footstepVolume);
    }

    public void OnLand(AnimationEvent animationEvent)
    {
        if (animationEvent.animatorClipInfo.weight <= 0.5f)
            return;

        if (landClip == null || AudioManager.Instance == null)
            return;

        AudioManager.Instance.PlaySfx(landClip, landVolume);
    }
}
