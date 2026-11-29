using UnityEngine;
using System.Collections;

public class PlayerDrowning : MonoBehaviour
{
    [Header("Настройки зоны")]
    public Transform islandCenter;
    public float dangerDistance = 30f;
    
    [Header("Эффект плавания")]
    public Transform cameraToBob;
    public float bobSpeed = 1.5f;
    public float bobAmplitude = 0.15f;
    private float initialCameraY;

    [Header("Таймер и UI")]
    public float maxDangerTime = 2f;
    public VignetteController vignetteController;
    
    [Header("Звук")]
    public WaterAudioController waterAudio; // Ссылка на контроллер звука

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

    // Этот метод нужен для FootstepSounds
    public bool IsInWater()
    {
        return isInWater;
    }

    void Start()
    {
        if (islandCenter == null)
        {
            GameObject centerObj = new GameObject("IslandCenter");
            centerObj.transform.position = Vector3.zero;
            islandCenter = centerObj.transform;
        }

        characterController = GetComponent<CharacterController>();
        
        if (drowningText != null) drowningText.SetActive(false);
        if (vignetteController != null) vignetteController.Hide();

        if (cameraToBob != null)
        {
            initialCameraY = cameraToBob.localPosition.y;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Water"))
        {
            EnterWaterLogic();
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Water"))
        {
            ExitWaterLogic();
        }
    }

    // Логика входа в воду
    void EnterWaterLogic()
    {
        isInWater = true;
        if (playerMovement != null) playerMovement.allowCrouch = false;
        
        // Запускаем звук плавания
        if (waterAudio != null) waterAudio.EnterWater();
    }

    // Логика выхода из воды
    void ExitWaterLogic()
    {
        isInWater = false;
        dangerTimer = 0f;
        if (vignetteController != null) vignetteController.FadeOut(0.5f);
        
        if (playerMovement != null) playerMovement.allowCrouch = true;
        
        // Останавливаем звук плавания
        if (waterAudio != null) waterAudio.ExitWater();
    }

    void Update()
    {
        if (isDrowning) return;

        // Покачивание камеры (работает ТОЛЬКО если мы в воде)
        if (isInWater && cameraToBob != null)
        {
            float bobOffset = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            Vector3 currentPos = cameraToBob.localPosition;
            currentPos.y = initialCameraY + bobOffset;
            cameraToBob.localPosition = currentPos;
        }

        // Логика опасности (только если мы в воде)
        if (isInWater)
        {
            float distanceToCenter = Vector3.Distance(transform.position, islandCenter.position);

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
            else
            {
                if (vignetteController != null) vignetteController.FadeOut(0.3f);
                dangerTimer = 0f;
            }
        }
    }

    IEnumerator Drown()
    {
        isDrowning = true;
        DisablePlayerControl();

        if (drowningText != null) drowningText.SetActive(true);
        if (vignetteController != null) vignetteController.Hide();
        
        // При утоплении тоже выключаем звук плавания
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
        
        StartCoroutine(fadeController.FadeIn());

        isDrowning = false;
        isInWater = false;
        dangerTimer = 0f;
    }
}