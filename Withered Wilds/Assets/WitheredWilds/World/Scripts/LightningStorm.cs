using System.Collections;
using UnityEngine;

// Slår ner blixtar på slumpade platser i stormen
public class LightningStorm : MonoBehaviour
{
    // Lämna tom om kameran ska användas
    public Transform player;

    // Modellerna Storm_Bolt_1 och Storm_Bolt_2
    public GameObject[] boltPrefabs;

    // Ljuset som blinkar till när blixten slår ner
    public Light flashLight;
    public float flashIntensity = 6f;

    // Hur stor stormen är och hur nära spelaren måste vara
    public float stormRadius = 160f;
    public float activeDistance = 900f;

    // Åskan. Listan får vara tom
    public AudioClip[] thunderSounds;

    public float shortestWait = 1.5f;
    public float longestWait = 5f;

    private bool stormIsOver = false;

    private void Start()
    {
        if (player == null && Camera.main != null)
        {
            player = Camera.main.transform;
        }

        if (flashLight != null)
        {
            flashLight.intensity = 0f;
        }

        StartCoroutine(StrikeAgainAndAgain());
    }

    // Anropas när åskörnen är besegrad
    public void StopStorm()
    {
        stormIsOver = true;
    }

    private IEnumerator StrikeAgainAndAgain()
    {
        while (!stormIsOver)
        {
            yield return new WaitForSeconds(Random.Range(shortestWait, longestWait));

            bool playerIsClose = player != null && Vector3.Distance(player.position, transform.position) < activeDistance;

            if (playerIsClose && boltPrefabs != null && boltPrefabs.Length > 0)
            {
                yield return StrikeOnce();
            }
        }
    }

    private IEnumerator StrikeOnce()
    {
        // Välj en slumpad plats i stormen
        Vector2 randomOffset = Random.insideUnitCircle * stormRadius;
        Vector3 strikePosition = transform.position + new Vector3(randomOffset.x, 0f, randomOffset.y);

        // Välj en slumpad blixt
        int boltNumber = Random.Range(0, boltPrefabs.Length);
        Quaternion boltRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        GameObject bolt = Instantiate(boltPrefabs[boltNumber], strikePosition, boltRotation);

        PlayThunder(strikePosition);

        // Blinka två gånger
        yield return Blink(bolt, 0.08f);
        yield return new WaitForSeconds(0.05f);
        yield return Blink(bolt, 0.14f);

        Destroy(bolt);
    }

    private void PlayThunder(Vector3 strikePosition)
    {
        if (thunderSounds == null || thunderSounds.Length == 0)
        {
            return;
        }

        int soundNumber = Random.Range(0, thunderSounds.Length);

        // Spela ljudet nära spelaren, annars hörs det inte på långt håll
        Vector3 soundPosition = Vector3.MoveTowards(player.position, strikePosition, 12f);

        AudioSource.PlayClipAtPoint(thunderSounds[soundNumber], soundPosition);
    }

    private IEnumerator Blink(GameObject bolt, float seconds)
    {
        bolt.SetActive(true);

        if (flashLight != null)
        {
            flashLight.intensity = flashIntensity;
        }

        yield return new WaitForSeconds(seconds);

        bolt.SetActive(false);

        if (flashLight != null)
        {
            flashLight.intensity = 0f;
        }
    }
}
