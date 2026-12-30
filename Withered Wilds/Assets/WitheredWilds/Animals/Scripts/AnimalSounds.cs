using UnityEngine;

// Djurets läten. Ett lugnt läte spelas då och då, resten anropas av AnimalAnimation.
[RequireComponent(typeof(AudioSource))]
public class AnimalSounds : MonoBehaviour
{
    public AudioClip[] callSounds;
    public AudioClip[] attackSounds;
    public AudioClip[] attackTwoSounds;
    public AudioClip[] hurtSounds;
    public AudioClip[] deathSounds;

    // Bara vargarna ylar
    public AudioClip[] howlSounds;

    // Så här länge är djuret tyst mellan sina läten (sekunder)
    public float shortestWait = 8f;
    public float longestWait = 22f;

    [Range(0f, 1f)] public float volume = 0.8f;

    private AudioSource audioSource;
    private float nextCallTime;
    private bool isSilent = false;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        ChooseNextCallTime();
    }

    private void Update()
    {
        if (!isSilent && Time.time > nextCallTime)
        {
            PlayRandom(callSounds);
            ChooseNextCallTime();
        }
    }

    public void PlayAttack()
    {
        PlayRandom(attackSounds);
    }

    public void PlayAttackTwo()
    {
        PlayRandom(attackTwoSounds);
    }

    public void PlayHurt()
    {
        PlayRandom(hurtSounds);
    }

    public void PlayHowl()
    {
        PlayRandom(howlSounds);
    }

    public void PlayDeath()
    {
        PlayRandom(deathSounds);

        // Ett dött djur ska inte låta mer
        isSilent = true;
    }

    private void ChooseNextCallTime()
    {
        nextCallTime = Time.time + Random.Range(shortestWait, longestWait);
    }

    private void PlayRandom(AudioClip[] sounds)
    {
        if (sounds == null || sounds.Length == 0)
        {
            return;
        }

        int soundNumber = Random.Range(0, sounds.Length);

        // Lite olika tonhöjd varje gång, så att det inte låter likadant
        audioSource.pitch = Random.Range(0.95f, 1.05f);
        audioSource.PlayOneShot(sounds[soundNumber], volume);
    }
}
