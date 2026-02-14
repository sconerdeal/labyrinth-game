using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using UnityEngine;
using UnityEngine.UIElements;

public class PlayerMovement : MonoBehaviour
{

    public CharacterController controller;
    public Transform groundCheck;

    public float groundDistance = 0.1f;
    float speed = 40f; // buvo 12f

    public LayerMask groundMask;

    Vector3 velocity;
    bool isGrounded;
    float gravity = -19.62f;
    float jumpVelocity = 40f; //buvo 10f;

    // Update is called once per frame
    void Update()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");




        Vector3 move = transform.right * x + transform.forward * z;

        controller.Move(move * speed * Time.deltaTime);




        // gravity implementation
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);


        if (Input.GetButton("Jump"))//&& isGrounded) // jumping
        {
            velocity.y = jumpVelocity;
        }
        if (Input.GetKeyDown(KeyCode.LeftShift))//&& isGrounded) // falling down
        {
            velocity.y = -jumpVelocity;
        }
    }
}
