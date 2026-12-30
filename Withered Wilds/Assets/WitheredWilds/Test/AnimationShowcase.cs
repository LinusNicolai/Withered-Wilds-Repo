using System.Collections;
using UnityEngine;

// Visar djurets alla animationer i tur och ordning. Används bara i testscenen.
public class AnimationShowcase : MonoBehaviour
{
    public AnimalAnimation animalAnimation;

    // Texten ovanför djuret som visar vad som spelas. Får vara tom
    public TextMesh nameText;

    public float secondsPerAnimation = 3f;

    private Animator animator;

    private void Start()
    {
        animator = animalAnimation.animator;

        // Djuret står still här, så farten bestäms av det här skriptet i stället
        animalAnimation.enabled = false;

        StartCoroutine(ShowAgainAndAgain());
    }

    private IEnumerator ShowAgainAndAgain()
    {
        AnimalDeath[] allDeaths = { AnimalDeath.Hammer, AnimalDeath.Sword, AnimalDeath.Spear, AnimalDeath.Arrow, AnimalDeath.Effect };
        int deathNumber = 0;

        // Vänta lite olika länge, så att alla djur inte låter samtidigt
        yield return new WaitForSeconds(Random.Range(0f, 2f));

        while (true)
        {
            ShowSpeed("Idle", 0f);
            yield return new WaitForSeconds(secondsPerAnimation);

            ShowSpeed("Walk", animalAnimation.walkSpeed);
            yield return new WaitForSeconds(secondsPerAnimation);

            ShowSpeed("Run", animalAnimation.runSpeed);
            yield return new WaitForSeconds(secondsPerAnimation);

            ShowSpeed("Attack", 0f);
            animalAnimation.Attack();
            yield return new WaitForSeconds(secondsPerAnimation);

            ShowText("Attack 2");
            animalAnimation.AttackTwo();
            yield return new WaitForSeconds(secondsPerAnimation);

            ShowText("Hit");
            animalAnimation.GetHit();
            yield return new WaitForSeconds(2f);

            AnimalDeath causeOfDeath = allDeaths[deathNumber];
            ShowText("Die: " + causeOfDeath);
            animalAnimation.Die(causeOfDeath);
            yield return new WaitForSeconds(8f);

            // Väck djuret igen och visa ett annat dödsfall nästa varv
            deathNumber = (deathNumber + 1) % allDeaths.Length;
            animalAnimation.isDead = false;
            animator.Play("Idle");
        }
    }

    private void ShowSpeed(string animationName, float speed)
    {
        ShowText(animationName);
        animator.SetFloat("Speed", speed);
    }

    private void ShowText(string animationName)
    {
        if (nameText != null)
        {
            nameText.text = gameObject.name + "\n" + animationName;
        }
    }
}
