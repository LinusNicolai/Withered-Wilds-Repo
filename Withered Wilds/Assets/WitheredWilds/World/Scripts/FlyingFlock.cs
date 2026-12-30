using UnityEngine;

// En liten flock fåglar som flyger runt i cirklar. Varje barn är en fågel med två vingar.
public class FlyingFlock : MonoBehaviour
{
    // Hur stor cirkeln är och hur fort fåglarna flyger (meter per sekund)
    public float radius = 14f;
    public float speed = 6f;

    // Antal vingslag per sekund och hur högt vingen lyfts (grader)
    public float flapsPerSecond = 3f;
    public float flapAngle = 38f;

    private Transform[] birds;
    private Transform[] leftWings;
    private Transform[] rightWings;
    private float[] angles;
    private float[] sizes;

    private void Start()
    {
        int birdCount = transform.childCount;

        birds = new Transform[birdCount];
        leftWings = new Transform[birdCount];
        rightWings = new Transform[birdCount];
        angles = new float[birdCount];
        sizes = new float[birdCount];

        for (int i = 0; i < birdCount; i++)
        {
            birds[i] = transform.GetChild(i);
            leftWings[i] = birds[i].Find("Wing_Left");
            rightWings[i] = birds[i].Find("Wing_Right");
            angles[i] = Random.Range(0f, 360f);
            sizes[i] = Random.Range(0.5f, 1f);
        }
    }

    private void Update()
    {
        for (int i = 0; i < birds.Length; i++)
        {
            float birdRadius = radius * sizes[i];
            float degreesPerSecond = speed / birdRadius * Mathf.Rad2Deg;

            angles[i] += degreesPerSecond * Time.deltaTime;

            float radians = angles[i] * Mathf.Deg2Rad;
            float height = Mathf.Sin(Time.time * 0.7f + i * 2f) * 1.5f;

            birds[i].localPosition = new Vector3(Mathf.Cos(radians) * birdRadius, height, Mathf.Sin(radians) * birdRadius);

            // Nosen pekar längs cirkeln och kroppen lutar lite inåt
            birds[i].localRotation = Quaternion.Euler(0f, -angles[i], 0f) * Quaternion.Euler(0f, 0f, 14f);

            FlapWings(i);
        }
    }

    private void FlapWings(int birdNumber)
    {
        float time = Time.time * flapsPerSecond + birdNumber * 0.37f;

        // Fåglarna glider ibland i stället för att flaxa
        bool isGliding = Mathf.Sin(Time.time * 0.8f + birdNumber * 1.7f) > 0.55f;
        float wingAngle = isGliding ? 8f : Mathf.Sin(time * Mathf.PI * 2f) * flapAngle;

        leftWings[birdNumber].localRotation = Quaternion.Euler(0f, 0f, -wingAngle);
        rightWings[birdNumber].localRotation = Quaternion.Euler(0f, 0f, wingAngle);
    }
}
