using UnityEngine;

// En våg som växer utåt längs marken. Hoppa över den för att slippa skada.
public class ShockWave : MonoBehaviour
{
    // Hur stor vågen blir (meter) och hur snabbt den växer (meter per sekund)
    public float biggestRadius = 12f;
    public float growSpeed = 11f;

    // Hur hög vågen är i början och i slutet (meter)
    public float startHeight = 1.2f;
    public float endHeight = 0.35f;

    public float damage = 15f;

    // Är spelarens fötter högre upp än så här över marken går vågen under
    public float safeHeight = 0.6f;

    private Transform player;
    private float radius = 1f;
    private bool hasHitPlayer = false;

    private void Start()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }

    private void Update()
    {
        radius += growSpeed * Time.deltaTime;

        // Vågen blir lägre ju längre ut den kommer
        float progress = radius / biggestRadius;
        float height = Mathf.Lerp(startHeight, endHeight, progress);

        transform.localScale = new Vector3(radius, height, radius);

        CheckPlayer();

        if (radius >= biggestRadius)
        {
            Destroy(gameObject);
        }
    }

    private void CheckPlayer()
    {
        if (player == null || hasHitPlayer)
        {
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        float heightAboveWave = toPlayer.y;
        toPlayer.y = 0f;

        // Står spelaren just där vågen går fram nu?
        bool waveIsHere = Mathf.Abs(toPlayer.magnitude - radius) < 0.8f;

        if (waveIsHere && heightAboveWave < safeHeight + 0.9f && !PlayerIsJumping())
        {
            hasHitPlayer = true;
            player.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }
    }

    private bool PlayerIsJumping()
    {
        CharacterController controller = player.GetComponent<CharacterController>();
        float feetHeight = player.position.y;

        // En CharacterController har ofta sin mitt i magen och inte vid fötterna
        if (controller != null)
        {
            feetHeight = controller.bounds.min.y;
        }

        float groundHeight = GroundFinder.FindHeight(player.position, player);

        return feetHeight - groundHeight > safeHeight;
    }
}
