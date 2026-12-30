using UnityEngine;

// Fjärilar eller trollsländor som fladdrar runt mellan blommorna. Varje barn är en fjäril med två vingar.
public class ButterflySwarm : MonoBehaviour
{
    public float radius = 6f;
    public float speed = 1.2f;
    public float flapsPerSecond = 7f;

    private Transform[] butterflies;
    private Transform[] leftWings;
    private Transform[] rightWings;
    private Vector3[] targets;

    private void Start()
    {
        int count = transform.childCount;

        butterflies = new Transform[count];
        leftWings = new Transform[count];
        rightWings = new Transform[count];
        targets = new Vector3[count];

        for (int i = 0; i < count; i++)
        {
            butterflies[i] = transform.GetChild(i);
            leftWings[i] = butterflies[i].Find("Wing_Left");
            rightWings[i] = butterflies[i].Find("Wing_Right");
            targets[i] = ChooseTarget();
        }
    }

    private Vector3 ChooseTarget()
    {
        Vector2 point = Random.insideUnitCircle * radius;
        return new Vector3(point.x, Random.Range(-0.6f, 0.9f), point.y);
    }

    private void Update()
    {
        for (int i = 0; i < butterflies.Length; i++)
        {
            Vector3 toTarget = targets[i] - butterflies[i].localPosition;

            if (toTarget.magnitude < 0.4f)
            {
                targets[i] = ChooseTarget();
                continue;
            }

            Quaternion wantedRotation = Quaternion.LookRotation(new Vector3(toTarget.x, 0.001f, toTarget.z));
            butterflies[i].localRotation = Quaternion.Slerp(butterflies[i].localRotation, wantedRotation, 2.5f * Time.deltaTime);

            // Fjärilar flyger lite ryckigt upp och ner
            float bounce = Mathf.Sin(Time.time * 6f + i * 2f) * 0.6f;

            Vector3 step = butterflies[i].localRotation * Vector3.forward * speed;
            step.y = toTarget.y * 0.5f + bounce;
            butterflies[i].localPosition += step * Time.deltaTime;

            float wingAngle = 20f + Mathf.Sin((Time.time * flapsPerSecond + i * 0.3f) * Mathf.PI * 2f) * 55f;

            leftWings[i].localRotation = Quaternion.Euler(0f, 0f, -wingAngle);
            rightWings[i].localRotation = Quaternion.Euler(0f, 0f, wingAngle);
        }
    }
}
