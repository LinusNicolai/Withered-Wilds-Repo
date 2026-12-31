//using UnityEngine;
//using UnityEngine.SceneManagement;

//public class PlayerMovement : MonoBehaviour
//{
//    public CharacterController controller;  // Referens till CharacterController-komponenten
//    public float mouseSensitivity = 1f;

//    Vector3 velocity;                       // Håller koll på fall och hopp (Y-led)
//    bool isGrounded;

//    //--Walking variables--
//    public float currentSpeed;
//    public float walkingSpeed = 4f;
//    public float runningSpeed = 5.5f;
//    public float crouchSpeed = 1.25f;

//    //--Jumping variables--
//    public float gravityStrength = -20f;
//    public float jumpHeight = 0.5f;

//    //--Crouching variables--
//    private float crouchScale = 0.9f;
//    private float normalScale = 1.8f;
//    private bool isCrouching = false;

//    //--Stamina variables--
//    public bool isExhausted = false;
//    public float currentStamina;
//    public float maxStamina = 100f;
//    public float staminaRegenRate = 25f;
//    public float jumpStaminaCost = 5f;
//    public float sprintStaminaCost = 15f;   // per sekund

//    void Start()
//    {
//        Cursor.lockState = CursorLockMode.Locked;
//        currentStamina = maxStamina;
//        currentSpeed = walkingSpeed;
//    }

//    void Update()
//    {
//        // 1. Läs av musen och vrid spelaren i sidled
//        float mouseX = Input.GetAxis("Mouse X");
//        float rotation = mouseX * mouseSensitivity;
//        transform.Rotate(0f, rotation, 0f);

//        // 2. Kolla om spelaren står på marken (Unity räknar ut det själv)
//        isGrounded = controller.isGrounded;

//        // 3. Starta om scenen med T
//        if (Input.GetKeyDown(KeyCode.T))
//        {
//            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
//        }

//        // 4. Håll spelaren fast mot marken när den står still
//        if (isGrounded && velocity.y < 0)
//        {
//            velocity.y = -2f;
//        }

//        //RÄTTT RÄTT RÄÄTT 
//        if (isGrounded)
//        {
//            Debug.Log("Is Grounded");
//        }

//        // 5. Hoppa (kostar stamina)
//        if (Input.GetButtonDown("Jump") && isGrounded)
//        {
//            currentStamina -= jumpStaminaCost;
//            velocity.y = Mathf.Sqrt(-2f * jumpHeight * gravityStrength); // Fysikformel för hopphöjd ( mgh = mv^2 / 2 )
//        }

//        // 6. Tyngdkraft: dra spelaren neråt
//        velocity.y += gravityStrength * Time.deltaTime;

//        // 7. Huka (växla med vänster Ctrl)
//        if (Input.GetKeyDown(KeyCode.LeftControl))
//        {
//            if (isCrouching == false)
//            {
//                controller.height = crouchScale;
//                isCrouching = true;
//            }
//            else
//            {
//                controller.height = normalScale;
//                isCrouching = false;
//            }
//        }

//        // 8. Läs av tangenterna (W/S = framåt/bakåt, A/D = sidled)
//        float forward = Input.GetAxisRaw("Vertical");
//        float sideways = Input.GetAxisRaw("Horizontal");

//        // 9. Räkna ut riktningen i förhållande till spelaren
//        Vector3 direction = transform.right * sideways + transform.forward * forward;
//        direction = direction.normalized;

//        // 10. Spring om Shift hålls, spelaren inte är trött eller hukar, och rör sig
//        bool isRunning = Input.GetKey(KeyCode.LeftShift) && !isExhausted && !isCrouching && direction.magnitude > 0;

//        // 11. Välj hastighet
//        if (isCrouching)
//        {
//            currentSpeed = crouchSpeed;
//        }
//        else if (isRunning)
//        {
//            currentSpeed = runningSpeed;
//        }
//        else
//        {
//            currentSpeed = walkingSpeed;
//        }

//        // 12. Stamina: dra av när man springer, fyll på annars
//        if (isRunning)
//        {
//            currentStamina -= sprintStaminaCost * Time.deltaTime;
//        }
//        else if (currentStamina < maxStamina)
//        {
//            currentStamina += staminaRegenRate * Time.deltaTime;
//        }

//        // 13. Trött när stamina är slut, ok igen vid 25
//        if (currentStamina <= 0)
//        {
//            currentStamina = 0;
//            isExhausted = true;
//        }
//        if (isExhausted && currentStamina >= 25f)
//        {
//            isExhausted = false;
//        }

//        // 14. Flytta spelaren: sidled/framåt och fall/hopp i ett enda Move
//        Vector3 movement = direction * currentSpeed;
//        movement.y = velocity.y;
//        controller.Move(movement * Time.deltaTime);
//    }
//}