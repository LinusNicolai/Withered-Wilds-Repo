using System.Collections;
using UnityEngine;

// Skapar något när djuret gör sin andra attack, till exempel en eldboll eller rötter ur marken.
// AnimalAnimation startar det av sig självt.
public class AnimalAttackEffect : MonoBehaviour
{
    public GameObject effectPrefab;

    // Hur många sekunder in i animationen effekten kommer
    public float delay = 0.8f;

    // Kommer den ur en kroppsdel, till exempel huvudet? Lämna tom om den ska komma ur marken
    public Transform startPart;

    // Hur långt framför djuret (meter)
    public float distanceInFront = 1f;

    // Små djur sprutar små bollar. 1 = vanlig storlek
    public float effectSize = 1f;

    // Flera stycken sprids ut som en solfjäder (grader mellan den första och den sista)
    public int amount = 1;
    public float spreadAngle = 0f;

    public void Play()
    {
        if (effectPrefab != null)
        {
            StartCoroutine(CreateEffects());
        }
    }

    private IEnumerator CreateEffects()
    {
        yield return new WaitForSeconds(delay);

        for (int effectNumber = 0; effectNumber < amount; effectNumber++)
        {
            float angle = 0f;

            if (amount > 1)
            {
                angle = Mathf.Lerp(-spreadAngle / 2f, spreadAngle / 2f, effectNumber / (amount - 1f));
            }

            Quaternion rotation = transform.rotation * Quaternion.Euler(0f, angle, 0f);
            Vector3 position = transform.position;

            if (startPart != null)
            {
                position = startPart.position;
            }

            position += rotation * Vector3.forward * distanceInFront;

            // Effekter ur marken ska stå på marken
            if (startPart == null)
            {
                position.y = GroundFinder.FindHeight(position, transform);
            }

            GameObject effect = Instantiate(effectPrefab, position, rotation);
            effect.transform.localScale = Vector3.one * effectSize;
        }
    }
}
