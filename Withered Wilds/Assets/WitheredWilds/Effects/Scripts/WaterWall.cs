using UnityEngine;

// En hög våg som rullar rakt fram. Den är för hög för att hoppa över, så spring åt sidan!
public class WaterWall : MonoBehaviour
{
    public float speed = 11f;

    // Hur långt den rullar och hur bred den är (meter)
    public float distance = 32f;
    public float width = 10f;

    public float damage = 20f;

    // Ljudet får vara tomt
    public AudioClip rollSound;

    private Transform player;
    private Vector3 fullSize;
    private float distanceMoved = 0f;
    private bool hasHitPlayer = false;

    private void Awake()
    {
        // Vågen börjar platt och reser sig sedan
        fullSize = transform.localScale;
        transform.localScale = new Vector3(fullSize.x, 0.01f, fullSize.z);
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }

        if (rollSound != null)
        {
            AudioSource.PlayClipAtPoint(rollSound, transform.position);
        }
    }

    public void SetDamage(float newDamage)
    {
        damage = newDamage;
    }

    private void Update()
    {
        distanceMoved += speed * Time.deltaTime;

        Vector3 position = transform.position + transform.forward * speed * Time.deltaTime;
        position.y = GroundFinder.FindHeight(position, transform);
        transform.position = position;

        // Reser sig de första metrarna och sjunker ihop de sista
        float rising = Mathf.Clamp01(distanceMoved / 4f);
        float sinking = Mathf.Clamp01((distance - distanceMoved) / 6f);
        float height = Mathf.Min(rising, sinking);

        transform.localScale = new Vector3(fullSize.x, fullSize.y * height, fullSize.z);

        CheckPlayer(height);

        if (distanceMoved >= distance)
        {
            Destroy(gameObject);
        }
    }

    private void CheckPlayer(float height)
    {
        // En nästan platt våg gör ingen skada
        if (player == null || hasHitPlayer || height < 0.3f)
        {
            return;
        }

        Vector3 toPlayer = player.position - transform.position;

        float forwardDistance = Mathf.Abs(Vector3.Dot(toPlayer, transform.forward));
        float sideDistance = Mathf.Abs(Vector3.Dot(toPlayer, transform.right));

        if (forwardDistance < 1.4f && sideDistance < width / 2f && toPlayer.y < 3.5f)
        {
            hasHitPlayer = true;
            player.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }
    }
}
