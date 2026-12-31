using UnityEngine;

// Rullar undan åt det håll man trycker på: framåt, bakåt, vänster eller höger.
// När spelaren ska ta skada kan du kolla: if (playerDodgeRoll.isRolling) så missar attacken.
[DefaultExecutionOrder(50)]
public class PlayerDodgeRoll : MonoBehaviour
{
    public Animator animator;
    public PlayerModelAnimation playerModelAnimation;

    // Spelarens ljud. Får vara tom
    public PlayerModelSounds playerModelSounds;

    // Byt knapp i Inspector om du vill
    public KeyCode rollKey = KeyCode.C;

    public float rollDistance = 4f;
    public float rollTime = 0.8f;
    public float timeBetweenRolls = 0.15f;

    public bool isRolling = false;
    public bool isHoldingDirection = false;

    // Hållet som figuren tittar åt medan den rullar
    public Vector3 lookDirection = Vector3.forward;

    private CharacterController characterController;
    private Vector3 rollDirection = Vector3.forward;
    private Vector3 lastPosition;
    private float rollTimer = 0f;
    private float waitTimer = 0f;

    private void Start()
    {
        characterController = GetComponentInParent<CharacterController>();
        lastPosition = characterController.transform.position;
    }

    private void Update()
    {
        Vector3 keyDirection = ReadKeyDirection();
        isHoldingDirection = keyDirection.magnitude > 0f;

        waitTimer -= Time.deltaTime;

        if (isRolling)
        {
            ContinueRoll();
        }
        else if (Input.GetKeyDown(rollKey) && waitTimer <= 0f && playerModelAnimation.isGrounded)
        {
            StartRoll(keyDirection);
        }

        lastPosition = characterController.transform.position;
    }

    // Samma håll som i rörelse-skriptet: W/S = framåt/bakåt, A/D = sidled
    private Vector3 ReadKeyDirection()
    {
        float forward = Input.GetAxisRaw("Vertical");
        float sideways = Input.GetAxisRaw("Horizontal");

        Vector3 direction = characterController.transform.right * sideways + characterController.transform.forward * forward;
        direction.y = 0f;

        return direction.normalized;
    }

    private void StartRoll(Vector3 keyDirection)
    {
        Vector3 modelForward = playerModelAnimation.transform.forward;
        modelForward.y = 0f;
        modelForward = modelForward.normalized;

        rollDirection = keyDirection;

        // Trycker man inte åt något håll blir det rakt fram
        if (keyDirection.magnitude == 0f)
        {
            rollDirection = modelForward;
        }

        isRolling = true;
        rollTimer = 0f;

        PlayRollAnimation(modelForward);

        if (playerModelSounds != null)
        {
            playerModelSounds.PlayDodge();
        }
    }

    // Väljer animation efter vinkeln mellan dit figuren tittar och dit den ska rulla
    private void PlayRollAnimation(Vector3 modelForward)
    {
        float angle = Vector3.SignedAngle(modelForward, rollDirection, Vector3.up);
        string animationName;

        if (Mathf.Abs(angle) <= 50f)
        {
            animationName = "Roll";
            lookDirection = rollDirection;
        }
        else if (Mathf.Abs(angle) >= 130f)
        {
            animationName = "Roll_Back";
            lookDirection = -rollDirection;
        }
        else if (angle > 0f)
        {
            animationName = "Roll_Right";
            lookDirection = Quaternion.Euler(0f, -90f, 0f) * rollDirection;
        }
        else
        {
            animationName = "Roll_Left";
            lookDirection = Quaternion.Euler(0f, 90f, 0f) * rollDirection;
        }

        animator.CrossFadeInFixedTime(animationName, 0.14f);
    }

    private void ContinueRoll()
    {
        rollTimer += Time.deltaTime;

        // Snabbast i början och långsammare mot slutet
        float progress = Mathf.Clamp01(rollTimer / rollTime);
        float averageSpeed = rollDistance / rollTime;
        float rollSpeed = Mathf.Lerp(averageSpeed * 1.4f, averageSpeed * 0.6f, progress);

        // Ditt rörelse-skript har redan flyttat spelaren lite. Här rättas det, så att det blir rullningens fart
        Vector3 alreadyMoved = characterController.transform.position - lastPosition;
        Vector3 movement = rollDirection * rollSpeed * Time.deltaTime - alreadyMoved;

        // Lite neråt, så att spelaren håller sig kvar på marken
        movement.y = -1f * Time.deltaTime;

        characterController.Move(movement);

        if (rollTimer >= rollTime)
        {
            isRolling = false;
            waitTimer = timeBetweenRolls;
        }
    }
}
