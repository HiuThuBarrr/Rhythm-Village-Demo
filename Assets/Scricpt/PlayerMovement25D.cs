using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement25D : MonoBehaviour
{
    public bool canMove = true;
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] private float gravity = 20f;

    [Header("Camera Orbit Khi Nhảy")]
    [SerializeField] private CinemachineCamera orbitCam;
    [SerializeField] private float orbitSpeed = 45f;

    [Header("Input")]
    [SerializeField] private InputAction moveAction;

    private Animator animator;
    private CharacterController controller;
    private Vector3 velocity;
    private CinemachineOrbitalFollow orbitalFollow;
    private bool isDancingAndOrbiting = false;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();

        if (orbitCam != null)
        {
            orbitalFollow = orbitCam.GetComponent<CinemachineOrbitalFollow>();
        }

        if (moveAction == null || moveAction.bindings.Count == 0)
        {
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");
        }
    }

    private void OnEnable()
    {
        moveAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
    }

    private void ToggleDanceAndOrbit()
    {
        isDancingAndOrbiting = !isDancingAndOrbiting;

        if (isDancingAndOrbiting)
        {
            if (animator != null)
            {
                animator.ResetTrigger("Dance");
                animator.SetTrigger("Dance");
            }

            if (orbitCam != null)
            {
                // Đặt lại góc bắt đầu xoay ngay phía sau lưng camera chính
                if (orbitalFollow != null)
                {
                    orbitalFollow.HorizontalAxis.Value = 0f;
                }
                orbitCam.Priority = 25; // Cao hơn hẳn CM_PlayerFollow (10)
            }
        }
        else
        {
            StopDanceAndOrbit();
        }
    }

    private void StopDanceAndOrbit()
    {
        isDancingAndOrbiting = false;
        if (orbitCam != null)
        {
            orbitCam.Priority = 0;
        }
    }

    private void Update()
    {
        if (!canMove)
        {
            if (animator != null) animator.SetFloat("Speed", 0f);
            if (isDancingAndOrbiting) StopDanceAndOrbit();
            return;
        }

        // Bấm N 1 lần để bật nhảy + orbit, bấm N lần nữa để tắt
        if (Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame)
        {
            ToggleDanceAndOrbit();
        }

        Vector2 inputVector = moveAction.ReadValue<Vector2>();
        Vector3 moveDirection = new Vector3(inputVector.x, 0f, inputVector.y).normalized;

        if (animator != null)
        {
            animator.SetFloat("Speed", moveDirection.magnitude);
        }

        // Di chuyển WASD sẽ tự ngắt Orbit và trả camera về góc 2.5D
        if (moveDirection.magnitude >= 0.1f)
        {
            if (isDancingAndOrbiting) StopDanceAndOrbit();

            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        // Xoay quỹ đạo camera khi đang nhảy
        if (isDancingAndOrbiting && orbitalFollow != null)
        {
            orbitalFollow.HorizontalAxis.Value += orbitSpeed * Time.deltaTime;
        }

        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -2f;
        else
            velocity.y -= gravity * Time.deltaTime;

        Vector3 finalMove = (moveDirection * moveSpeed) + velocity;
        controller.Move(finalMove * Time.deltaTime);
    }
}