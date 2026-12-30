using UnityEngine;

// Ett åskklot som sakta följer efter spelaren. Spring runt det, eller slå sönder det med vapnet:
//     homingOrb.TakeDamage(10f);
public class HomingOrb : MonoBehaviour
{
    // Långsammare än spelaren, så att det går att springa ifrån
    public float speed = 4.5f;

    // Hur snabbt det kan svänga (grader per sekund)
    public float turnSpeed = 75f;

    public float lifeSeconds = 7f;
    public float hitRadius = 1.1f;
    public float damage = 12f;

    // Ljudet får vara tomt
    public AudioClip popSound;

    private Transform player;
    private float secondsAlive = 0f;

    private void Start()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }

    public void SetDamage(float newDamage)
    {
        damage = newDamage;
    }

    // Spelarens vapen kan slå sönder klotet
    public void TakeDamage(float weaponDamage)
    {
        Pop();
    }

    private void Update()
    {
        secondsAlive += Time.deltaTime;

        if (secondsAlive > lifeSeconds)
        {
            Pop();
            return;
        }

        if (player == null)
        {
            return;
        }

        // Spelarens mitt är ungefär en meter upp
        Vector3 playerMiddle = player.position + Vector3.up;
        Vector3 toPlayer = playerMiddle - transform.position;

        if (toPlayer.magnitude < hitRadius)
        {
            player.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
            Pop();
            return;
        }

        Quaternion wantedRotation = Quaternion.LookRotation(toPlayer);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, wantedRotation, turnSpeed * Time.deltaTime);
        transform.position += transform.forward * speed * Time.deltaTime;
    }

    private void Pop()
    {
        if (popSound != null)
        {
            AudioSource.PlayClipAtPoint(popSound, transform.position);
        }

        Destroy(gameObject);
    }
}
