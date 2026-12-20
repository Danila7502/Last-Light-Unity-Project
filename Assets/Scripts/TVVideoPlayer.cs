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

    public void PowerOff()
    {
        isPlaying = false;
        if (videoPlayer) videoPlayer.Stop();
        if (generatorPowerEffects) generatorPowerEffects.TurnOffTV();
    }

    public void TryPlayVideo()
    {
        if (isPlaying) return;
        
        // ПРОВЕРКА: Есть ли электричество И нет ли блэкаута?
        if (generatorRepair == null || !generatorRepair.HasPower || DoorController.isBlackoutActive)
        {
            Debug.Log("Нет электричества или блэкаут. Кассета не воспроизведется.");
            return;
        }

        isPlaying = true;

        if (tvScreenRenderer != null && videoMaterial != null)
        {
            tvScreenRenderer.sharedMaterial = videoMaterial;
        }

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
