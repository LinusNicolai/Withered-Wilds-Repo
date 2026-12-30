using UnityEngine;

// Bossens ljud. BossAttackTester anropar PlayForAttack när attacken träffar.
[RequireComponent(typeof(AudioSource))]
public class BossSounds : MonoBehaviour
{
    public AudioClip[] biteSounds;
    public AudioClip[] tailSwingSounds;
    public AudioClip[] slamSounds;
    public AudioClip[] breathSounds;
    public AudioClip[] digSounds;
    public AudioClip[] wingSounds;
    public AudioClip[] roarSounds;

    [Range(0f, 1f)] public float volume = 1f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    // Ett vrål när bossen vaknar
    private void Start()
    {
        PlayRandom(roarSounds);
    }

    // Väljer ljud efter vad attacken heter
    public void PlayForAttack(string attackName)
    {
        if (attackName.Contains("Bite"))
        {
            PlayRandom(biteSounds);
        }
        else if (attackName.Contains("Sweep"))
        {
            PlayRandom(tailSwingSounds);
        }
        else if (attackName.Contains("Slam"))
        {
            PlayRandom(slamSounds);
        }
        else if (attackName.Contains("Breath"))
        {
            PlayRandom(breathSounds);
        }
        else if (attackName.Contains("Dive") || attackName.Contains("Erupt"))
        {
            PlayRandom(digSounds);
        }
        else if (attackName.Contains("Gust"))
        {
            PlayRandom(wingSounds);
        }
    }

    private void PlayRandom(AudioClip[] sounds)
    {
        if (sounds == null || sounds.Length == 0)
        {
            return;
        }

        int soundNumber = Random.Range(0, sounds.Length);
        audioSource.PlayOneShot(sounds[soundNumber], volume);
    }
}
