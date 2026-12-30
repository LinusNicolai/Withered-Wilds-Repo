using UnityEngine;

// Snurrar långsamt runt. Används på stormens moln
public class SlowSpin : MonoBehaviour
{
    public float degreesPerSecond = 1.2f;

    private void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
