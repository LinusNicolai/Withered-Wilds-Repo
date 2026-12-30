using System.Collections;
using UnityEngine;

// Visar bossens alla animationer i tur och ordning. Används bara i testscenen.
public class BossShowcase : MonoBehaviour
{
    public Animator animator;

    // Texten ovanför bossen som visar vad som spelas. Får vara tom
    public TextMesh nameText;

    private void Start()
    {
        // Bossens egen hjärna ska inte störa
        BiomeBoss biomeBoss = GetComponent<BiomeBoss>();

        if (biomeBoss != null)
        {
            biomeBoss.enabled = false;
        }

        StartCoroutine(ShowAgainAndAgain());
    }

    private IEnumerator ShowAgainAndAgain()
    {
        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;

        while (true)
        {
            foreach (AnimationClip clip in clips)
            {
                if (nameText != null)
                {
                    nameText.text = gameObject.name + "\n" + clip.name;
                }

                animator.CrossFadeInFixedTime(clip.name, 0.2f, 0, 0f);

                yield return new WaitForSeconds(Mathf.Max(clip.length, 2.5f));
            }
        }
    }
}
