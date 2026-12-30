using UnityEngine;

// Djuret strövar runt på sin plats: går en bit, står still och tittar, går en bit till.
// AnimalAnimation byter själv mellan att stå, gå och springa.
[RequireComponent(typeof(AnimalAnimation))]
public class AnimalWander : MonoBehaviour
{
    // Mitten av området och hur långt bort djuret får gå (meter)
    public Vector3 homePosition;
    public float homeRadius = 14f;

    // Så länge står djuret still mellan promenaderna (sekunder)
    public float shortestPause = 3f;
    public float longestPause = 10f;

    public float turnSpeed = 90f;

    // Skygga djur springer iväg när spelaren kommer nära
    public bool runsFromPlayer = false;
    public float scareDistance = 7f;

    private AnimalAnimation animalAnimation;
    private Transform player;
    private Vector3 targetPosition;
    private float pauseLeft;
    private bool isWalking = false;
    private bool isScared = false;

    private void Start()
    {
        animalAnimation = GetComponent<AnimalAnimation>();

        if (homePosition == Vector3.zero)
        {
            homePosition = transform.position;
        }

        GameObject playerObject = GameObject.FindWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }

        pauseLeft = Random.Range(0f, longestPause);
    }

    private void Update()
    {
        if (animalAnimation.isDead)
        {
            return;
        }

        CheckIfScared();

        if (isWalking)
        {
            WalkToTarget();
            return;
        }

        pauseLeft -= Time.deltaTime;

        if (pauseLeft <= 0f)
        {
            ChooseNewTarget();
        }
    }

    private void CheckIfScared()
    {
        if (!runsFromPlayer || player == null || isScared)
        {
            return;
        }

        Vector3 awayFromPlayer = transform.position - player.position;
        awayFromPlayer.y = 0f;

        if (awayFromPlayer.magnitude < scareDistance)
        {
            isScared = true;
            isWalking = true;

            // Spring bort från spelaren, men inte för långt hemifrån
            Vector3 wantedPosition = transform.position + awayFromPlayer.normalized * 12f;
            Vector3 fromHome = wantedPosition - homePosition;

            targetPosition = homePosition + Vector3.ClampMagnitude(fromHome, homeRadius * 1.5f);
        }
    }

    private void ChooseNewTarget()
    {
        Vector2 randomPoint = Random.insideUnitCircle * homeRadius;

        targetPosition = homePosition + new Vector3(randomPoint.x, 0f, randomPoint.y);
        isWalking = true;
    }

    private void WalkToTarget()
    {
        Vector3 toTarget = targetPosition - transform.position;
        toTarget.y = 0f;

        if (toTarget.magnitude < 0.6f)
        {
            StopAndRest();
            return;
        }

        float speed = isScared ? animalAnimation.runSpeed : animalAnimation.walkSpeed;
        float currentTurnSpeed = isScared ? turnSpeed * 4f : turnSpeed;

        // Vänd dig mot målet och gå framåt
        Quaternion wantedRotation = Quaternion.LookRotation(toTarget);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, wantedRotation, currentTurnSpeed * Time.deltaTime);

        Vector3 nextPosition = transform.position + transform.forward * speed * Time.deltaTime;
        float groundHeight = GroundFinder.FindHeight(nextPosition, transform);

        // Är det en vägg, ett stup eller vatten framför? Vänd om
        bool isTooSteep = Mathf.Abs(groundHeight - transform.position.y) > 0.6f;
        bool isWater = groundHeight < 0.3f;

        if (isTooSteep || isWater)
        {
            transform.Rotate(0f, 150f * Time.deltaTime, 0f);
            StopAndRest();
            return;
        }

        nextPosition.y = Mathf.Lerp(transform.position.y, groundHeight, 12f * Time.deltaTime);
        transform.position = nextPosition;
    }

    private void StopAndRest()
    {
        isWalking = false;
        isScared = false;
        pauseLeft = Random.Range(shortestPause, longestPause);
    }
}
