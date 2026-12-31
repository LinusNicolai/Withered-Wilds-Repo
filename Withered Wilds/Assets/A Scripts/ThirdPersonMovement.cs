using UnityEngine;                        // Ger tillgång till Unitys funktioner
using UnityEngine.SceneManagement;        // Behövs för att kunna ladda om scenen

public class PlayerMovement : MonoBehaviour  // Klassen som styr spelaren
{
    public CharacterController Controller;  // Referens till CharacterController-komponenten
    public float MouseSensitivity = 1f;   // Hur snabbt musen vrider spelaren

    private Vector3 velocity;             // Håller koll på fall och hopp (Y-led)
    private Vector3 direction;            // Hållet som spelaren trycker åt
    private bool isGrounded;              // Sant när spelaren står på marken

    //--Walking variables--
    public float CurrentSpeed;            // Farten just nu
    public float WalkingSpeed = 4f;       // Fart när man går
    public float RunningSpeed = 5.5f;     // Fart när man springer
    public float CrouchSpeed = 1.25f;     // Fart när man hukar
    private bool isRunning = false;       // Sant när spelaren springer
    private bool isRunToggledOn = false;  // Sant när spring är påslaget med Shift

    //--Jumping variables--
    public float GravityStrength = -20f;  // Tyngdkraften, minus betyder neråt
    public float JumpHeight = 0.5f;       // Hur högt man hoppar

    //--Crouching variables--
    private float crouchScale = 0.9f;     // Spelarens höjd när den hukar
    private float normalScale = 1.8f;     // Spelarens höjd när den står
    private bool isCrouching = false;     // Sant när spelaren hukar
    private Vector3 standingCenter;       // Kapselns mitt

    //--Stamina variables--
    public bool IsExhausted = false;        // Sant när spelaren är trött
    public float CurrentStamina;            // Stamina just nu
    public float MaxStamina = 100f;         // Så mycket stamina man kan ha
    public float StaminaRegenRate = 25f;    // Hur mycket stamina man får tillbaka per sekund

    public float JumpStaminaCost = 5f;      // Vad ett hopp kostar i stamina
    public float SwordStaminaCost = 5f;     // Vad ett svärd kostar i stamina
    public float SpearStaminaCost = 3f;     // Vad ett spjut kostar i stamina
    public float HammerStaminaCost = 10f;   // Vad ett hammre kostar i stamina
    public float BowStaminaCost = 1f;       // Vad ett pilbåge kostar i stamina

    public float RunStaminaCost = 10f;      // Vad det kostar att löpa per sekund
    public float SprintStaminaCost = 15f;   // Vad det kostar att springa per sekund

    //--Roll variables--
    public float RollTime = 0.8f;         // Hur länge en rullning varar
    public float RollStartSpeed = 7f;     // Farten i början av rullningen
    public float RollEndSpeed = 3f;       // Farten i slutet av rullningen
    private float rollSpeed;              // Rullningens fart just nu
    private float rollTimer;              // Hur länge man har rullat
    private bool isRolling = false;       // Sant medan spelaren rullar
    private Vector3 rollDirection;        // Hållet man rullar åt

    //--Animation variables--
    public Animator PlayerAnimator;       // Spelar upp animationerna
    public Transform PlayerModel;         // Figuren som syns
    public float TurnSpeed = 12f;         // Hur snabbt figuren vänder sig
    private float smoothSpeed = 0f;       // Farten, men den ändras mjukt
    private float timeInAir = 0f;         // Hur länge man har varit i luften
    private bool isInAir = false;         // Sant när man hoppar eller faller
    private Quaternion modelRotation;     // Dit figuren tittar just nu
    private Quaternion targetRotation;    // Dit figuren ska titta

    /// <summary>
    /// Körs en gång när spelet startar
    /// </summary>
    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;  // Lås muspekaren mitt på skärmen
        CurrentStamina = MaxStamina;      // Börja med full stamina
        CurrentSpeed = WalkingSpeed;      // Använd gåfart

        // Kom ihåg hur spelaren ser ut när den står upp
        normalScale = Controller.height;     // Spara höjden
        standingCenter = Controller.center;  // Spara mitten

        // Figuren tittar åt samma håll som spelaren från början
        modelRotation = transform.rotation;   // Nuvarande riktning
        targetRotation = transform.rotation;  // Önskad riktning
    }

    /// <summary>
    /// Körs en gång per bild. Varje rad är en sak som spelaren kan göra
    /// </summary>
    void Update()
    {
        RestartScene();                   // Starta om med T
        TurnWithMouse();                  // Vrid med musen
        CheckGround();                    // Kolla marken
        Jump();                           // Hoppa
        ApplyGravity();                   // Lägg på tyngdkraft
        CrouchManager();                  // Huka
        // CrouchDown()
        // StandUp()
        ReadMovementKeys();               // Läs tangenterna
        ChooseSpeed();                    // Välj fart
        // IsMoving()
        UpdateStamina();                  // Uppdatera stamina
        Roll();                           // Rulla
        // StartRoll()
        ////IsMoving()
        // ContinueRoll()
        MovePlayer();                     // Flytta spelaren

        UpdateAnimations();               // Skicka värden till Animatorn
        TurnModel();                      // Vänd figuren
    }

    //==================== GAME ====================

    /// <summary>
    /// Starta om scenen med T
    /// </summary>
    void RestartScene()
    {
        if (Input.GetKeyDown(KeyCode.T))  // Om man trycker på T
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);  // Ladda om scenen som är öppen
        }
    }

    /// <summary>
    /// Spelaren dör och tappar [...]
    /// </summary>
    void Die()
    {
        //spelaren dör
    }


    //==================== RÖRELSE ====================

    /// <summary>
    /// Läs av musen och vrid spelaren i sidled
    /// </summary>
    void TurnWithMouse()
    {
        float mouseX = Input.GetAxis("Mouse X");       // Hur mycket musen har flyttats i sidled
        float rotation = mouseX * MouseSensitivity;    // Räkna ut hur mycket spelaren ska vridas

        transform.Rotate(0f, rotation, 0f);  // Vrid spelaren runt Y-axeln
    }


    /// <summary>
    /// Kolla om spelaren står på marken eller är i luften
    /// </summary>
    void CheckGround()
    {
        isGrounded = Controller.isGrounded;  // Fråga CharacterController om den rör marken

        if (isGrounded && velocity.y < 0)     // Om spelaren står på marken och faller
        {
            velocity.y = -2f;             // Håll spelaren tryckt mot marken
        }

        if (isGrounded)                   // Om man står på marken
        {
            timeInAir = 0f;               // Nollställ tiden i luften
            isInAir = false;              // Man är inte i luften
        }
        else                              // Annars
        {
            timeInAir += Time.deltaTime;  // Räkna tiden i luften

            if (timeInAir > 0.2f)         // Små gupp ska inte räknas som att falla
            {
                isInAir = true;           // Nu faller man
            }
        }
    }


    /// <summary>
    /// Hoppa med mellanslag (kostar stamina)
    /// </summary>
    void Jump()
    {
        if (Input.GetButtonDown("Jump") && isGrounded && !isRolling)  // Om man trycker mellanslag och får hoppa
        {
            CurrentStamina -= JumpStaminaCost;  // Dra av stamina
            velocity.y = Mathf.Sqrt(-2f * JumpHeight * GravityStrength);  // Farten uppåt som ger rätt hopphöjd

            isInAir = true;               // Nu är man i luften
            PlayJumpAnimation();          // Spela hoppet
        }
    }

    /// <summary>
    /// Tyngdkraft: dra spelaren neråt
    /// </summary>
    void ApplyGravity()
    {
        velocity.y += GravityStrength * Time.deltaTime;  // Fallet blir snabbare för varje bild
    }

    /// <summary>
    /// Huka (växla med vänster Ctrl när man inte springer)
    /// </summary>
    void CrouchManager()
    {
        if (Input.GetKeyDown(KeyCode.LeftControl) && !isRunning)  // Ctrl hukar bara när man inte springer
        {
            if (isCrouching == false)     // Om man står upp
            {
                CrouchDown();             // Huka ner
            }
            else                          // Annars
            {
                StandUp();                // Res dig upp
            }
        }
    }

    /// <summary>
    /// Gör spelaren låg
    /// </summary>
    void CrouchDown()
    {
        isCrouching = true;               // Kom ihåg att man hukar
        Controller.height = crouchScale;  // Sänk höjden

        // Flytta ner mitten, så att fötterna är kvar på marken
        Controller.center = standingCenter + Vector3.down * (normalScale - crouchScale) / 2f;  // Flytta ner mitten
    }

    /// <summary>
    /// Gör spelaren hög igen
    /// </summary>
    void StandUp()
    {
        isCrouching = false;              // Kom ihåg att man står
        Controller.height = normalScale;  // Vanlig höjd
        Controller.center = standingCenter;  // Vanlig mitt
    }

    /// <summary>
    /// Rulla med C, eller Ctrl när man springer
    /// </summary>
    void Roll()
    {
        bool pressedRollKey = Input.GetKeyDown(KeyCode.C);                                  // Tryckte på C
        bool pressedCtrlWhileRunning = Input.GetKeyDown(KeyCode.LeftControl) && isRunning;  // Ctrl medan man springer

        if ((pressedRollKey || pressedCtrlWhileRunning) && isGrounded && !isRolling)  // Om man får rulla
        {
            StartRoll();                  // Starta rullningen
        }

        if (isRolling)                    // Om man rullar
        {
            ContinueRoll();               // Fortsätt rulla
        }
    }

    /// <summary>
    /// Förbereder en ny rullning
    /// </summary>
    void StartRoll()
    {
        isRolling = true;                 // Nu rullar man
        rollTimer = 0f;                   // Nollställ tiden
        rollDirection = direction;        // Rulla dit man trycker

        // Trycker man inte åt något håll blir det rakt fram
        if (!IsMoving())                  // Om man står still
        {
            rollDirection = PlayerModel.forward;  // Rulla dit figuren tittar
        }

        PlayRollAnimation();              // Spela rullningen
    }

    /// <summary>
    /// Snabbast i början och långsammare mot slutet
    /// </summary>
    void ContinueRoll()
    {
        rollSpeed = Mathf.Lerp(RollStartSpeed, RollEndSpeed, rollTimer / RollTime);  // Farten går mjukt från start till slut
        rollTimer += Time.deltaTime;      // Räkna tiden

        if (rollTimer >= RollTime)        // Om tiden är slut
        {
            isRolling = false;            // Sluta rulla
        }
    }

    /// <summary>
    /// Läs av tangenterna (W/S = framåt/bakåt, A/D = sidled)
    /// </summary>
    void ReadMovementKeys()
    {
        float forward = Input.GetAxisRaw("Vertical");  // W ger 1, S ger -1
        float sideways = Input.GetAxisRaw("Horizontal");  // D ger 1, A ger -1

        // Räkna ut riktningen i förhållande till spelaren
        direction = transform.right * sideways + transform.forward * forward;  // Riktningen utifrån spelaren
        direction = direction.normalized;  // Längden blir 1 så det inte går snabbare snett
    }

    /// <summary>
    /// Trycker spelaren på någon av tangenterna W, A, S eller D?
    /// </summary>
    bool IsMoving()
    {
        return direction.magnitude > 0;   // Ja om riktningen har en längd
    }

    /// <summary>
    /// Välj hastighet: huka, springa eller gå
    /// </summary>
    void ChooseSpeed()
    {
        if (Input.GetKeyDown(KeyCode.LeftShift))  // Om man trycker på Shift
        {
            isRunToggledOn = !isRunToggledOn;     // Slå på eller av spring
        }

        if (IsExhausted)                          // Om man är trött
        {
            isRunToggledOn = false;               // Stäng av spring
        }

        // Spring om det är påslaget, spelaren inte hukar och rör sig
        isRunning = isRunToggledOn && !isCrouching && IsMoving();  // Sant om alla villkor stämmer

        if (isCrouching)                  // Om man hukar
        {
            CurrentSpeed = CrouchSpeed;   // Använd hukfart
        }
        else if (isRunning)               // Annars om man springer
        {
            CurrentSpeed = RunningSpeed;  // Använd springfart
        }
        else                              // Annars
        {
            CurrentSpeed = WalkingSpeed;  // Använd gåfart
        }
    }

    /// <summary>
    /// Stamina: dra av när man springer, fyll på annars
    /// </summary>
    void UpdateStamina()
    {
        if (isRunning)                    // Om man springer
        {
            CurrentStamina -= RunStaminaCost * Time.deltaTime;  // Minska stamina
        }
        else if (CurrentStamina < MaxStamina)  // Annars om stamina inte är full
        {
            CurrentStamina += StaminaRegenRate * Time.deltaTime;  // Fyll på stamina
        }

        // Trött när stamina är slut, ok igen vid 25
        if (CurrentStamina <= 0)          // Om stamina är slut
        {
            CurrentStamina = 0;           // Låt den inte bli mindre än 0
            IsExhausted = true;           // Nu är man trött
        }

        if (IsExhausted && CurrentStamina >= 25f)  // Om man är trött men har fått tillbaka 25
        {
            IsExhausted = false;          // Nu är man inte trött längre
        }
    }

    /// <summary>
    /// Flytta spelaren: sidled/framåt och fall/hopp i ett enda Move
    /// </summary>
    void MovePlayer()
    {
        Vector3 movement = direction * CurrentSpeed;  // Riktning gånger fart

        if (isRolling)                    // Om man rullar
        {
            movement = rollDirection * rollSpeed;  // Rullningen bestämmer rörelsen
        }

        movement.y = velocity.y;          // Lägg till hopp och fall
        Controller.Move(movement * Time.deltaTime);  // Flytta spelaren
    }


    //==================== ANIMATIONER ====================

    /// <summary>
    /// Skickar värden till Animatorn, som sedan väljer rätt animation
    /// </summary>
    void UpdateAnimations()
    {
        float targetSpeed = 0f;           // Farten är 0 om man står still

        if (IsMoving())                   // Om man rör sig
        {
            targetSpeed = CurrentSpeed;   // Använd spelarens fart
        }

        // Ändra farten lite i taget, så att gång tonas mjukt över till löpning
        smoothSpeed = Mathf.Lerp(smoothSpeed, targetSpeed, 10f * Time.deltaTime);  // Närma sig farten

        PlayerAnimator.SetFloat("Speed", smoothSpeed);        // Skicka farten
        PlayerAnimator.SetBool("IsMoving", IsMoving());       // Rör man sig?
        PlayerAnimator.SetBool("IsCrouching", isCrouching);   // Hukar man?
        PlayerAnimator.SetBool("IsInAir", isInAir);           // Är man i luften?
    }

    /// <summary>
    /// Vänder figuren mjukt åt det håll den går
    /// </summary>
    void TurnModel()
    {
        if (IsMoving() && !isRolling)     // Om man går och inte rullar
        {
            targetRotation = Quaternion.LookRotation(direction);  // Titta dit man går
        }

        modelRotation = Quaternion.Slerp(modelRotation, targetRotation, TurnSpeed * Time.deltaTime);  // Vrid lite i taget
        PlayerModel.rotation = modelRotation;  // Vrid figuren
    }

    /// <summary>
    /// Väljer hopp på stället eller hopp i farten
    /// </summary>
    void PlayJumpAnimation()
    {
        string jumpAnimation = "Jump";    // Vanligt hopp

        if (smoothSpeed > 1.5f)           // Om man har fart
        {
            jumpAnimation = ChooseRunningJump();  // Välj hopp med rätt fot
        }

        PlayerAnimator.CrossFadeInFixedTime(jumpAnimation, 0.08f);  // Tona över till hoppet
    }

    /// <summary>
    /// Svarar med vilket hopp som passar foten som är på marken
    /// </summary>
    string ChooseRunningJump()
    {
        float stepProgress = PlayerAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime % 1f;  // Hur långt in i steget, 0 till 1

        if (stepProgress > 0.15f && stepProgress < 0.65f)  // Första delen av steget
        {
            return "Jump_Left_Foot";      // Hoppa med vänster
        }

        return "Jump_Right_Foot";         // Annars höger
    }

    /// <summary>
    /// Väljer rullning efter vinkeln mellan figuren och rullriktningen
    /// </summary>
    void PlayRollAnimation()
    {
        float angle = Vector3.SignedAngle(PlayerModel.forward, rollDirection, Vector3.up);  // Vinkeln i grader
        string rollAnimation;             // Namnet på animationen

        if (Mathf.Abs(angle) < 50f)       // Rulla framåt
        {
            rollAnimation = "Roll";
            targetRotation = Quaternion.LookRotation(rollDirection);
        }
        else if (Mathf.Abs(angle) > 130f) // Rulla bakåt
        {
            rollAnimation = "Roll_Back";
            targetRotation = Quaternion.LookRotation(-rollDirection);
        }
        else if (angle > 0)               // Rulla åt höger
        {
            rollAnimation = "Roll_Right";
            targetRotation = modelRotation;
        }
        else                              // Rulla åt vänster
        {
            rollAnimation = "Roll_Left";
            targetRotation = modelRotation;
        }

        PlayerAnimator.CrossFadeInFixedTime(rollAnimation, 0.14f);  // Tona över till rullningen
    }
}