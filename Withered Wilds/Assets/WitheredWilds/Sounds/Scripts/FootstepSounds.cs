using UnityEngine;

// Spelar steg när spelaren går. Ljudet beror på vilket område man är i och om man går på en bro.
// Lägg skriptet på spelaren.
[RequireComponent(typeof(AudioSource))]
public class FootstepSounds : MonoBehaviour
{
    public AudioClip[] grassSteps;
    public AudioClip[] sandSteps;
    public AudioClip[] stoneSteps;
    public AudioClip[] snowSteps;
    public AudioClip[] woodSteps;

    // Hur många meter det är mellan varje steg
    public float stepLength = 2.1f;

    [Range(0f, 1f)] public float volume = 0.45f;

    private AudioSource audioSource;
    private Vector3 lastPosition;
    private float distanceSinceStep = 0f;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        lastPosition = transform.position;
    }

    private void Update()
    {
        // Räkna bara hur långt spelaren har gått längs marken
        Vector3 movement = transform.position - lastPosition;
        movement.y = 0f;
        lastPosition = transform.position;

        // Titta efter marken under spelaren
        RaycastHit groundHit;
        Vector3 rayStart = transform.position + Vector3.up * 0.5f;
        bool isOnGround = Physics.Raycast(rayStart, Vector3.down, out groundHit, 1.8f);

        if (!isOnGround)
        {
            return;
        }

        distanceSinceStep += movement.magnitude;

        if (distanceSinceStep >= stepLength)
        {
            distanceSinceStep = 0f;
            PlayStep(groundHit.collider.gameObject.name);
        }
    }

    private void PlayStep(string groundName)
    {
        AudioClip[] steps = ChooseSteps(groundName);

        if (steps == null || steps.Length == 0)
        {
            return;
        }

        int stepNumber = Random.Range(0, steps.Length);

        audioSource.pitch = Random.Range(0.94f, 1.06f);
        audioSource.PlayOneShot(steps[stepNumber], volume);
    }

    private AudioClip[] ChooseSteps(string groundName)
    {
        // Först: går man på något särskilt?
        if (groundName.StartsWith("Bridge_Wood") || groundName.StartsWith("Bridge_Rope") || groundName.StartsWith("Coast_Pier"))
        {
            return woodSteps;
        }

        if (groundName.StartsWith("Bridge") || groundName.StartsWith("Ruin") || groundName.StartsWith("Tree_Gate"))
        {
            return stoneSteps;
        }

        // Annars bestämmer området
        string areaName = "";

        if (MusicPlayer.instance != null)
        {
            areaName = MusicPlayer.instance.currentAreaName;
        }

        if (areaName == "Coast" || areaName == "Beach")
        {
            return sandSteps;
        }

        if (areaName == "Frostlands")
        {
            return snowSteps;
        }

        if (areaName == "Volcano" || areaName == "Storm")
        {
            return stoneSteps;
        }

        return grassSteps;
    }
}
