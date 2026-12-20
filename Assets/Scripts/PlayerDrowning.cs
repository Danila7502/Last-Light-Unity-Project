using UnityEngine;
using System.Collections;

public class PlayerDrowning : MonoBehaviour
{
    [Header("Настройки зоны")]
    public Transform islandCenter;
    public float warningDistance = 15f;   // Зона предупреждения (текст)
    public float dangerDistance = 30f;    // Зона смерти
    
    [Header("Предупреждения в воде")]
    [Tooltip("Минимальное время между предупреждениями (защита от спама)")]
    public float warningCooldown = 30f; 
    
    private float lastWarningTime = -999f; // Время последнего показа предупреждения
    private bool wasInWarningZone = false; // Был ли игрок в зоне предупреждения (> 15м)
    private readonly string[] waterThoughts = { 
        "water_warn_1", "water_warn_2", "water_warn_3", "water_warn_4", "water_warn_5" 
    };

    [Header("Эффект плавания")]
    public Transform cameraToBob;
    public float bobSpeed = 1.5f;
    public float bobAmplitude = 0.15f;
    private float initialCameraY;

    [Header("Таймер и UI")]
    public float maxDangerTime = 2f;
    public VignetteController vignetteController;
    
    [Header("Звук")]
    public WaterAudioController waterAudio;
    public AudioClip drowningSound;
    
    [Header("Ссылки")]
    public GameObject drowningText;
    public FadeController fadeController;
    public PlayerMovement playerMovement;
    public PlayerInteraction playerInteraction;
    public FlashlightManager flashlightManager;
    public Transform respawnPoint;

    private bool isInWater = false;
    private bool isDrowning = false;
    private float dangerTimer = 0f;
    private CharacterController characterController;
    private AudioSource playerAudio;

    public bool IsInWater() { return isInWater; }

    void Start()
    {
        if (islandCenter == null)
        {
            GameObject centerObj = new GameObject("IslandCenter");
            centerObj.transform.position = Vector3.zero;
            islandCenter = centerObj.transform;
        }

        characterController = GetComponent<CharacterController>();
        playerAudio = GetComponent<AudioSource>();
        
        if (drowningText != null) drowningText.SetActive(false);
        if (vignetteController != null) vignetteController.Hide();

        if (cameraToBob != null)
        {
            initialCameraY = cameraToBob.localPosition.y;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Water")) EnterWaterLogic();
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Water")) ExitWaterLogic();
    }

    void EnterWaterLogic()
    {
        isInWater = true;
        if (playerMovement != null) playerMovement.allowCrouch = false;
        if (waterAudio != null) waterAudio.EnterWater();
    }

    void ExitWaterLogic()
    {
        isInWater = false;
        dangerTimer = 0f;
        wasInWarningZone = false; // Сбрасываем при выходе из воды
        
        if (vignetteController != null) vignetteController.FadeOut(0.5f);
        if (playerMovement != null) playerMovement.allowCrouch = true;
        if (waterAudio != null) waterAudio.ExitWater();
    }

    void Update()
    {
        if (isDrowning) return;

        // Эффект покачивания камеры в воде
        if (isInWater && cameraToBob != null)
        {
            float bobOffset = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            Vector3 currentPos = cameraToBob.localPosition;
            currentPos.y = initialCameraY + bobOffset;
            cameraToBob.localPosition = currentPos;
        }

        if (isInWater)
        {
            float distanceToCenter = Vector3.Distance(transform.position, islandCenter.position);

            // 1. ЗОНА СМЕРТИ (> 30 метров)
            if (distanceToCenter > dangerDistance)
            {
                if (vignetteController != null)
                {
                    vignetteController.StartPulsing(Color.red, 0.3f, 0.7f, 6f);
                }

                dangerTimer += Time.deltaTime;
                if (dangerTimer >= maxDangerTime)
                {
                    StartCoroutine(Drown());
                }
            }
            // 2. ЗОНА ПРЕДУПРЕЖДЕНИЯ (от 15 до 30 метров)
            else if (distanceToCenter > warningDistance)
            {
                // Синяя виньетка
                if (vignetteController != null)
                {
                    vignetteController.StartPulsing(new Color(0.2f, 0.4f, 0.8f), 0.1f, 0.3f, 2f);
                }

                // Проверяем, пересек ли игрок границу (был < 15, стал > 15)
                if (!wasInWarningZone)
                {
                    wasInWarningZone = true;
                    
                    // Проверяем кулдаун
                    float timeSinceLastWarning = Time.time - lastWarningTime;
                    if (timeSinceLastWarning >= warningCooldown)
                    {
                        TriggerRandomWaterThought();
                        lastWarningTime = Time.time;
                    }
                }
            }
            // 3. БЕЗОПАСНАЯ ЗОНА ВОДЫ (< 15 метров)
            else
            {
                if (vignetteController != null) vignetteController.FadeOut(0.3f);
                dangerTimer = 0f;
                wasInWarningZone = false; // Сбрасываем, чтобы при повторном отплытии текст снова сработал
            }
        }
    }

    private void TriggerRandomWaterThought()
    {
        string randomThoughtId = waterThoughts[Random.Range(0, waterThoughts.Length)];
        ThoughtsManager.TriggerThought(randomThoughtId);
    }

    IEnumerator Drown()
    {
        isDrowning = true;
        DisablePlayerControl();

        if (playerAudio != null && drowningSound != null)
        {
            playerAudio.PlayOneShot(drowningSound);
        }

        if (drowningText != null) drowningText.SetActive(true);
        if (vignetteController != null) vignetteController.Hide();
        if (waterAudio != null) waterAudio.ExitWater();

        yield return StartCoroutine(fadeController.FadeOut());
        yield return new WaitForSeconds(2f);

        ResetGame();
    }

    void DisablePlayerControl()
    {
        if (playerMovement != null) playerMovement.enabled = false;
        if (playerInteraction != null) playerInteraction.enabled = false;
        if (flashlightManager != null) 
        {
            flashlightManager.ForceTurnOff();
            flashlightManager.enabled = false;
        }
    }

    void EnablePlayerControl()
    {
        if (playerMovement != null) 
        {
            playerMovement.enabled = true;
            playerMovement.allowCrouch = true;
        }
        if (playerInteraction != null) playerInteraction.enabled = true;
        if (flashlightManager != null) flashlightManager.enabled = true;
    }

    void ResetGame()
    {
        if (respawnPoint != null)
        {
            if (characterController != null) characterController.enabled = false;
            transform.position = respawnPoint.position;
            transform.rotation = respawnPoint.rotation;
            if (characterController != null) characterController.enabled = true;
        }

        EnablePlayerControl();

        if (drowningText != null) drowningText.SetActive(false);
        
        StartCoroutine(fadeController.OpenEyes());

        isDrowning = false;
        isInWater = false;
        dangerTimer = 0f;
        wasInWarningZone = false;
    }
}