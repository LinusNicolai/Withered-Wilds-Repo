using UnityEngine;

// Ligger på den osynliga kulan runt boss-ytan. Bossen vaknar när spelaren går in.
// Spelaren måste ha taggen "Player".
public class BiomeBossArea : MonoBehaviour
{
    public BiomeBoss boss;

    // Åskörnens strid startas av skriptet StormEntrance i stället
    public bool startsTheFight = true;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && boss != null && startsTheFight)
        {
            boss.StartFight(other.transform);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && boss != null && startsTheFight)
        {
            boss.StopFight();
        }
    }
}
