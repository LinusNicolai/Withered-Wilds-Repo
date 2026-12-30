using UnityEngine;

// Lägg det här skriptet på brasan, facklan, eldräven eller eldhammaren.
// Skriptet letar upp alla punkter som heter något med FirePoint och tänder eld på dem.
public class FireSpawner : MonoBehaviour
{
    public GameObject firePrefab;

    // Hur hög elden är i meter
    public float fireSize = 1f;

    // Hur stora de små eldarna är jämfört med den stora. 0.5 = hälften
    public float smallFireSize = 0.5f;

    // Hur långt framför och bakom punkten elden brinner. 0 = bara en eld på varje punkt
    public float fireDepth = 0f;

    // Hur mycket den främre elden syns. Lågt värde = man ser veden igenom elden
    public float frontFireOpacity = 0.6f;


    void Start()
    {
        Transform[] allChildren = GetComponentsInChildren<Transform>();

        foreach (Transform child in allChildren)
        {
            if (child.name.StartsWith("FirePoint_Small"))
            {
                CreateFire(child, fireSize * smallFireSize, 0.07f, 1f);
            }
            else if (child.name.StartsWith("FirePoint"))
            {
                CreateBigFire(child);
            }
        }
    }


    // En stor eld har en låga bakom och en framför, så att den brinner runt om
    void CreateBigFire(Transform firePoint)
    {
        CreateFire(firePoint, fireSize, -fireDepth, 1f);

        if (fireDepth > 0f)
        {
            CreateFire(firePoint, fireSize * 0.92f, fireDepth, frontFireOpacity);
        }
    }


    void CreateFire(Transform firePoint, float size, float distanceTowardsCamera, float opacity)
    {
        GameObject newFire = Instantiate(firePrefab, firePoint.position, Quaternion.identity);

        // Storleken sätts innan elden får en förälder, så att den blir rätt i meter
        newFire.transform.localScale = new Vector3(size, size, size);
        newFire.transform.SetParent(firePoint, true);

        FireAnimation fireAnimation = newFire.GetComponent<FireAnimation>();
        fireAnimation.distanceTowardsCamera = distanceTowardsCamera;
        fireAnimation.fireOpacity = opacity;
    }
}
