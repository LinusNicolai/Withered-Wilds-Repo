using UnityEngine;

// En pöl som ligger kvar på marken, till exempel lava. Den skadar så länge spelaren står i den.
public class DangerPool : MonoBehaviour
{
    public float lifeSeconds = 5f;
    public float radius = 1.7f;

    public float damage = 8f;
    public float secondsBetweenDamage = 0.6f;

    // Ljudet får vara tomt
    public AudioClip startSound;

    private Transform player;
    private Vector3 fullSize;
    private float secondsPassed = 0f;
    private float nextDamageTime = 0.4f;

    private void Awake()
    {
        // Pölen börjar liten och rinner sedan ut
        fullSize = transform.localScale * radius;
        transform.localScale = Vector3.zero;
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }

        if (startSound != null)
        {
            AudioSource.PlayClipAtPoint(startSound, transform.position);
        }
    }

    public void SetDamage(float newDamage)
    {
        damage = newDamage;
    }

    private void Update()
    {
        secondsPassed += Time.deltaTime;

        // Rinner ut i början och stelnar i slutet
        float growing = Mathf.Clamp01(secondsPassed / 0.35f);
        float shrinking = Mathf.Clamp01((lifeSeconds - secondsPassed) / 0.8f);

        transform.localScale = fullSize * Mathf.Min(growing, shrinking);

        if (secondsPassed >= nextDamageTime && PlayerIsInPool())
        {
            nextDamageTime = secondsPassed + secondsBetweenDamage;
            player.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }

        if (secondsPassed > lifeSeconds)
        {
            Destroy(gameObject);
        }
    }

    private bool PlayerIsInPool()
    {
        if (player == null)
        {
            return false;
        }

        Vector3 toPlayer = player.position - transform.position;
        float heightAbovePool = toPlayer.y;
        toPlayer.y = 0f;

        // Hoppar spelaren högt nog blir det ingen skada
        return toPlayer.magnitude < radius * 0.9f && heightAbovePool < 1.6f;
    }
}
