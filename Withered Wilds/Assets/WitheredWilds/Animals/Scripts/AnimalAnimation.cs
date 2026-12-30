using UnityEngine;

// Vad djuret dog av. Det bestämmer hur det faller
public enum AnimalDeath
{
    Hammer,
    Sword,
    Spear,
    Arrow,
    Effect
}

// Byter mellan stå still, gå och spring av sig självt.
// Skriptet mäter hur fort djuret flyttas, så din egen kod behöver bara flytta djuret.
// Så här använder du det från ett annat skript:
//     animalAnimation.Attack();
//     animalAnimation.AttackTwo();
//     animalAnimation.GetHit();
//     animalAnimation.Die(AnimalDeath.Sword);
public class AnimalAnimation : MonoBehaviour
{
    public Animator animator;

    // Djurets ljud. Får vara tom
    public AnimalSounds animalSounds;

    // Det som skapas vid den andra attacken, till exempel en eldboll. Får vara tom
    public AnimalAttackEffect attackTwoEffect;

    // Hastigheterna som animationerna är gjorda för (meter per sekund)
    public float walkSpeed = 0.7f;
    public float runSpeed = 4.5f;

    public bool isDead = false;

    private Vector3 lastPosition;
    private float currentSpeed = 0f;

    private void Start()
    {
        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        if (animator == null || isDead)
        {
            return;
        }

        MeasureSpeed();

        animator.SetFloat("Speed", currentSpeed);
        animator.SetFloat("StepRate", CalculateStepRate());
    }

    // Räknar ut hur många meter per sekund djuret flyttas längs marken
    private void MeasureSpeed()
    {
        if (Time.deltaTime <= 0f)
        {
            return;
        }

        Vector3 movement = transform.position - lastPosition;
        movement.y = 0f;
        lastPosition = transform.position;

        float measuredSpeed = movement.magnitude / Time.deltaTime;

        // Jämna ut farten, så att animationen inte hoppar fram och tillbaka
        currentSpeed = Mathf.Lerp(currentSpeed, measuredSpeed, 10f * Time.deltaTime);
    }

    // Spelar stegen snabbare eller långsammare, så att fötterna inte glider mot marken
    private float CalculateStepRate()
    {
        float runLimit = (walkSpeed + runSpeed) / 2f;
        float clipSpeed = walkSpeed;

        if (currentSpeed > runLimit)
        {
            clipSpeed = runSpeed;
        }

        return Mathf.Clamp(currentSpeed / clipSpeed, 0.6f, 2f);
    }

    public void Attack()
    {
        if (isDead)
        {
            return;
        }

        animator.SetTrigger("Attack");

        if (animalSounds != null)
        {
            animalSounds.PlayAttack();
        }
    }

    // Djurets andra attack, till exempel lejonets eldboll
    public void AttackTwo()
    {
        if (isDead)
        {
            return;
        }

        animator.SetTrigger("AttackTwo");

        if (animalSounds != null)
        {
            animalSounds.PlayAttackTwo();
        }

        if (attackTwoEffect != null)
        {
            attackTwoEffect.Play();
        }
    }

    // Väljer en av de två attackerna
    public void RandomAttack()
    {
        if (Random.value < 0.5f)
        {
            Attack();
        }
        else
        {
            AttackTwo();
        }
    }

    // Bara vargarna har den här rörelsen
    public void Howl()
    {
        if (isDead)
        {
            return;
        }

        animator.SetTrigger("Howl");

        if (animalSounds != null)
        {
            animalSounds.PlayHowl();
        }
    }

    public void GetHit()
    {
        if (isDead)
        {
            return;
        }

        animator.SetTrigger("Hit");

        if (animalSounds != null)
        {
            animalSounds.PlayHurt();
        }
    }

    public void Die(AnimalDeath causeOfDeath)
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        animator.SetInteger("DeathNumber", (int)causeOfDeath);
        animator.SetTrigger("Die");

        if (animalSounds != null)
        {
            animalSounds.PlayDeath();
        }
    }
}
