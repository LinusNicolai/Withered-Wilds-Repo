using System.Collections;
using UnityEngine;

// Regissören i orkanens öga. Allt händer i den här ordningen:
//   1. Spelaren kommer nära porten. Blixten slår ner i de två stenörnarna och stormen öppnar sig.
//   2. Spelaren går in till mitten. Porten stängs och åskörnen vaknar i sitt bo.
//   3. Örnen seglar ett varv, störtdyker och landar. Striden börjar.
//   4. När örnen är död lugnar sig stormen.
// Spelaren måste ha taggen "Player".
public class StormEntrance : MonoBehaviour
{
    [Header("Delar")]
    public StormWall stormWall;
    public BiomeBoss eagle;
    public Transform gatePoint;
    public Transform nestPoint;
    public Transform landingPoint;

    [Header("Blixtar")]
    public GameObject[] boltPrefabs;
    public Transform[] statuePoints;
    public GameObject[] gateArcs;
    public Light flashLight;
    public float flashIntensity = 9f;

    // Gnistorna som skjuter ut längs marken när örnen landar
    public GameObject landingSparkPrefab;

    [Header("Avstånd")]
    public float openGateDistance = 32f;
    public float wakeEagleDistance = 50f;
    public float playerIsGoneDistance = 98f;

    [Header("Örnens flygtur")]
    public float secondsInTheAir = 7f;
    public float flyingRadius = 52f;
    public float secondsToDive = 1.1f;

    [Header("Ljud")]
    public AudioSource windSource;
    public AudioClip gateSound;
    public AudioClip thunderSound;
    public AudioClip landingSound;

    [Header("Försvinner när stormen är över")]
    public LightningStorm lightningStorm;
    public Transform[] stormClouds;
    public BiomeAtmosphere atmosphere;
    public BiomeWeather rain;

    private Transform player;
    private bool gateHasOpened = false;
    private bool eagleIsAwake = false;
    private bool stormIsOver = false;

    private void Start()
    {
        foreach (GameObject arc in gateArcs)
        {
            arc.SetActive(false);
        }

        flashLight.intensity = 0f;
    }

    private void Update()
    {
        if (player == null)
        {
            FindPlayer();
            return;
        }

        if (stormIsOver)
        {
            return;
        }

        float distanceToGate = Vector3.Distance(player.position, gatePoint.position);
        float distanceToMiddle = Vector3.Distance(player.position, landingPoint.position);

        if (!gateHasOpened && distanceToGate < openGateDistance)
        {
            gateHasOpened = true;
            StartCoroutine(OpenTheGate());
        }

        if (!eagleIsAwake && distanceToMiddle < wakeEagleDistance)
        {
            eagleIsAwake = true;
            StartCoroutine(WakeTheEagle());
        }

        if (eagle.isDead)
        {
            stormIsOver = true;
            StartCoroutine(CalmTheStorm());
        }
        else if (eagleIsAwake && distanceToMiddle > playerIsGoneDistance)
        {
            // Spelaren dog eller flyttades härifrån. Då börjar allt om
            StartOver();
        }
    }

    private void FindPlayer()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }

    // ============================================================ 1. Porten öppnas

    private IEnumerator OpenTheGate()
    {
        // Blixten slår ner i en örn i taget
        foreach (Transform statuePoint in statuePoints)
        {
            StartCoroutine(StrikeWithLightning(statuePoint.position));
            yield return new WaitForSeconds(0.35f);
        }

        PlaySound(gateSound, gatePoint.position);
        StartCoroutine(FlickerGateArcs(4f));

        yield return new WaitForSeconds(0.6f);
        stormWall.OpenGate();
    }

    // Blixten mellan örnarnas vingar hoppar mellan två former så att den ser levande ut
    private IEnumerator FlickerGateArcs(float seconds)
    {
        float secondsPassed = 0f;
        int arcNumber = 0;

        while (secondsPassed < seconds)
        {
            gateArcs[arcNumber].SetActive(false);
            arcNumber = (arcNumber + 1) % gateArcs.Length;
            gateArcs[arcNumber].SetActive(true);

            float wait = Random.Range(0.05f, 0.12f);
            secondsPassed += wait;

            yield return new WaitForSeconds(wait);
        }

        gateArcs[arcNumber].SetActive(false);
    }

    // ============================================================ 2 och 3. Örnen vaknar, flyger och landar

    private IEnumerator WakeTheEagle()
    {
        stormWall.CloseGate();

        // Örnen skriker i sitt bo och blixten slår ner bakom den
        eagle.PlayAnimation("Roar");
        eagle.PlayRoarSound();

        yield return new WaitForSeconds(0.9f);

        Vector3 behindNest = nestPoint.position + (nestPoint.position - landingPoint.position).normalized * 12f;
        StartCoroutine(StrikeWithLightning(behindNest));

        yield return new WaitForSeconds(1.7f);

        yield return FlyAroundTheStorm();
        yield return DiveAndLand();

        eagle.StartFight(player);
    }

    // Ett helt varv längs stormväggen
    private IEnumerator FlyAroundTheStorm()
    {
        Vector3 nestFromMiddle = nestPoint.position - landingPoint.position;
        float startDegrees = Mathf.Atan2(nestFromMiddle.z, nestFromMiddle.x) * Mathf.Rad2Deg;

        float startRadius = new Vector2(nestFromMiddle.x, nestFromMiddle.z).magnitude;
        float startHeight = nestFromMiddle.y;

        float secondsPassed = 0f;
        Vector3 lastPosition = eagle.transform.position;

        eagle.PlayAnimation("Fly");

        while (secondsPassed < secondsInTheAir)
        {
            secondsPassed += Time.deltaTime;

            // Efter några vingslag spänner den ut vingarna och seglar
            if (secondsPassed > 0.9f)
            {
                eagle.PlayAnimation("Glide");
            }

            float progress = Mathf.Clamp01(secondsPassed / secondsInTheAir);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            float radians = (startDegrees + 360f * smoothProgress) * Mathf.Deg2Rad;
            float radius = Mathf.Lerp(startRadius, flyingRadius, Mathf.Clamp01(progress * 4f));

            // Stiger mitt i varvet och slutar lite högre än boet
            float height = startHeight + 5f * progress + 12f * Mathf.Sin(progress * Mathf.PI);

            Vector3 offset = new Vector3(Mathf.Cos(radians) * radius, height, Mathf.Sin(radians) * radius);
            Vector3 newPosition = landingPoint.position + offset;
            Vector3 direction = newPosition - lastPosition;

            if (direction.sqrMagnitude > 0.0001f)
            {
                // Lutar in mot mitten i svängen
                Quaternion bank = Quaternion.Euler(0f, 0f, 24f);
                Quaternion wantedRotation = Quaternion.LookRotation(direction) * bank;

                eagle.transform.rotation = Quaternion.Slerp(eagle.transform.rotation, wantedRotation, 5f * Time.deltaTime);
            }

            eagle.transform.position = newPosition;
            lastPosition = newPosition;

            yield return null;
        }
    }

    private IEnumerator DiveAndLand()
    {
        Vector3 startPosition = eagle.transform.position;
        Quaternion startRotation = eagle.transform.rotation;

        Vector3 flatDirection = landingPoint.position - startPosition;
        flatDirection.y = 0f;
        Quaternion landingRotation = Quaternion.LookRotation(flatDirection);

        float secondsPassed = 0f;

        eagle.PlayAnimation("Dive");

        while (secondsPassed < secondsToDive)
        {
            secondsPassed += Time.deltaTime;

            float progress = Mathf.Clamp01(secondsPassed / secondsToDive);

            // Går snabbare och snabbare
            eagle.transform.position = Vector3.Lerp(startPosition, landingPoint.position, progress * progress);
            eagle.transform.rotation = Quaternion.Slerp(startRotation, landingRotation, progress * 2.5f);

            yield return null;
        }

        eagle.transform.position = landingPoint.position;
        eagle.transform.rotation = landingRotation;
        eagle.PlayAnimation("Land");

        // Klorna tar i marken efter så här lång tid i animationen
        yield return new WaitForSeconds(0.45f);

        StartCoroutine(StrikeWithLightning(landingPoint.position));
        PlaySound(landingSound, landingPoint.position);
        CreateLandingSparks();

        yield return new WaitForSeconds(4.3f);
    }

    // Åtta rader av gnistor som en stjärna. De gör ingen skada, för striden har inte börjat än
    private void CreateLandingSparks()
    {
        const int lineCount = 8;

        for (int lineNumber = 0; lineNumber < lineCount; lineNumber++)
        {
            Quaternion rotation = eagle.transform.rotation * Quaternion.Euler(0f, 22.5f + lineNumber * 45f, 0f);
            Vector3 position = landingPoint.position + rotation * Vector3.forward * 2.6f;

            GameObject sparks = Instantiate(landingSparkPrefab, position, rotation);
            sparks.SendMessage("SetDamage", 0f, SendMessageOptions.DontRequireReceiver);
        }
    }

    // ============================================================ 4. Stormen lugnar sig

    private IEnumerator CalmTheStorm()
    {
        // Vänta tills örnen har fallit
        yield return new WaitForSeconds(4f);

        stormWall.CalmDown();

        if (lightningStorm != null)
        {
            lightningStorm.StopStorm();
        }

        if (atmosphere != null)
        {
            atmosphere.CopyLook("Fields", "Storm");
        }

        if (rain != null)
        {
            rain.StopWeather();
        }

        float secondsPassed = 0f;
        float startVolume = windSource != null ? windSource.volume : 0f;

        while (secondsPassed < stormWall.secondsToCalmDown)
        {
            secondsPassed += Time.deltaTime;
            float left = 1f - Mathf.Clamp01(secondsPassed / stormWall.secondsToCalmDown);

            // Molnen krymper bort
            foreach (Transform cloudGroup in stormClouds)
            {
                foreach (Transform cloud in cloudGroup)
                {
                    cloud.localScale = cloud.localScale * Mathf.Clamp01(1f - 0.45f * Time.deltaTime);
                }
            }

            if (windSource != null)
            {
                windSource.volume = startVolume * left;
            }

            yield return null;
        }

        foreach (Transform cloudGroup in stormClouds)
        {
            cloudGroup.gameObject.SetActive(false);
        }
    }

    // ============================================================ Om spelaren dör

    private void StartOver()
    {
        StopAllCoroutines();

        foreach (GameObject arc in gateArcs)
        {
            arc.SetActive(false);
        }

        flashLight.intensity = 0f;

        eagle.StopFight();
        eagle.ReturnHomeNow();
        stormWall.CloseGate();

        gateHasOpened = false;
        eagleIsAwake = false;
    }

    // ============================================================ Hjälpmetoder

    private IEnumerator StrikeWithLightning(Vector3 position)
    {
        PlaySound(thunderSound, position);

        int boltNumber = Random.Range(0, boltPrefabs.Length);
        GameObject bolt = Instantiate(boltPrefabs[boltNumber], position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

        // Blixten försvinner alltid, även om något avbryter blinkningen
        Destroy(bolt, 0.5f);

        flashLight.transform.position = position + Vector3.up * 8f;

        // Blinkar tre gånger
        for (int blinkNumber = 0; blinkNumber < 3; blinkNumber++)
        {
            bolt.SetActive(true);
            flashLight.intensity = flashIntensity;
            yield return new WaitForSeconds(0.08f);

            bolt.SetActive(false);
            flashLight.intensity = 0f;
            yield return new WaitForSeconds(0.04f);
        }
    }

    private void PlaySound(AudioClip sound, Vector3 position)
    {
        if (sound == null || player == null)
        {
            return;
        }

        // Spela ljudet nära spelaren men från rätt håll, annars hörs det inte på långt håll
        Vector3 soundPosition = Vector3.MoveTowards(player.position, position, 10f);

        AudioSource.PlayClipAtPoint(sound, soundPosition);
    }
}
