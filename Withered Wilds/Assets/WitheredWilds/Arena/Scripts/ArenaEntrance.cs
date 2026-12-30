using UnityEngine;

// Flyttar spelaren ner till arenan när hen går in i objektets collider, och väcker bossen.
// Objektet behöver en collider med Is Trigger ikryssat.
public class ArenaEntrance : MonoBehaviour
{
    // Ett tomt objekt i arenans ingång, där spelaren ska hamna
    public Transform arenaStartPoint;

    // Bossen är avstängd tills spelaren kommer. Får vara tom
    public GameObject boss;

    private void OnTriggerEnter(Collider other)
    {
        // Bara spelaren ska flyttas
        if (other.CompareTag("Player") == false)
        {
            return;
        }

        CharacterController controller = other.GetComponent<CharacterController>();

        // En Character Controller måste stängas av en kort stund, annars går det inte att flytta spelaren
        if (controller != null)
        {
            controller.enabled = false;
        }

        other.transform.position = arenaStartPoint.position;
        other.transform.rotation = arenaStartPoint.rotation;

        if (controller != null)
        {
            controller.enabled = true;
        }

        if (boss != null)
        {
            boss.SetActive(true);
        }
    }
}
