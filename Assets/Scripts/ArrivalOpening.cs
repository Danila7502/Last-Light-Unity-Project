using System;
using UnityEngine;
using UnityEngine.Video;

public sealed class ArrivalOpening : MonoBehaviour
{
    private VideoPlayer video;
    private AudioSource ambience;
    private Action onComplete;
    private Font menuFont;
    private Texture picture;
    private GUIStyle skipStyle;
    private float deadline;
    private int startedFrame;
    private bool finishing;

    public void Begin(VideoClip clip, AudioClip sea, Font font, Action loadIsland)
    {
        onComplete = loadIsland;
        menuFont = font;
        startedFrame = Time.frameCount;
        deadline = Time.realtimeSinceStartup + 12f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        video = gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.clip = clip;
        video.renderMode = VideoRenderMode.APIOnly;
        video.audioOutputMode = VideoAudioOutputMode.None;
        video.sendFrameReadyEvents = true;
        video.frameReady += OnFirstFrame;
        video.loopPointReached += OnEnded;
        video.errorReceived += OnError;
        if (sea != null)
        {
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.playOnAwake = false;
            ambience.clip = sea;
            ambience.spatialBlend = 0f;
            ambience.loop = true;
        }
        video.Play();
    }

    private void OnFirstFrame(VideoPlayer source, long frame)
    {
        picture = source.texture;
        source.sendFrameReadyEvents = false;
        deadline = Time.realtimeSinceStartup + (float)source.length + 4f;
        if (ambience != null)
            ambience.Play();
    }

    private void Update()
    {
        if (finishing)
            return;
        if (Time.frameCount > startedFrame &&
            (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Space)))
        {
            Finish();
            return;
        }
        if (Time.realtimeSinceStartup > deadline)
        {
            Debug.LogWarning("Вступительный ролик не завершился вовремя. Загружается игровая сцена.", this);
            Finish();
            return;
        }
        if (ambience != null && picture != null)
        {
            float time = (float)video.time;
            float remaining = (float)video.length - time;
            ambience.volume = 0.32f * Mathf.Clamp01(time * 2f) * Mathf.Clamp01(remaining * 1.25f);
        }
    }

    private void OnGUI()
    {
        var viewport = new Rect(0f, 0f, Screen.width, Screen.height);
        Color previous = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(viewport, Texture2D.whiteTexture);
        GUI.color = previous;

        if (!finishing && picture != null)
        {
            GUI.DrawTexture(viewport, picture, ScaleMode.ScaleToFit, false);
            float fade = Mathf.Min(Mathf.Clamp01((float)video.time / 0.45f),
                Mathf.Clamp01((float)(video.length - video.time) / 0.5f));
            GUI.color = new Color(0f, 0f, 0f, 1f - fade);
            GUI.DrawTexture(viewport, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        skipStyle ??= new GUIStyle(GUI.skin.label)
        {
            font = menuFont,
            alignment = TextAnchor.MiddleRight,
            fontSize = Mathf.Clamp(Screen.height / 43, 13, 30),
            normal = { textColor = new Color(0.85f, 0.9f, 0.88f) }
        };
        var hint = new Rect(20f, Screen.height - 45f, Screen.width - 45f, 32f);
        GUI.Label(hint, finishing ? "Загрузка острова…" : "Esc / Пробел — пропустить", skipStyle);
    }

    private void OnEnded(VideoPlayer source) => Finish();

    private void OnError(VideoPlayer source, string message)
    {
        Debug.LogWarning("Не удалось воспроизвести вступительный ролик. " + message, this);
        Finish();
    }

    private void Finish()
    {
        if (finishing)
            return;
        finishing = true;
        picture = null;
        video.Stop();
        if (ambience != null)
            ambience.Stop();
        onComplete?.Invoke();
    }

    private void OnDestroy()
    {
        if (video == null)
            return;
        video.frameReady -= OnFirstFrame;
        video.loopPointReached -= OnEnded;
        video.errorReceived -= OnError;
    }
}
