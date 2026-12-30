using UnityEngine;

// Fiskar som hoppar upp ur sjön då och då. Varje barn är en fisk.
public class JumpingFish : MonoBehaviour
{
    public float radius = 10f;
    public float jumpHeight = 1.2f;
    public float jumpSeconds = 1f;

    public float shortestWait = 3f;
    public float longestWait = 12f;

    private Transform[] fish;
    private Vector3[] startPositions;
    private float[] timers;

    private void Start()
    {
        int count = transform.childCount;

        fish = new Transform[count];
        startPositions = new Vector3[count];
        timers = new float[count];

        for (int i = 0; i < count; i++)
        {
            fish[i] = transform.GetChild(i);
            PrepareJump(i);
        }
    }

    // Fisken gömmer sig under vattnet på en ny plats och väntar
    private void PrepareJump(int number)
    {
        Vector2 point = Random.insideUnitCircle * radius;

        startPositions[number] = new Vector3(point.x, -0.5f, point.y);
        fish[number].localPosition = startPositions[number];
        fish[number].localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        timers[number] = -Random.Range(shortestWait, longestWait);
    }

    private void Update()
    {
        for (int i = 0; i < fish.Length; i++)
        {
            timers[i] += Time.deltaTime;

            if (timers[i] < 0f)
            {
                continue;
            }

            float progress = timers[i] / jumpSeconds;

            if (progress >= 1f)
            {
                PrepareJump(i);
                continue;
            }

            // En båge: upp, över och ner igen
            Vector3 forward = Quaternion.Euler(0f, fish[i].localEulerAngles.y, 0f) * Vector3.forward;
            float height = Mathf.Sin(progress * Mathf.PI) * (jumpHeight + 0.5f);

            fish[i].localPosition = startPositions[i] + forward * progress * 2f + Vector3.up * height;
            fish[i].localRotation = Quaternion.Euler(Mathf.Lerp(-60f, 60f, progress), fish[i].localEulerAngles.y, 0f);
        }
    }
}
