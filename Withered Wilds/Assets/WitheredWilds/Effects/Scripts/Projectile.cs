using UnityEngine;

// En sak som flyger iväg, till exempel ett vattenklot, en eldboll eller en issplittra.
// Träffar den spelaren anropas metoden TakeDamage på spelarens skript.
public class Projectile : MonoBehaviour
{
    public float speed = 13f;
    public float damage = 10f;

    // Hur nära spelaren den måste komma för att träffa (meter)
    public float hitRadius = 0.9f;

    // Större tal = faller snabbare. 0 = flyger helt rakt
    public float gravity = 0f;

    public float lifeTime = 4f;

    // Kan skapas när den träffar marken, till exempel en våg. Får vara tom
    public GameObject landingEffectPrefab;

    private Transform player;
    private Vector3 velocity;
    private float secondsAlive = 0f;

    private void Start()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }

        // Flyger åt det håll som den är vänd
        velocity = transform.forward * speed + velocity;
    }

    // Ger ett kast uppåt, så att stenen flyger i en båge
    public void AddUpwardSpeed(float upwardSpeed)
    {
        velocity = Vector3.up * upwardSpeed;
    }

    private void Update()
    {
        velocity += Vector3.down * gravity * Time.deltaTime;
        transform.position += velocity * Time.deltaTime;

        if (velocity.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(velocity);
        }

        secondsAlive += Time.deltaTime;

        if (HitsPlayer())
        {
            player.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
            Destroy(gameObject);
            return;
        }

        float groundHeight = GroundFinder.FindHeight(transform.position, transform);

        if (transform.position.y < groundHeight + 0.1f)
        {
            Land(groundHeight);
            return;
        }

        if (secondsAlive > lifeTime)
        {
            Destroy(gameObject);
        }
    }

    private bool HitsPlayer()
    {
        if (player == null)
        {
            return false;
        }

        // Spelarens mitt är ungefär en meter upp
        Vector3 playerMiddle = player.position + Vector3.up;

        return Vector3.Distance(transform.position, playerMiddle) < hitRadius;
    }

    private void Land(float groundHeight)
    {
        if (landingEffectPrefab != null)
        {
            Vector3 landingPoint = new Vector3(transform.position.x, groundHeight, transform.position.z);
            Instantiate(landingEffectPrefab, landingPoint, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
