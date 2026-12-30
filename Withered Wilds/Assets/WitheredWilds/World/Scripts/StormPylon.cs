using UnityEngine;

// En pylon som tänds med en gnista när spelaren kommer nära
public class StormPylon : MonoBehaviour
{
    // Den lysande kristallen. Den är släckt från början
    public GameObject spark;
    public AudioClip sparkSound;
    public float lightDistance = 17f;

    private Transform player;
    private bool isLit = false;

    private void Start()
    {
        spark.SetActive(false);
        InvokeRepeating("LookForPlayer", 0.5f, 0.2f);
    }

    private void LookForPlayer()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindWithTag("Player");

            if (playerObject == null)
            {
                return;
            }

            player = playerObject.transform;
        }

        bool playerIsClose = Vector3.Distance(player.position, transform.position) < lightDistance;

        if (playerIsClose && !isLit)
        {
            LightUp();
        }
    }

    private void LightUp()
    {
        isLit = true;
        spark.SetActive(true);

        if (sparkSound != null)
        {
            AudioSource.PlayClipAtPoint(sparkSound, spark.transform.position, 0.7f);
        }

        // Pylonen fortsätter lysa, så den behöver inte leta längre
        CancelInvoke("LookForPlayer");
    }
}
