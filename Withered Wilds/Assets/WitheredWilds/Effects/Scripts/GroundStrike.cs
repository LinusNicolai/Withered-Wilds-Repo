using UnityEngine;

// Först syns en varning på marken. Efter en stund slår något upp ur marken eller ner från himlen.
// Spring därifrån för att slippa skada.
public class GroundStrike : MonoBehaviour
{
    // Barnen i prefaben: ringen (eller skuggan) som varnar och modellen som slår till
    public GameObject warningRing;
    public GameObject strikeModel;

    public float warningSeconds = 1f;
    public float strikeSeconds = 0.9f;

    // 0 = växer upp ur marken. Större tal = faller ner från så här många meter, till exempel en istapp
    public float fallHeight = 0f;
    public float fallSeconds = 0.45f;

    public float radius = 1.8f;
    public float damage = 20f;

    // Ljudet får vara tomt
    public AudioClip strikeSound;

    private float secondsPassed = 0f;
    private bool hasStruck = false;
    private Vector3 modelSize;

    // Awake körs före Start, så att modellen inte hinner blinka till innan varningen
    private void Awake()
    {
        modelSize = strikeModel.transform.localScale;
        strikeModel.SetActive(false);
        warningRing.transform.localScale = new Vector3(radius, 1f, radius);
    }

    private void Update()
    {
        secondsPassed += Time.deltaTime;

        if (!hasStruck)
        {
            ShowWarning();

            if (secondsPassed >= warningSeconds)
            {
                Strike();
            }

            return;
        }

        float strikeTime = secondsPassed - warningSeconds;

        // Växer snabbt upp och krymper sedan i slutet
        float growing = Mathf.Clamp01(strikeTime / 0.1f);

        if (fallHeight > 0f)
        {
            // En istapp som har fallit är redan stor
            growing = 1f;
        }

        float shrinking = Mathf.Clamp01((strikeSeconds - strikeTime) / 0.25f);

        strikeModel.transform.localScale = modelSize * Mathf.Min(growing, shrinking);

        if (strikeTime > strikeSeconds)
        {
            Destroy(gameObject);
        }
    }

    private void ShowWarning()
    {
        if (fallHeight <= 0f)
        {
            // Ringen snurrar långsamt medan den varnar
            warningRing.transform.Rotate(0f, 60f * Time.deltaTime, 0f);
            return;
        }

        // Skuggan växer ju närmare istappen kommer
        float progress = secondsPassed / warningSeconds;
        float shadowSize = Mathf.Lerp(0.2f, 1f, progress) * radius;
        warningRing.transform.localScale = new Vector3(shadowSize, 1f, shadowSize);

        // Själva fallet är alldeles i slutet av varningen
        float secondsLeft = warningSeconds - secondsPassed;

        if (secondsLeft < fallSeconds)
        {
            float height = fallHeight * secondsLeft / fallSeconds;
            strikeModel.SetActive(true);
            strikeModel.transform.localPosition = Vector3.up * height;
        }
    }

    private void Strike()
    {
        hasStruck = true;
        strikeModel.transform.localPosition = Vector3.zero;
        strikeModel.SetActive(true);
        warningRing.SetActive(false);

        if (strikeSound != null)
        {
            AudioSource.PlayClipAtPoint(strikeSound, transform.position);
        }

        GameObject player = GameObject.FindWithTag("Player");

        if (player == null)
        {
            return;
        }

        Vector3 toPlayer = player.transform.position - transform.position;
        bool isClose = new Vector2(toPlayer.x, toPlayer.z).magnitude < radius;
        bool isLowEnough = toPlayer.y < 3f;

        if (isClose && isLowEnough)
        {
            player.SendMessage("TakeDamage", damage, SendMessageOptions.DontRequireReceiver);
        }
    }
}
