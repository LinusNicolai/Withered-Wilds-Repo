using UnityEngine;

// Åker runt i en cirkel runt sin förälder. Används på de svävande öarna och på skräpet som stormen har slitit loss.
public class OrbitAround : MonoBehaviour
{
    public float radius = 50f;
    public float height = 30f;
    public float startDegrees = 0f;
    public float degreesPerSecond = 3f;

    // Hur mycket den gungar upp och ner (meter)
    public float bobHeight = 1.5f;

    // Hur snabbt den snurrar runt sig själv. 0 = står stilla
    public Vector3 spinPerSecond = Vector3.zero;

    private float currentDegrees;

    private void Start()
    {
        currentDegrees = startDegrees;
    }

    private void Update()
    {
        currentDegrees = Mathf.Repeat(currentDegrees + degreesPerSecond * Time.deltaTime, 360f);

        float radians = currentDegrees * Mathf.Deg2Rad;
        float bob = Mathf.Sin(Time.time * 0.6f + startDegrees) * bobHeight;

        transform.localPosition = new Vector3(Mathf.Cos(radians) * radius, height + bob, Mathf.Sin(radians) * radius);
        transform.Rotate(spinPerSecond * Time.deltaTime);
    }
}
