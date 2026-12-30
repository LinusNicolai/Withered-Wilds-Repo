using UnityEngine;

// Spelar ett slumpat ljud ur en lista, så att det inte låter likadant varje gång.
// Lägg till exempel Sword_Hit_1, Sword_Hit_2 och Sword_Hit_3 i listan.
// Anropas så här: randomSound.Play();
[RequireComponent(typeof(AudioSource))]
public class RandomSound : MonoBehaviour
{
    public AudioClip[] sounds;

    [Range(0f, 1f)] public float volume = 0.8f;

    // Tonhöjden ändras lite varje gång. 0.06 betyder upp till 6 procent
    public float pitchChange = 0.06f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    public void Play()
    {
        if (sounds == null || sounds.Length == 0)
        {
            return;
        }

        int soundNumber = Random.Range(0, sounds.Length);

        audioSource.pitch = Random.Range(1f - pitchChange, 1f + pitchChange);
        audioSource.PlayOneShot(sounds[soundNumber], volume);
    }
}
