using UnityEngine;
using UnityEngine.Video;

public class TVVideoPlayer : MonoBehaviour
{
    [Header("Настройки видео")]
    public VideoPlayer videoPlayer;
    public RenderTexture videoRenderTexture;
    public Material videoMaterial; // Материал M_TV_Video, который мы создали

    [Header("Ссылки")]
    public GeneratorRepair generatorRepair;
    public Renderer tvScreenRenderer;
    public GeneratorPowerEffects generatorPowerEffects;

    private bool isPlaying = false;

    void Start()
    {
        if (videoPlayer != null)
        {
            videoPlayer.playOnAwake = false;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None; // Гарантируем отсутствие звука
            videoPlayer.loopPointReached += OnVideoFinished; // Событие: видео закончилось
        }
        else
        {
            Debug.LogError("TVVideoPlayer: Не назначен VideoPlayer!", this);
        }
    }

    public void TryPlayVideo()
    {
        if (isPlaying) return;
        
        // ПРОВЕРКА: Есть ли электричество?
        if (generatorRepair == null || !generatorRepair.HasPower)
        {
            Debug.Log("Нет электричества. Кассета не воспроизведется.");
            // Опционально: здесь можно вызвать ThoughtsManager.TriggerThought("no_power");
            return;
        }

        isPlaying = true;

        // 1. Переключаем материал экрана на видео
        if (tvScreenRenderer != null && videoMaterial != null)
        {
            tvScreenRenderer.sharedMaterial = videoMaterial;
        }

        // 2. Запускаем видео
        videoPlayer.Play();
    }

    private void OnVideoFinished(VideoPlayer vp)
    {
        isPlaying = false;
        vp.Stop();
        
        // 3. Возвращаем шум на экран
        if (generatorPowerEffects != null)
        {
            generatorPowerEffects.RestoreStaticScreen();
        }
    }
}