using UnityEngine;

// Sitter på träd, stockar, stenar och kristaller som spelaren ska kunna hugga.
// Yxan eller hackan anropar TakeHit när den träffar.
public class Harvestable : MonoBehaviour
{
    // Vilket material man får: "Wood", "Stone" eller "Crystal"
    public string materialName = "Wood";

    // Hur många slag som är kvar innan den går sönder
    public int hitsLeft = 5;

    // Det som ramlar ut när den går sönder
    public GameObject pickupPrefab;
    public int pickupAmount = 2;

    public void TakeHit(int damage)
    {
        hitsLeft = hitsLeft - damage;

        if (hitsLeft <= 0)
        {
            Break();
        }
    }

    private void Break()
    {
        if (pickupPrefab != null)
        {
            for (int pickupNumber = 0; pickupNumber < pickupAmount; pickupNumber++)
            {
                // Lägg sakerna lite utspridda runt platsen
                Vector2 randomOffset = Random.insideUnitCircle * 1.2f;
                Vector3 pickupPosition = transform.position + new Vector3(randomOffset.x, 0.3f, randomOffset.y);

                Instantiate(pickupPrefab, pickupPosition, Quaternion.identity);
            }
        }

        Destroy(gameObject);
    }
}
