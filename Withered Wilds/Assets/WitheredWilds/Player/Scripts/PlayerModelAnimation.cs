using UnityEngine;

// Väljer rätt animation av sig självt: stå, gå, springa, smyga, hoppa, falla och landa.
// Skriptet mäter hur spelaren flyttas, så ditt eget rörelse-skript behöver inte ändras.
// Figuren vänder sig mjukt dit den går, medan kameran sitter kvar där den är.
[DefaultExecutionOrder(100)]
public class PlayerModelAnimation : MonoBehaviour
{
    public Animator animator;
    public PlayerDodgeRoll playerDodgeRoll;

    // Spelarens ljud. Får vara tom
    public PlayerModelSounds playerModelSounds;

    // Hastigheterna som animationerna är gjorda för (meter per sekund)
    public float walkSpeed = 2f;
    public float runSpeed = 5.5f;
    public float crouchSpeed = 1.25f;

    // Högre tal = figuren vänder sig snabbare
    public float turnSpeed = 12f;

    // Hur mycket figuren lutar sig i svängar (grader)
    public float maxLean = 10f;

    public bool isGrounded = true;
    public bool isCrouching = false;

    private CharacterController characterController;
    private Vector3 lastPosition;
    private Vector3 lookDirection;
    private float standingHeight;
    private float lastHeight;
    private float currentSpeed = 0f;
    private float smoothSpeed = 0f;
    private float verticalSpeed = 0f;
    private float timeInAir = 0f;
    private float heightChangeTimer = 0f;
    private float currentLean = 0f;
    private bool isInAir = false;

    private bool foundGround = false;
    private float groundHeight = 0f;
    private float feetOffset = 0f;

    private void Start()
    {
        characterController = GetComponentInParent<CharacterController>();
        standingHeight = characterController.height;
        lastHeight = characterController.height;
        lastPosition = characterController.transform.position;
        lookDirection = characterController.transform.forward;
    }

    private void Update()
    {
        if (Time.deltaTime <= 0f)
        {
            return;
        }

        CheckCrouching();
        FindGround();

        Vector3 movement = MeasureMovement();

        UpdateAirState();
        TurnModel(movement);
        PlaceFeetOnGround();
        UpdateAnimator();
    }

    // Spelaren hukar när dess CharacterController har blivit lägre
    private void CheckCrouching()
    {
        isCrouching = characterController.height < standingHeight * 0.75f;

        heightChangeTimer -= Time.deltaTime;

        if (characterController.height != lastHeight)
        {
            lastHeight = characterController.height;
            heightChangeTimer = 0.25f;
        }
    }

    // Räknar ut hur fort spelaren flyttas
    private Vector3 MeasureMovement()
    {
        Vector3 position = characterController.transform.position;
        Vector3 movement = position - lastPosition;
        lastPosition = position;

        verticalSpeed = movement.y / Time.deltaTime;

        movement.y = 0f;
        currentSpeed = movement.magnitude / Time.deltaTime;

        // Jämna ut farten, så att animationerna tonas mjukt mellan varandra
        smoothSpeed = Mathf.Lerp(smoothSpeed, currentSpeed, 10f * Time.deltaTime);

        return movement;
    }

    // Letar efter marken rakt under spelaren
    private void FindGround()
    {
        Vector3 rayStart = characterController.transform.TransformPoint(characterController.center);
        float rayLength = GetHalfHeight() + 0.6f;

        RaycastHit hit;
        foundGround = Physics.Raycast(rayStart, Vector3.down, out hit, rayLength, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        if (foundGround)
        {
            groundHeight = hit.point.y;
        }
    }

    private float GetHalfHeight()
    {
        return characterController.height * characterController.transform.lossyScale.y / 2f;
    }

    private float GetFeetHeight()
    {
        Vector3 center = characterController.transform.TransformPoint(characterController.center);

        // En CharacterController svävar lite över marken, därför dras skinWidth också bort
        return center.y - GetHalfHeight() - characterController.skinWidth;
    }

    private bool CheckGround()
    {
        if (characterController.isGrounded)
        {
            return true;
        }

        // Rör sig spelaren snabbt uppåt har den precis hoppat
        if (verticalSpeed > 2f)
        {
            return false;
        }

        // I luften räknas det först när fötterna nästan nuddar marken
        float allowedDistance = 0.25f;

        if (isInAir)
        {
            allowedDistance = 0.05f;
        }

        return foundGround && GetFeetHeight() - groundHeight < allowedDistance;
    }

    private void UpdateAirState()
    {
        isGrounded = CheckGround();

        // När spelaren hukar eller reser sig flyttas den lite upp och ner. Det är inget hopp
        if (heightChangeTimer > 0f)
        {
            isGrounded = true;
        }

        if (isGrounded)
        {
            if (isInAir)
            {
                isInAir = false;
                PlayLandSound();
            }

            timeInAir = 0f;
            return;
        }

        timeInAir += Time.deltaTime;

        if (isInAir)
        {
            return;
        }

        if (verticalSpeed > 2f)
        {
            isInAir = true;
            Jump();
        }
        else if (timeInAir > 0.15f)
        {
            // Spelaren har gått över en kant och faller
            isInAir = true;
        }
    }

    private void Jump()
    {
        string animationName = "Jump";

        if (currentSpeed > 1.5f)
        {
            animationName = ChooseRunningJump();
        }

        animator.CrossFadeInFixedTime(animationName, 0.08f);

        if (playerModelSounds != null)
        {
            playerModelSounds.PlayJump();
        }
    }

    // Hoppar med den fot som är på väg att skjuta ifrån, så att benen inte byter plats i luften
    private string ChooseRunningJump()
    {
        AnimatorStateInfo currentAnimation = animator.GetCurrentAnimatorStateInfo(0);

        // Hur långt in i steget figuren är, från 0 till 1. Vänster fot sätts ner vid 0 och höger vid 0,5
        float stepProgress = currentAnimation.normalizedTime % 1f;

        if (stepProgress > 0.15f && stepProgress < 0.65f)
        {
            return "Jump_Left_Foot";
        }

        return "Jump_Right_Foot";
    }

    private void PlayLandSound()
    {
        if (playerModelSounds != null)
        {
            playerModelSounds.PlayLand();
        }
    }

    // Vänder figuren mjukt mot hållet den går åt och lutar den i svängar
    private void TurnModel(Vector3 movement)
    {
        float currentTurnSpeed = turnSpeed;

        if (playerDodgeRoll.isRolling)
        {
            lookDirection = playerDodgeRoll.lookDirection;
            currentTurnSpeed = 30f;
        }
        else if (currentSpeed > 0.3f)
        {
            lookDirection = movement.normalized;
        }

        // Ta bort lutningen från förra bilden innan figuren vrids
        Vector3 oldForward = transform.forward;
        oldForward.y = 0f;

        Quaternion oldRotation = Quaternion.LookRotation(oldForward);
        Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
        Quaternion newRotation = Quaternion.Slerp(oldRotation, targetRotation, currentTurnSpeed * Time.deltaTime);

        // Lutar inåt i svängen, mer ju fortare det går
        float turnedAngle = Vector3.SignedAngle(oldForward, newRotation * Vector3.forward, Vector3.up);
        float turnedPerSecond = turnedAngle / Time.deltaTime;
        float targetLean = 0f;

        if (!playerDodgeRoll.isRolling)
        {
            targetLean = Mathf.Clamp(-turnedPerSecond * currentSpeed * 0.01f, -maxLean, maxLean);
        }

        currentLean = Mathf.Lerp(currentLean, targetLean, 8f * Time.deltaTime);

        transform.rotation = newRotation * Quaternion.Euler(0f, 0f, currentLean);
    }

    // Fötterna följer marken, även när spelaren hukar
    private void PlaceFeetOnGround()
    {
        float feetHeight = GetFeetHeight();
        float targetOffset = 0f;

        if (!isInAir && foundGround)
        {
            targetOffset = groundHeight - feetHeight;
        }

        if (heightChangeTimer > 0f)
        {
            // Spelaren hukar eller reser sig just nu, då ska fötterna stå helt stilla
            feetOffset = targetOffset;
        }
        else
        {
            feetOffset = Mathf.Lerp(feetOffset, targetOffset, 15f * Time.deltaTime);
        }

        Vector3 position = characterController.transform.TransformPoint(characterController.center);
        position.y = feetHeight + feetOffset;

        transform.position = position;
    }

    private void UpdateAnimator()
    {
        bool isMoving = currentSpeed > 0.3f;

        // Under en rullning flyttas spelaren hela tiden. Då räknas det om man håller in en riktning
        if (playerDodgeRoll.isRolling)
        {
            isMoving = playerDodgeRoll.isHoldingDirection;
        }

        animator.SetFloat("Speed", smoothSpeed);
        animator.SetFloat("StepRate", CalculateStepRate());
        animator.SetBool("IsMoving", isMoving);
        animator.SetBool("IsCrouching", isCrouching);
        animator.SetBool("IsInAir", isInAir);
    }

    // Spelar stegen snabbare eller långsammare, så att fötterna inte glider mot marken
    private float CalculateStepRate()
    {
        float clipSpeed = Mathf.Clamp(smoothSpeed, walkSpeed, runSpeed);

        if (isCrouching)
        {
            clipSpeed = crouchSpeed;
        }

        return Mathf.Clamp(currentSpeed / clipSpeed, 0.6f, 1.6f);
    }
}
