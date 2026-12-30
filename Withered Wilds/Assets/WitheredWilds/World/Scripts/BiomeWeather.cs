using UnityEngine;

// Regn, snö, glöd eller sporer som följer med spelaren inne i ett område.
// Utanför området slutar det komma nya partiklar.
public class BiomeWeather : MonoBehaviour
{
    // Lämna tom om kameran ska användas
    public Transform player;

    public ParticleSystem weatherParticles;

    // Mitten av området och hur långt ut vädret syns (i meter)
    public Vector3 biomeCenter;
    public float biomeRadius = 300f;

    // Hur högt ovanför spelaren partiklarna börjar
    public float heightAbovePlayer = 10f;

    // Mitt i orkanens öga är det lugnt. Innanför den här radien regnar det inte. 0 = ingen lugn plats
    public Vector3 calmCenter;
    public float calmRadius = 0f;

    private bool weatherIsOver = false;

    private void Start()
    {
        if (player == null && Camera.main != null)
        {
            player = Camera.main.transform;
        }
    }

    private void Update()
    {
        if (player == null || weatherParticles == null)
        {
            return;
        }

        transform.position = player.position + Vector3.up * heightAbovePlayer;

        // Räkna bara avståndet längs marken, inte höjden
        Vector2 playerOnMap = new Vector2(player.position.x, player.position.z);
        Vector2 centerOnMap = new Vector2(biomeCenter.x, biomeCenter.z);
        bool playerIsInside = Vector2.Distance(playerOnMap, centerOnMap) < biomeRadius;

        Vector2 calmCenterOnMap = new Vector2(calmCenter.x, calmCenter.z);
        bool playerIsInCalmPlace = Vector2.Distance(playerOnMap, calmCenterOnMap) < calmRadius;

        ParticleSystem.EmissionModule emission = weatherParticles.emission;
        emission.enabled = playerIsInside && !playerIsInCalmPlace && !weatherIsOver;
    }

    // Anropas när stormen är besegrad
    public void StopWeather()
    {
        weatherIsOver = true;
    }
}
