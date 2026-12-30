using UnityEngine;

// Krabbor som springer i sidled och grodor som skuttar. Varje barn är ett litet djur.
public class SmallCritters : MonoBehaviour
{
    public float radius = 4f;
    public float speed = 0.9f;

    // Krabbor går i sidled. Grodor hoppar i små skutt
    public bool walksSideways = false;
    public float hopHeight = 0f;

    private Transform[] critters;
    private Vector3[] targets;
    private float[] pauses;

    private void Start()
    {
        int count = transform.childCount;

        critters = new Transform[count];
        targets = new Vector3[count];
        pauses = new float[count];

        for (int i = 0; i < count; i++)
        {
            critters[i] = transform.GetChild(i);
            targets[i] = ChooseTarget();
            pauses[i] = Random.Range(0f, 4f);
        }
    }

    private Vector3 ChooseTarget()
    {
        Vector2 point = Random.insideUnitCircle * radius;
        Vector3 target = transform.position + new Vector3(point.x, 0f, point.y);

        target.y = GroundFinder.FindHeight(target, transform);
        return target;
    }

    private void Update()
    {
        for (int i = 0; i < critters.Length; i++)
        {
            if (pauses[i] > 0f)
            {
                pauses[i] -= Time.deltaTime;
                continue;
            }

            Move(i);
        }
    }

    private void Move(int number)
    {
        Transform critter = critters[number];
        Vector3 toTarget = targets[number] - critter.position;

        if (toTarget.magnitude < 0.15f)
        {
            critter.position = targets[number];
            targets[number] = ChooseTarget();
            pauses[number] = Random.Range(1f, 5f);
            return;
        }

        Quaternion rotation = Quaternion.LookRotation(new Vector3(toTarget.x, 0f, toTarget.z) + Vector3.forward * 0.001f);

        if (walksSideways)
        {
            rotation *= Quaternion.Euler(0f, 90f, 0f);
        }

        critter.rotation = Quaternion.Slerp(critter.rotation, rotation, 8f * Time.deltaTime);

        Vector3 nextPosition = Vector3.MoveTowards(critter.position, targets[number], speed * Time.deltaTime);

        if (hopHeight > 0f)
        {
            // Mitt i skuttet är grodan som högst
            float hop = Mathf.Abs(Mathf.Sin(Time.time * 5f + number));
            nextPosition.y = Mathf.Lerp(targets[number].y, targets[number].y + hopHeight, hop);
        }

        critter.position = nextPosition;
    }
}
