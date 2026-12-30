using UnityEngine;

// Musiken och naturljudet i ett område
[System.Serializable]
public class AreaSound
{
    public string areaName;

    // Mitten av området och ungefär hur stort det är (i meter)
    public Vector3 center;
    public float radius = 300f;

    public AudioClip music;
    public AudioClip ambience;
}

// Spelar rätt musik och naturljud där spelaren är och byter mjukt mellan områdena.
// Det ska bara finnas en MusicPlayer i scenen.
public class MusicPlayer : MonoBehaviour
{
    // Andra skript når musiken så här: MusicPlayer.instance.StartBossMusic(...)
    public static MusicPlayer instance;

    // Lämna tom om kameran ska användas
    public Transform player;

    public AreaSound[] areaSounds;

    [Range(0f, 1f)] public float musicVolume = 0.55f;
    [Range(0f, 1f)] public float ambienceVolume = 0.6f;

    // Hur många sekunder ett byte tar
    public float fadeSeconds = 3f;

    // Namnet på området där spelaren är just nu
    public string currentAreaName = "";

    // Två högtalare för musik och två för naturljud, så att det gamla kan tona ut när det nya tonar in
    private AudioSource[] musicSources;
    private AudioSource[] ambienceSources;
    private int activeMusicSource = 0;
    private int activeAmbienceSource = 0;

    private bool bossMusicIsPlaying = false;

    private void Awake()
    {
        instance = this;

        musicSources = CreateSources("Music");
        ambienceSources = CreateSources("Ambience");
    }

    private void Start()
    {
        if (player == null && Camera.main != null)
        {
            player = Camera.main.transform;
        }
    }

    private void Update()
    {
        if (player != null && areaSounds != null)
        {
            CheckArea();
        }

        FadeSources(musicSources, activeMusicSource, musicVolume);
        FadeSources(ambienceSources, activeAmbienceSource, ambienceVolume);
    }

    // Startar en stridslåt. Områdets musik kommer tillbaka när StopBossMusic anropas
    public void StartBossMusic(AudioClip bossMusic)
    {
        bossMusicIsPlaying = true;
        ChangeMusic(bossMusic);
    }

    public void StopBossMusic()
    {
        bossMusicIsPlaying = false;

        // Tomt namn gör att området kollas igen
        currentAreaName = "";
    }

    // Letar upp vilket område spelaren är i
    private void CheckArea()
    {
        AreaSound closestArea = null;
        float shortestDistance = float.MaxValue;

        foreach (AreaSound area in areaSounds)
        {
            float distanceX = player.position.x - area.center.x;
            float distanceZ = player.position.z - area.center.z;
            float distance = Mathf.Sqrt(distanceX * distanceX + distanceZ * distanceZ);

            // 0 = mitt i området, 1 = vid kanten
            float distanceInRadii = distance / area.radius;

            // Området man redan är i får lite försprång, så att musiken inte hoppar fram och tillbaka vid gränsen
            if (area.areaName == currentAreaName)
            {
                distanceInRadii = distanceInRadii - 0.12f;
            }

            if (distanceInRadii < shortestDistance)
            {
                shortestDistance = distanceInRadii;
                closestArea = area;
            }
        }

        if (closestArea == null || closestArea.areaName == currentAreaName)
        {
            return;
        }

        currentAreaName = closestArea.areaName;
        ChangeAmbience(closestArea.ambience);

        if (!bossMusicIsPlaying)
        {
            ChangeMusic(closestArea.music);
        }
    }

    private void ChangeMusic(AudioClip newMusic)
    {
        activeMusicSource = ChangeSound(musicSources, activeMusicSource, newMusic);
    }

    private void ChangeAmbience(AudioClip newAmbience)
    {
        activeAmbienceSource = ChangeSound(ambienceSources, activeAmbienceSource, newAmbience);
    }

    // Startar det nya ljudet i den andra högtalaren och säger vilken som används nu
    private int ChangeSound(AudioSource[] sources, int activeSource, AudioClip newSound)
    {
        if (sources[activeSource].clip == newSound)
        {
            return activeSource;
        }

        int newSource = 1 - activeSource;

        sources[newSource].clip = newSound;
        sources[newSource].volume = 0f;

        if (newSound != null)
        {
            sources[newSource].Play();
        }

        return newSource;
    }

    private void FadeSources(AudioSource[] sources, int activeSource, float fullVolume)
    {
        float step = fullVolume / fadeSeconds * Time.deltaTime;

        for (int sourceNumber = 0; sourceNumber < sources.Length; sourceNumber++)
        {
            float wantedVolume = sourceNumber == activeSource ? fullVolume : 0f;

            sources[sourceNumber].volume = Mathf.MoveTowards(sources[sourceNumber].volume, wantedVolume, step);
        }
    }

    private AudioSource[] CreateSources(string sourceName)
    {
        AudioSource[] sources = new AudioSource[2];

        for (int sourceNumber = 0; sourceNumber < sources.Length; sourceNumber++)
        {
            GameObject sourceObject = new GameObject(sourceName + "_" + (sourceNumber + 1));
            sourceObject.transform.SetParent(transform, false);

            AudioSource source = sourceObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0f;

            // 0 betyder att ljudet hörs lika mycket överallt
            source.spatialBlend = 0f;

            sources[sourceNumber] = source;
        }

        return sources;
    }
}
