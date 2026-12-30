//using UnityEngine;

//public class PlayerMovement : MonoBehaviour
//{
//    public CharacterController controller;
//    public float speed = 6f;
//    public float mouseSensitivity = 1f;

//    void Update()
//    {
//        // 1. Läs av musen och vrid spelaren i sidled
//        float mouseX = Input.GetAxis("Mouse X");
//        float rotation = mouseX * mouseSensitivity;
//        transform.Rotate(0f, rotation, 0f);

//        // 2. Läs av tangenterna (W/S = framåt/bakåt, A/D = sidled)
//        float forward = Input.GetAxisRaw("Vertical");
//        float sideways = Input.GetAxisRaw("Horizontal");

//        // 3. Räkna ut riktningen i förhållande till spelaren
//        Vector3 direction = transform.right * sideways + transform.forward * forward;
//        direction = direction.normalized;

//        // 4. Flytta spelaren
//        Vector3 movement = direction * speed * Time.deltaTime;
//        controller.Move(movement);
//    }
//}