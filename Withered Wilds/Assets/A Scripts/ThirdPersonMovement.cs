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
    private float rollSpeed = 0f;         // Rullningens fart just nu
    private float rollTimer = 0f;         // Hur länge man har rullat
    private bool isRolling = false;       // Sant medan spelaren rullar
    private Vector3 rollDirection;        // Hållet man rullar åt

    //--Pick up variables--
    public int WoodCount = 0;             // Antal trä
    public int StoneCount = 0;            // Antal sten
    private GameObject nearbyItem;        // Saken som ligger nära spelaren

    /// <summary>
    /// Körs en gång när spelet startar
    /// </summary>
    void Start()                          // Körs en gång när spelet startar
    {
        Cursor.lockState = CursorLockMode.Locked;  // Lås muspekaren mitt på skärmen
        CurrentStamina = MaxStamina;      // Börja med full stamina
        CurrentSpeed = WalkingSpeed;      // Använd gåfart

        // Kom ihåg hur spelaren ser ut när den står upp
        normalScale = Controller.height;     // Spara höjden
        standingCenter = Controller.center;  // Spara mitten
    }

    /// <summary>
    /// Körs en gång per bild. Varje rad är en sak som spelaren kan göra
    /// </summary>
    void Update()                         // Körs en gång per bild
    {
        RestartScene();                   // Starta om med T
        TurnWithMouse();                  // Vrid med musen
        

        CheckGround();                    // Kolla marken
        Jump();                           // Hoppa
        ApplyGravity();                   // Lägg på tyngdkraft
        Crouch();                         // Huka

        ReadMovementKeys();               // Läs tangenterna
        ChooseSpeed();                    // Välj fart
        UpdateStamina();                  // Uppdatera stamina

        Roll();                           // Rulla
        PickUp();                         // Plocka upp
        MovePlayer();                     // Flytta spelaren
    }

    //==================== GAME ====================

    /// <summary>
    /// Starta om scenen med T
    /// </summary>
    void RestartScene()                   // Startar om scenen
    {
        if (Input.GetKeyDown(KeyCode.T))  // Om man trycker på T
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);  // Ladda om scenen som är öppen
        }
    }

    void Die()
    {
        //spelaren dör
    }


    //==================== RÖRELSE ====================

    /// <summary>
    /// Läs av musen och vrid spelaren i sidled
    /// </summary>
    void TurnWithMouse()                  // Vrider spelaren i sidled
    {
        float mouseX = Input.GetAxis("Mouse X");  // Hur mycket musen har flyttats i sidled
        float rotation = mouseX * MouseSensitivity;  // Räkna ut hur mycket spelaren ska vridas

        transform.Rotate(0f, rotation, 0f);  // Vrid spelaren runt Y-axeln
    }


    /// <summary>
    /// Kolla om spelaren står på marken eller är i luften
    /// </summary>
    void CheckGround()                    // Kollar om spelaren står på marken
    {
        isGrounded = Controller.isGrounded;  // Fråga CharacterController om den rör marken

        if (isGrounded)                   // Om spelaren står på marken
        {
            Debug.Log("Is Grounded");     // Skriv ut i Console
            Land();                       // Kör koden för marken
        }
    }

    /// <summary>
    /// Spelaren har marken under fötterna
    /// </summary>
    void Land()                           // Körs när spelaren har mark under fötterna
    {
        // Håll spelaren fast mot marken när den står still
        if (velocity.y < 0)               // Om spelaren är på väg neråt
        {
            velocity.y = -2f;             // Håll spelaren tryckt mot marken
        }
    }

    /// <summary>
    /// Spelaren kan bara göra en sak i taget: hoppa, rulla eller plocka upp
    /// </summary>
    bool CanStartAction()                 // Svarar på om man får göra något nytt
    {
        return isGrounded && !isRolling;  // Ja om man står på marken och inte rullar
    }

    /// <summary>
    /// Hoppa med mellanslag (kostar stamina)
    /// </summary>
    void Jump()                           // Sköter hoppet
    {
        if (Input.GetButtonDown("Jump") && CanStartAction())  // Om man trycker mellanslag och får hoppa
        {
            CurrentStamina -= JumpStaminaCost;  // Dra av stamina
            velocity.y = Mathf.Sqrt(-2f * JumpHeight * GravityStrength);  // Farten uppåt som ger rätt hopphöjd
        }
    }

    /// <summary>
    /// Tyngdkraft: dra spelaren neråt
    /// </summary>
    void ApplyGravity()                   // Sköter tyngdkraften
    {
        velocity.y += GravityStrength * Time.deltaTime;  // Fallet blir snabbare för varje bild
    }

    /// <summary>
    /// Huka (växla med vänster Ctrl)
    /// </summary>
    void Crouch()                         // Växlar mellan att huka och stå
    {
        if (Input.GetKeyDown(KeyCode.LeftControl))  // Om man trycker vänster Ctrl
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
    void CrouchDown()                     // Gör spelaren låg
    {
        isCrouching = true;               // Kom ihåg att man hukar
        Controller.height = crouchScale;  // Sänk höjden

        // Flytta ner mitten, så att fötterna är kvar på marken
        Controller.center = standingCenter + Vector3.down * (normalScale - crouchScale) / 2f;  // Flytta ner mitten
    }

    /// <summary>
    /// Gör spelaren hög igen
    /// </summary>
    void StandUp()                        // Gör spelaren hög igen
    {
        isCrouching = false;              // Kom ihåg att man står
        Controller.height = normalScale;  // Vanlig höjd
        Controller.center = standingCenter;  // Vanlig mitt
    }

    /// <summary>
    /// Läs av tangenterna (W/S = framåt/bakåt, A/D = sidled)
    /// </summary>
    void ReadMovementKeys()               // Läser W, A, S och D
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
    bool IsMoving()                       // Svarar på om man trycker åt något håll
    {
        return direction.magnitude > 0;   // Ja om riktningen har en längd
    }

    /// <summary>
    /// Välj hastighet: huka, springa eller gå
    /// </summary>
    void ChooseSpeed()                    // Väljer rätt fart
    {
        // Spring om Shift hålls, spelaren inte är trött eller hukar, och rör sig
        isRunning = Input.GetKey(KeyCode.LeftShift) && !IsExhausted && !isCrouching && IsMoving();  // Sant om alla villkor stämmer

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
    void UpdateStamina()                  // Sköter stamina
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
    void MovePlayer()                     // Flyttar spelaren
    {
        Vector3 movement = direction * CurrentSpeed;  // Riktning gånger fart

        if (isRolling)                    // Om man rullar
        {
            movement = rollDirection * rollSpeed;  // Rullningen bestämmer rörelsen
        }

        movement.y = velocity.y;          // Lägg till hopp och fall
        Controller.Move(movement * Time.deltaTime);  // Flytta spelaren
    }


    //==================== RULLA ====================

    /// <summary>
    /// Rulla med C, åt det håll man trycker på
    /// </summary>
    void Roll()                           // Sköter rullningen
    {
        if (Input.GetKeyDown(KeyCode.C) && CanStartAction())  // Om man trycker C och får rulla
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
    void StartRoll()                      // Förbereder en ny rullning
    {
        isRolling = true;                 // Nu rullar man
        rollTimer = 0f;                   // Nollställ tiden
        rollDirection = direction;        // Rulla dit man trycker

        // Trycker man inte åt något håll blir det rakt fram
        if (!IsMoving())                  // Om man står still
        {
            rollDirection = transform.forward;  // Rulla rakt fram
        }
    }

    /// <summary>
    /// Snabbast i början och långsammare mot slutet
    /// </summary>
    void ContinueRoll()                   // Körs varje bild under rullningen
    {
        rollSpeed = Mathf.Lerp(RollStartSpeed, RollEndSpeed, rollTimer / RollTime);  // Farten går mjukt från start till slut
        rollTimer += Time.deltaTime;      // Räkna tiden

        if (rollTimer >= RollTime)        // Om tiden är slut
        {
            isRolling = false;            // Sluta rulla
        }
    }

    //==================== PLOCKA UPP ====================

    /// <summary>
    /// Plocka upp med E, om det ligger något nära
    /// </summary>
    void PickUp()                         // Sköter upplockning
    {
        if (Input.GetKeyDown(KeyCode.E) && nearbyItem != null && CanStartAction())  // Om man trycker E nära en sak
        {
            GrabItem();                   // Plocka upp saken
        }
    }

    /// <summary>
    /// Räkna materialet och ta bort saken
    /// </summary>
    void GrabItem()                       // Räknar och tar bort saken
    {
        if (nearbyItem.name.StartsWith("Pickup_Sticks"))  // Om namnet börjar som en pinne
        {
            WoodCount += 1;               // Ett trä till
        }
        else                              // Annars
        {
            StoneCount += 1;              // Annars en sten till
        }

        Destroy(nearbyItem);              // Ta bort saken från scenen
        nearbyItem = null;                // Ingen sak är nära längre
    }

    /// <summary>
    /// Unity anropar den här medan spelaren står i en osynlig bubbla (trigger)
    /// </summary>
    void OnTriggerStay(Collider other)    // Körs så länge man är inne i en trigger
    {
        if (other.name.StartsWith("Pickup"))  // Om det är något man kan plocka upp
        {
            nearbyItem = other.gameObject;  // Spara saken
        }
    }

    /// <summary>
    /// Unity anropar den här när spelaren lämnar bubblan
    /// </summary>
    void OnTriggerExit(Collider other)    // Körs när man lämnar en trigger
    {
        if (other.gameObject == nearbyItem)  // Om det var den sparade saken
        {
            nearbyItem = null;            // Ingen sak är nära längre
        }
    }
}