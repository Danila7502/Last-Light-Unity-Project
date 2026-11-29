using UnityEngine;
using System.Collections;

public class PlayerDrowning : MonoBehaviour
{
    [Header("Настройки")]
    public float drowningTime = 3f;       // Время до утопления
    public float sinkSpeed = 2f;          // Скорость погружения
    public Transform respawnPoint;        // Точка возрождения (пустой объект на старте)
    
    [Header("UI")]
    public GameObject drowningText;       // Текст "Вы утонули"
    public FadeController fadeController; // Ссылка на контроллер затемнения
    
    // Ссылки на конкретные скрипты игрока
    private PlayerMovement playerMovement;
    private PlayerInteraction playerInteraction;
    private FlashlightManager flashlightManager;
    private CharacterController characterController;

    private bool isInWater = false;
    private float timeInWater = 0f;
    private bool isDrowning = false;

    void Start()
    {
        // Получаем компоненты со игрока
        playerMovement = GetComponent<PlayerMovement>();
        playerInteraction = GetComponent<PlayerInteraction>();
        flashlightManager = GetComponent<FlashlightManager>();
        characterController = GetComponent<CharacterController>();
        
        if (drowningText != null)
        {
            drowningText.SetActive(false);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Water"))
        {
            isInWater = true;
            timeInWater = 0f;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Water"))
        {
            isInWater = false;
            timeInWater = 0f;
        }
    }

    void Update()
    {
        if (isDrowning) return;
        
        if (isInWater)
        {
            timeInWater += Time.deltaTime;
            
            // Проваливаемся вниз через CharacterController (который есть у PlayerMovement)
            if (characterController != null)
            {
                characterController.Move(Vector3.down * sinkSpeed * Time.deltaTime);
            }
            else
            {
                transform.position += Vector3.down * sinkSpeed * Time.deltaTime;
            }
            
            // Проверка: если время вышло, начинаем процесс утопления
            if (timeInWater >= drowningTime)
            {
                StartCoroutine(Drown());
            }
        }
    }

    IEnumerator Drown()
    {
        isDrowning = true;
        
        // 1. Отключаем управление и фонарик
        DisablePlayerControl();
        
        // 2. Показываем текст
        if (drowningText != null)
        {
            drowningText.SetActive(true);
        }
        
        // 3. Затемняем экран
        yield return StartCoroutine(fadeController.FadeOut());
        
        // 4. Ждём 2 секунды в темноте
        yield return new WaitForSeconds(2f);
        
        // 5. Сбрасываем игру
        ResetGame();
    }

    void DisablePlayerControl()
    {
        if (playerMovement != null) playerMovement.enabled = false;
        if (playerInteraction != null) playerInteraction.enabled = false;
        
        // Красиво выключаем фонарик при утоплении
        if (flashlightManager != null) 
        {
            flashlightManager.ForceTurnOff();
            flashlightManager.enabled = false;
        }
    }

    void EnablePlayerControl()
    {
        if (playerMovement != null) playerMovement.enabled = true;
        if (playerInteraction != null) playerInteraction.enabled = true;
        if (flashlightManager != null) flashlightManager.enabled = true;
    }

    void ResetGame()
    {
        // Возвращаем игрока на начальную позицию
        if (respawnPoint != null)
        {
            // Временно отключаем контроллер, чтобы телепортация прошла без коллизий
            if (characterController != null)
            {
                characterController.enabled = false;
            }
            
            transform.position = respawnPoint.position;
            transform.rotation = respawnPoint.rotation;
            
            if (characterController != null)
            {
                characterController.enabled = true;
            }
        }
        
        // Включаем управление обратно
        EnablePlayerControl();
        
        // Скрываем текст
        if (drowningText != null)
        {
            drowningText.SetActive(false);
        }
        
        // Плавно открываем "глаза" (экран светлеет)
        StartCoroutine(fadeController.FadeIn());
        
        // Сбрасываем флаги
        isDrowning = false;
        isInWater = false;
        timeInWater = 0f;
    }
}