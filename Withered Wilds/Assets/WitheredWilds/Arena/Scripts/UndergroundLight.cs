using UnityEngine;

// Släcker solen när spelaren är nere i arenan, annars lyser den rakt igenom marken.
// Skriptet ligger på solen.
[RequireComponent(typeof(Light))]
public class UndergroundLight : MonoBehaviour
{
    // Lämna tom om kameran ska användas
    public Transform player;

    // Under den här höjden är man under jorden (i meter)
    public float undergroundHeight = -100f;

    private Light sunLight;

    private void Awake()
    {
        sunLight = GetComponent<Light>();
    }

    private void Update()
    {
        if (player == null && Camera.main != null)
        {
            player = Camera.main.transform;
        }

        if (player != null)
        {
            sunLight.enabled = player.position.y > undergroundHeight;
        }
    }
}
