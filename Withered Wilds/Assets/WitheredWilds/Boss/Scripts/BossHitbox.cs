using UnityEngine;

// Lägg skriptet på en del av bossen som ska göra skada, till exempel Head eller Tail6.
// Delen behöver en collider med Is Trigger ikryssat och en Rigidbody med Is Kinematic ikryssat.
public class BossHitbox : MonoBehaviour
{
    // Dra hit bossen, som har skriptet BossAttackTester
    public BossAttackTester boss;


    private void OnTriggerStay(Collider other)
    {
        // Bara spelaren ska ta skada
        if (other.CompareTag("Player") == false)
        {
            return;
        }

        // Att nudda bossen är ofarligt när den inte attackerar
        if (boss.isDangerousNow == false)
        {
            return;
        }

        // Här ska du anropa spelarens egen metod för skada.
        // Ge spelaren en kort stund utan skada efter en träff, annars blir det skada varje bildruta.
        Debug.Log("Spelaren blev träffad av " + gameObject.name);
    }
}
