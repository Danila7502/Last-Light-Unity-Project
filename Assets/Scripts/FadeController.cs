using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class FadeController : MonoBehaviour
{
    public Image fadeImage;
    public float fadeDuration = 2f;

    void Start()
    {
        // При начале игры экран черный
        if (fadeImage != null)
        {
            fadeImage.color = new Color(0, 0, 0, 1f);
        }
        
        // Плавно открываем глаза
        StartCoroutine(FadeIn());
    }

    float openness = 1;
    public IEnumerator OpenEyes()
    {
        openness = 0;
        fadeImage.color = Color.black;
        for (float t = 0; t < 3.2f; t += Time.deltaTime)
        {
            float blink = .14f * Mathf.Exp(-Mathf.Pow((t - 1.12f) / .16f, 2));
            openness = Mathf.Clamp01(Mathf.SmoothStep(0, 1, t / 3.2f) - blink);
            fadeImage.color = new Color(0, 0, 0, Mathf.Pow(1 - openness, 2));
            yield return null;
        }
        openness = 1;
        fadeImage.color = Color.clear;
    }

    void OnGUI()
    {
        if (openness >= 1 || Event.current.type != EventType.Repaint) return;
        GUI.depth = -1000;
        var old = GUI.color;
        float w = Screen.width / 96f;
        for (int i = 0; i < 96; i++)
        {
            float x = (i + .5f) / 48 - 1;
            float lid = Screen.height * (.52f - openness * .59f + .33f * x*x * openness * (1-openness));
            for (int j = 0; j < 5; j++)
            {
                float h = lid + j * Screen.height * .009f;
                if (h <= 0) continue;
                GUI.color = new Color(0,0,0,j == 0 ? 1 : .35f);
                GUI.DrawTexture(new Rect(i*w,0,w+1,h),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(i*w,Screen.height-h,w+1,h),Texture2D.whiteTexture);
            }
        }
        GUI.color = old;
    }

    public IEnumerator FadeIn()
    {
        float elapsed = 0f;
        Color startColor = new Color(0, 0, 0, 1f);
        Color endColor = new Color(0, 0, 0, 0f);
        
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeDuration;
            fadeImage.color = Color.Lerp(startColor, endColor, t);
            yield return null;
        }
        
        fadeImage.color = endColor;
    }

    public IEnumerator FadeOut()
    {
        float elapsed = 0f;
        Color startColor = new Color(0, 0, 0, 0f);
        Color endColor = new Color(0, 0, 0, 1f);
        
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeDuration;
            fadeImage.color = Color.Lerp(startColor, endColor, t);
            yield return null;
        }
        
        fadeImage.color = endColor;
    }
}