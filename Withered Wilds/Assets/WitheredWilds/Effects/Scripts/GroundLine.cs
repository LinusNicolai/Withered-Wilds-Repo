using UnityEngine;

// En rad av rötter, istaggar eller gnistor som skjuter fram längs marken.
// Först syns ett streck som varnar. Kliv åt sidan för att slippa skada!
public class GroundLine : MonoBehaviour
{
    // Barnen i prefaben: strecket som varnar och biten som slår upp ur marken
    public GameObject warningLine;
    public GameObject pieceModel;

    public float warningSeconds = 0.35f;

    // Hur lång och bred raden är (meter) och hur fort den far fram (meter per sekund)
    public float length = 16f;
    public float width = 2f;
    public float speed = 18f;

    // Hur tätt bitarna står (meter), hur stora de är och hur länge de syns (sekunder)
    public float distanceBetweenPieces = 1.4f;
    public float pieceSize = 1f;
    public float pieceSeconds = 0.8f;

    public float damage = 15f;

    // Ljudet får vara tomt
    public AudioClip startSound;

    private Transform player;
    private float secondsPassed = 0f;
    private float frontDistance = 0f;
    private int numberOfPieces = 0;
    private bool hasHitPlayer = false;

    private void Awake()
    {
        // Den första biten är bara en mall som kopieras
        pieceModel.SetActive(false);
        warningLine.transform.localScale = new Vector3(width, 1f, length);
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }

    // Anropas av bossen, så att skadan blir den som står på attacken
    public void SetDamage(float newDamage)
    {
        damage = newDamage;
    }

    private void Update()
    {
        secondsPassed += Time.deltaTime;

        if (secondsPassed < warningSeconds)
        {
            return;
        }

        if (numberOfPieces == 0)
        {
            warningLine.SetActive(false);

            if (startSound != null)
            {
                AudioSource.PlayClipAtPoint(startSound, transform.position);
            }
        }

        if (frontDistance < length)
        {
            frontDistance += speed * Time.deltaTime;
            CreateNewPieces();
            CheckPlayer();
        }

        // Hela raden tas bort när den sista biten har försvunnit
        float totalSeconds = warningSeconds + length / speed + pieceSeconds + 0.5f;

        if (secondsPassed > totalSeconds)
        {
            Destroy(gameObject);
        }
    }

    private void CreateNewPieces()
    {
        while (numberOfPieces * distanceBetweenPieces < frontDistance)
        {
            Vector3 position = transform.position + transform.forward * numberOfPieces * distanceBetweenPieces;

            // Lite åt sidan ibland, så att raden inte blir spikrak
            position += transform.right * Random.Range(-0.3f, 0.3f);
            position.y = GroundFinder.FindHeight(position, transform);

            Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            GameObject piece = Instantiate(pieceModel, position, rotation, transform);
            piece.transform.localScale = Vector3.one * pieceSize * Random.Range(0.8f, 1.15f);
            piece.SetActive(true);

            GrowAndShrink growAndShrink = piece.AddComponent<GrowAndShrink>();
            growAndShrink.lifeSeconds = pieceSeconds;

            numberOfPieces = numberOfPieces + 1;
        }
    }

    private void CheckPlayer()
    {
        if (player == null || hasHitPlayer)
        {
            return;
        }

        Vector3 toPlayer = player.position - transform.position;

        // Hur långt fram och hur långt åt sidan spelaren står, räknat från där raden börjar
        float forwardDistance = Vector3.Dot(toPlayer, transform.forward);
        float sideDistance = Mathf.Abs(Vector3.Dot(toPlayer, transform.right));

        bool frontIsHere = Mathf.Abs(forwardDistance - frontDistance) < 1.2f;
        bool isInTheWay = sideDistance < width / 2f + 0.3f;
        bool isLowEnough = toPlayer.y < 3f;

        if (frontIsHere && isInTheWay && isLowEnough)
        {
            hasHitPlayer = true;
            player.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }
    }
}
