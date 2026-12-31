using UnityEngine;

// Fotsteg, hopp, landning och rullning
public class PlayerModelSounds : MonoBehaviour
{
    public AudioSource audioSource;
    public Animator animator;

    public AudioClip[] footstepSounds;
    public AudioClip[] jumpSounds;
    public AudioClip[] landSounds;
    public AudioClip[] dodgeSounds;

    private int lastStepNumber = -1;

    private void Update()
    {
        AnimatorStateInfo currentAnimation = animator.GetCurrentAnimatorStateInfo(0);

        if (currentAnimation.IsName("Move"))
        {
            CheckFootstep(currentAnimation, 0.6f);
        }
        else if (currentAnimation.IsName("Crouch_Walk"))
        {
            CheckFootstep(currentAnimation, 0.2f);
        }
        else
        {
            lastStepNumber = -1;
        }
    }

    // Varje varv i animationen är två steg: vänster fot i början och höger fot i mitten
    private void CheckFootstep(AnimatorStateInfo currentAnimation, float volume)
    {
        int stepNumber = Mathf.FloorToInt(currentAnimation.normalizedTime * 2f);

        if (stepNumber == lastStepNumber)
        {
            return;
        }

        lastStepNumber = stepNumber;
        PlayRandomSound(footstepSounds, volume);
    }

    public void PlayJump()
    {
        PlayRandomSound(jumpSounds, 0.7f);
    }

    public void PlayLand()
    {
        PlayRandomSound(landSounds, 0.7f);
    }

    public void PlayDodge()
    {
        PlayRandomSound(dodgeSounds, 0.8f);
    }

    private void PlayRandomSound(AudioClip[] sounds, float volume)
    {
        if (audioSource == null || sounds == null || sounds.Length == 0)
        {
            return;
        }

        int soundNumber = Random.Range(0, sounds.Length);

        // Lite olika tonhöjd varje gång gör att det inte låter upprepat
        audioSource.pitch = Random.Range(0.94f, 1.06f);
        audioSource.PlayOneShot(sounds[soundNumber], volume);
    }
}
