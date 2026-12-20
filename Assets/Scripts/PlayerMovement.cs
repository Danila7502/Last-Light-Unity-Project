using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(AudioSource))] // Гарантируем наличие звука
public class PlayerMovement : MonoBehaviour
{
    public float walkSpeed = 4f;
    public float mouseSensitivity = 2f;
    public float gravity = -9.81f;
    public float jumpHeight = 1.2f;
    public Transform cameraHolder;

    [Header("Урон от падения")]
    public VignetteController vignetteController;
    public float fallDamageThreshold = -12f;
    public float fallDamageIntensity = 0.5f;
    public AudioClip fallImpactSound; // <-- НОВЫЙ ЗВУК УДАРА

    [SerializeField] private float crouchHeight = 1.05f;
    [SerializeField] private float crouchSpeed = 2f;

    private CharacterController controller;
    private Vector3 velocity;
    private float xRotation;

    public void WakeAt(Vector3 position, Quaternion facing)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, facing);
        velocity = Vector3.zero;
        xRotation = 0;
        cameraHolder.localRotation = Quaternion.identity;
        controller.enabled = true;
    }
    private float standingHeight;
    private Vector3 standingCenter;
    private float standingCameraY;
    private bool crouching;
    private bool wasGrounded;
    
    private AudioSource playerAudio; // <-- Ссылка на звук игрока

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        playerAudio = GetComponent<AudioSource>(); // <-- Получаем звук
        
        standingHeight = controller.height;
        standingCenter = controller.center;
        standingCameraY = cameraHolder.localPosition.y;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        wasGrounded = controller.isGrounded;
    }

    private void Update()
    {
        float sensitivity = mouseSensitivity * GameSettings.Sensitivity;
        float mouseX = Input.GetAxis("Mouse X") * sensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivity;

        // Инверсия мыши по Y
        if (GameSettings.InvertMouse)
            mouseY = -mouseY;

        xRotation = Mathf.Clamp(xRotation - mouseY, -90f, 90f);

        cameraHolder.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);
        UpdateCrouch();

        bool isGrounded = controller.isGrounded;
        
        // Проверяем приземление после падения
        if (isGrounded && !wasGrounded && velocity.y < fallDamageThreshold)
        {
            // 1. Показываем виньетку
            if (vignetteController != null)
            {
                vignetteController.FlashDamage(Color.red, fallDamageIntensity, 0.5f);
            }
            
            // 2. Играем звук удара
            if (playerAudio != null && fallImpactSound != null)
            {
                // Немного меняем высоту тона для разнообразия
                playerAudio.pitch = Random.Range(0.9f, 1.05f);
                playerAudio.PlayOneShot(fallImpactSound);
            }
        }
        
        wasGrounded = isGrounded;

        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 move = transform.right * x + transform.forward * z;
        controller.Move(move * (crouching ? crouchSpeed : walkSpeed) * Time.deltaTime);

        if (isGrounded && velocity.y < 0f)
            velocity.y = -2f;
        if (Input.GetButtonDown("Jump") && isGrounded && !crouching)
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    private void UpdateCrouch()
    {
        if (!allowCrouch)
        {
            SetCrouching(false);
            return;
        }

        bool held = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        SetCrouching(held || (crouching && !CanStand()));

        Vector3 eye = cameraHolder.localPosition;
        float target = standingCameraY - (standingHeight - controller.height);
        eye.y = Mathf.MoveTowards(eye.y, target, 4f * Time.deltaTime);
        cameraHolder.localPosition = eye;
    }

    private void SetCrouching(bool next)
    {
        if (next == crouching) return;

        crouching = next;
        controller.height = crouching ? Mathf.Clamp(crouchHeight, controller.radius * 2f, standingHeight) : standingHeight;
        controller.center = standingCenter - Vector3.up * ((standingHeight - controller.height) * 0.5f);
    }

    private bool CanStand()
    {
        float radius = controller.radius;
        Vector3 start = transform.TransformPoint(controller.center + Vector3.up * (controller.height * 0.5f - radius));
        Vector3 end = transform.TransformPoint(standingCenter + Vector3.up * (standingHeight * 0.5f - radius));
        float clearance = Mathf.Max(0.01f, radius - controller.skinWidth * 0.5f);
        float worldRadius = clearance * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        foreach (Collider hit in Physics.OverlapCapsule(start, end, worldRadius, Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit != controller && !hit.transform.IsChildOf(transform))
                return false;
        }
        return true;
    }

    public bool allowCrouch = true;
}
