using UnityEngine;

// Skattkista som öppnas när spelaren går fram till den.
// Spelaren måste ha taggen "Player".
public class TreasureChest : MonoBehaviour
{
    // De två modellerna är barn till kistan
    public GameObject closedModel;
    public GameObject openModel;

    // Ljudet får vara tomt
    public AudioClip openSound;

    // Det som ligger i kistan. Skapas när den öppnas. Får vara tom
    public GameObject rewardPrefab;

    public bool isOpen = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Open();
        }
    }

    public void Open()
    {
        if (isOpen)
        {
            return;
        }

        isOpen = true;
        closedModel.SetActive(false);
        openModel.SetActive(true);

        if (openSound != null)
        {
            AudioSource.PlayClipAtPoint(openSound, transform.position);
        }

        if (rewardPrefab != null)
        {
            Instantiate(rewardPrefab, transform.position + Vector3.up, Quaternion.identity);
        }
    }
}
