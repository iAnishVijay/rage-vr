using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

[RequireComponent(typeof(CharacterController))]
public class ArmSwingerXR_Jump : MonoBehaviour
{
    [Header("Movement Settings")]
    public float controllerSpeedForMaxSpeed = 3f;
    public float maxSpeed = 3f;
    public float singleHandCoefficient = 0.7f;
    public float bothHandCoefficient = 1.0f;
    public AnimationCurve movementCurve = AnimationCurve.Linear(0, 0, 1, 1);

    [Header("Jump Settings")]
    public float jumpHeight = 1.2f;
    public float gravity = -9.81f;
    public XRNode jumpButtonNode = XRNode.RightHand;   // RightHand = A, LeftHand = X

    [Header("Ground Settings")]
    public LayerMask groundMask;
    public float groundCheckDistance = 0.2f;

    private Vector3 leftPrevPos, rightPrevPos;
    private bool leftValid, rightValid;
    private CharacterController controller;

    private float verticalVelocity;
    private bool isGrounded;
    private Transform head; // Main Camera reference

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        head = Camera.main.transform; // headset forward use करेंगे
    }

    void FixedUpdate()
    {
        // ===== Movement from arm swinging =====
        Vector3 move = ArmSwingMovement();

        // ===== Gravity & Jump =====
        CheckGround();
        if (isGrounded && verticalVelocity < 0)
        {
            verticalVelocity = -2f; 
        }

        if (isGrounded && GetJumpInput())
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        verticalVelocity += gravity * Time.fixedDeltaTime;
        move.y = verticalVelocity * Time.fixedDeltaTime;

        // ===== Apply Movement =====
        controller.Move(move);
    }

    private Vector3 ArmSwingMovement()
    {
        Vector3 leftPos, rightPos;
        bool leftTracked = TryGetDevicePosition(XRNode.LeftHand, out leftPos);
        bool rightTracked = TryGetDevicePosition(XRNode.RightHand, out rightPos);

        float moveAmount = 0f;
        bool moved = false;

        if (leftTracked && rightTracked)
        {
            if (leftValid && rightValid)
            {
                float leftChange = Vector3.Distance(leftPrevPos, leftPos);
                float rightChange = Vector3.Distance(rightPrevPos, rightPos);

                float leftMove = CalcMove(leftChange);
                float rightMove = CalcMove(rightChange);

                moveAmount = (leftMove + rightMove) / 2f * bothHandCoefficient;
                moved = true;
            }
            leftValid = rightValid = true;
            leftPrevPos = leftPos;
            rightPrevPos = rightPos;
        }
        else if (leftTracked)
        {
            if (leftValid)
            {
                float change = Vector3.Distance(leftPrevPos, leftPos);
                moveAmount = CalcMove(change) * singleHandCoefficient;
                moved = true;
            }
            leftValid = true;
            leftPrevPos = leftPos;
        }
        else if (rightTracked)
        {
            if (rightValid)
            {
                float change = Vector3.Distance(rightPrevPos, rightPos);
                moveAmount = CalcMove(change) * singleHandCoefficient;
                moved = true;
            }
            rightValid = true;
            rightPrevPos = rightPos;
        }

        if (moved && moveAmount > 0.001f)
        {
            // 👉 अब Headset (Main Camera) का forward लेंगे
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            return forward * moveAmount;
        }

        return Vector3.zero;
    }

    private float CalcMove(float change)
    {
        float speedPerSec = change / Time.fixedDeltaTime;
        float t = Mathf.Clamp01(speedPerSec / controllerSpeedForMaxSpeed);
        return Mathf.Lerp(0, maxSpeed, movementCurve.Evaluate(t)) * Time.fixedDeltaTime;
    }

    private bool TryGetDevicePosition(XRNode node, out Vector3 pos)
    {
        InputDevice dev = InputDevices.GetDeviceAtXRNode(node);
        if (dev.TryGetFeatureValue(CommonUsages.devicePosition, out pos))
            return true;
        pos = Vector3.zero;
        return false;
    }

    private void CheckGround()
    {
        Vector3 origin = transform.position + Vector3.down * (controller.height / 2f - controller.radius + 0.05f);
        isGrounded = Physics.CheckSphere(origin, groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore);
    }

    private bool GetJumpInput()
    {
        InputDevice dev = InputDevices.GetDeviceAtXRNode(jumpButtonNode);

        // ✅ A / X button (primaryButton)
        if (dev.TryGetFeatureValue(CommonUsages.primaryButton, out bool primaryPressed) && primaryPressed)
            return true;

        // ✅ Thumbstick press (primary2DAxisClick)
        if (dev.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool stickClick) && stickClick)
            return true;

        return false;
    }
}
