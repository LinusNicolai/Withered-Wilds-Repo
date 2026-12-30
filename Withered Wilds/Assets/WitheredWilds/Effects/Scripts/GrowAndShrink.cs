using UnityEngine;

// Växer snabbt upp, står kvar en stund, krymper och försvinner
public class GrowAndShrink : MonoBehaviour
{
    public float lifeSeconds = 0.8f;
    public float growSeconds = 0.1f;
    public float shrinkSeconds = 0.25f;

    private float secondsPassed = 0f;
    private Vector3 fullSize;

    // Awake körs direkt när skriptet läggs till, så att biten inte hinner synas i full storlek
    private void Awake()
    {
        fullSize = transform.localScale;
        transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        secondsPassed += Time.deltaTime;

        float growing = Mathf.Clamp01(secondsPassed / growSeconds);
        float shrinking = Mathf.Clamp01((lifeSeconds - secondsPassed) / shrinkSeconds);

        transform.localScale = fullSize * Mathf.Min(growing, shrinking);

        if (secondsPassed > lifeSeconds)
        {
            Destroy(gameObject);
        }
    }
}
