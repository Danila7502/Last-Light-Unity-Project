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