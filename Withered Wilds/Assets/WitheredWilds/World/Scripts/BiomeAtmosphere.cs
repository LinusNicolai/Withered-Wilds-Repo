using UnityEngine;

// Hur ett område ska kännas: dimma, himmelsljus och sol
[System.Serializable]
public class BiomeLook
{
    public string biomeName;

    // Mitten av området och ungefär hur stort det är (i meter)
    public Vector3 center;
    public float radius = 300f;

    public Color fogColor = Color.white;
    public float fogDensity = 0.0006f;

    public Color skyLightColor = Color.gray;
    public Color groundLightColor = Color.gray;

    public Color sunColor = Color.white;
    public float sunIntensity = 1.2f;
}

// Byter dimma och ljus mjukt när spelaren går mellan områdena.
// Lägg spelaren i rutan "Player". Är den tom används kameran.
public class BiomeAtmosphere : MonoBehaviour
{
    public Transform player;
    public Light sunLight;
    public BiomeLook[] biomeLooks;

    // Hur snabbt ljuset byts. Högre tal = snabbare
    public float changeSpeed = 0.8f;

    private void Start()
    {
        if (player == null && Camera.main != null)
        {
            player = Camera.main.transform;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
    }

    // Ger ett område samma ljus som ett annat. Används när stormen är besegrad:
    //     atmosphere.CopyLook("Fields", "Storm");
    public void CopyLook(string fromBiome, string toBiome)
    {
        BiomeLook fromLook = FindLook(fromBiome);
        BiomeLook toLook = FindLook(toBiome);

        if (fromLook == null || toLook == null)
        {
            return;
        }

        toLook.fogColor = fromLook.fogColor;
        toLook.fogDensity = fromLook.fogDensity;
        toLook.skyLightColor = fromLook.skyLightColor;
        toLook.groundLightColor = fromLook.groundLightColor;
        toLook.sunColor = fromLook.sunColor;
        toLook.sunIntensity = fromLook.sunIntensity;
    }

    private BiomeLook FindLook(string biomeName)
    {
        foreach (BiomeLook look in biomeLooks)
        {
            if (look.biomeName == biomeName)
            {
                return look;
            }
        }

        return null;
    }

    private void Update()
    {
        if (player == null || biomeLooks == null || biomeLooks.Length == 0)
        {
            return;
        }

        // Här samlas en blandning av alla områden. Det närmaste räknas mest
        Color fogColor = Color.black;
        Color skyLightColor = Color.black;
        Color groundLightColor = Color.black;
        Color sunColor = Color.black;
        float fogDensity = 0f;
        float sunIntensity = 0f;
        float totalWeight = 0f;

        foreach (BiomeLook look in biomeLooks)
        {
            float distanceX = player.position.x - look.center.x;
            float distanceZ = player.position.z - look.center.z;
            float distance = Mathf.Sqrt(distanceX * distanceX + distanceZ * distanceZ);

            // 0 = mitt i området, 1 = vid kanten
            float distanceInRadii = distance / look.radius;
            float weight = 1f / (0.05f + Mathf.Pow(distanceInRadii, 4f));

            fogColor += look.fogColor * weight;
            skyLightColor += look.skyLightColor * weight;
            groundLightColor += look.groundLightColor * weight;
            sunColor += look.sunColor * weight;
            fogDensity += look.fogDensity * weight;
            sunIntensity += look.sunIntensity * weight;
            totalWeight += weight;
        }

        float step = changeSpeed * Time.deltaTime;

        RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, fogColor / totalWeight, step);
        RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, fogDensity / totalWeight, step);

        RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, skyLightColor / totalWeight, step);
        RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, fogColor / totalWeight * 0.7f, step);
        RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, groundLightColor / totalWeight, step);

        if (sunLight != null)
        {
            sunLight.color = Color.Lerp(sunLight.color, sunColor / totalWeight, step);
            sunLight.intensity = Mathf.Lerp(sunLight.intensity, sunIntensity / totalWeight, step);
        }
    }
}
