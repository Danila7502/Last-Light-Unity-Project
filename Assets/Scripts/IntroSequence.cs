using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class IntroSequence : MonoBehaviour
{
    [Header("Логотипы по порядку: 1 - команда, 2 - игра")]
    [SerializeField] private Sprite[] logos;

    [Header("Размер")]
    [Range(0.05f, 1f)] [SerializeField] private float logoSize = 0.3f;
    [Range(0.05f, 1f)] [SerializeField] private float startScale = 0.6f;
    [SerializeField] private float endScale = 1.0f;

    [Header("Время")]
    [SerializeField] private string nextScene = "MainMenu";
    [Tooltip("Пауза в темноте перед первым логотипом")]
    [SerializeField] private float startDelay = 0.8f;
    [SerializeField] private float fadeIn = 1.5f;
    [SerializeField] private float hold = 1.5f;
    [SerializeField] private float fadeOut = 1.2f;
    [SerializeField] private float pauseBetween = 0.5f;
    [SerializeField] private bool allowSkip = true;

    private Image logoImage;
    private RectTransform logoRect;
    private bool skip;

    // Ограничиваем время кадра, чтобы долгий первый кадр не съедал анимацию
    private static float Dt => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

    private void Awake()
    {
        Time.timeScale = 1f;

        // Камера чёрная с самого начала
        if (Camera.main != null)
        {
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = Color.black;
        }

        BuildUI();
    }

    private void Start()
    {
        StartCoroutine(Play());
    }

    private void BuildUI()
    {
        var canvasGO = new GameObject("IntroCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var bgGO = new GameObject("Background");
        bgGO.transform.SetParent(canvasGO.transform, false);
        var bg = bgGO.AddComponent<Image>();
        bg.color = Color.black;
        bg.rectTransform.anchorMin = Vector2.zero;
        bg.rectTransform.anchorMax = Vector2.one;
        bg.rectTransform.offsetMin = Vector2.zero;
        bg.rectTransform.offsetMax = Vector2.zero;

        var logoGO = new GameObject("Logo");
        logoGO.transform.SetParent(canvasGO.transform, false);
        logoImage = logoGO.AddComponent<Image>();
        logoImage.preserveAspect = true;
        logoImage.color = new Color(1f, 1f, 1f, 0f);

        logoRect = logoImage.rectTransform;
        float half = logoSize * 0.5f;
        logoRect.anchorMin = new Vector2(0.5f - half, 0.5f - half);
        logoRect.anchorMax = new Vector2(0.5f + half, 0.5f + half);
        logoRect.offsetMin = Vector2.zero;
        logoRect.offsetMax = Vector2.zero;
        logoRect.pivot = new Vector2(0.5f, 0.5f);
        logoRect.localScale = Vector3.one * startScale;
    }

    private void Update()
    {
        if (allowSkip && (Input.anyKeyDown || Input.GetMouseButtonDown(0)))
            skip = true;
    }

    private IEnumerator Play()
    {
        // Пара кадров в темноте, чтобы пережить загрузку сцены
        yield return null;
        yield return null;
        yield return Wait(startDelay);

        foreach (Sprite logo in logos)
        {
            if (logo == null) continue;
            if (skip) break;

            logoImage.sprite = logo;
            SetState(0f, startScale);

            yield return Animate(0f, 1f, startScale, 1f, fadeIn);
            yield return Wait(hold);
            yield return Animate(1f, 0f, 1f, endScale, fadeOut);
            yield return Wait(pauseBetween);
        }

        SceneManager.LoadScene(nextScene);
    }

    private IEnumerator Animate(float alphaFrom, float alphaTo, float scaleFrom, float scaleTo, float duration)
    {
        float t = 0f;
        while (t < duration && !skip)
        {
            t += Dt;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration));
            SetState(Mathf.Lerp(alphaFrom, alphaTo, k), Mathf.Lerp(scaleFrom, scaleTo, k));
            yield return null;
        }
        SetState(skip ? 0f : alphaTo, scaleTo);
    }

    private IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds && !skip)
        {
            t += Dt;
            yield return null;
        }
    }

    private void SetState(float alpha, float scale)
    {
        var c = logoImage.color;
        c.a = alpha;
        logoImage.color = c;
        logoRect.localScale = Vector3.one * scale;
    }
}