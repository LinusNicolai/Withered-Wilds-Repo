using UnityEngine;

// Låter något gå runt i en cirkel. Används bara i testscenen.
public class WalkInCircle : MonoBehaviour
{
    public Vector3 circleCenter;
    public float circleRadius = 5f;

    // Meter per sekund
    public float speed = 1f;

    private float angle = 0f;

    private void Update()
    {
        // Räkna om farten till hur stor vinkel det blir
        angle = angle + speed / circleRadius * Time.deltaTime;

        Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        Vector3 forward = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));

        transform.position = circleCenter + direction * circleRadius;
        transform.rotation = Quaternion.LookRotation(forward);
    }
}
