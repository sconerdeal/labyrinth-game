using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class animationStateController : MonoBehaviour
{

    public Animator animator;


    // Update is called once per frame
    void Update()
    {
        float z = Input.GetAxis("Vertical");
        bool isRunning = animator.GetBool("isRunning");
        bool isWalking = animator.GetBool("isWalking");
        bool runPressed = Input.GetKey("left shift");
        if (!isWalking && z > 0)
        {
            
            animator.SetBool("isWalking", true);
        }
        if(isWalking && z==0)
        {
            animator.SetBool("isWalking", false);
        }

        // for running
        if(!isRunning && (z > 0 && runPressed))
        {
            animator.SetBool("isRunning", true);
        }
        if (isRunning && (z == 0 || !runPressed))
        {
            animator.SetBool("isRunning", false);
        }
    }
}
