using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class VignetteController : MonoBehaviour
{
    [Header("Настройки")]
    public Image vignetteImage;
    public float defaultFadeDuration = 0.5f;
    
    private Coroutine activePulse;
    private Coroutine activeFade;

    /// <summary>
    /// Пульсирующая виньетка (для утопления, poison и т.д.)
    /// </summary>
    public void StartPulsing(Color color, float minAlpha = 0.3f, float maxAlpha = 0.7f, float pulseSpeed = 6f)
    {
        StopAllEffects();
        vignetteImage.gameObject.SetActive(true);
        vignetteImage.color = color;
        activePulse = StartCoroutine(PulseRoutine(minAlpha, maxAlpha, pulseSpeed));
    }

    /// <summary>
    /// Одноразовая вспышка урона (быстро появляется и исчезает)
    /// </summary>
    public void FlashDamage(Color color, float maxAlpha = 0.6f, float duration = 0.3f)
    {
        StopAllEffects();
        vignetteImage.gameObject.SetActive(true);
        vignetteImage.color = color;
        activeFade = StartCoroutine(FlashRoutine(maxAlpha, duration));
    }

    /// <summary>
    /// Плавное появление виньетки (для постепенного урона)
    /// </summary>
    public void FadeIn(Color color, float targetAlpha = 0.5f, float duration = 1f)
    {
        StopAllEffects();
        vignetteImage.gameObject.SetActive(true);
        vignetteImage.color = color;
        activeFade = StartCoroutine(FadeRoutine(0f, targetAlpha, duration));
    }

    /// <summary>
    /// Плавное исчезновение виньетки
    /// </summary>
    public void FadeOut(float duration = 0.5f)
    {
        StopPulsing();
        if (vignetteImage.gameObject.activeSelf)
        {
            activeFade = StartCoroutine(FadeRoutine(vignetteImage.color.a, 0f, duration));
        }
    }

    /// <summary>
    /// Мгновенно скрыть виньетку
    /// </summary>
    public void Hide()
    {
        StopAllEffects();
        vignetteImage.gameObject.SetActive(false);
        Color c = vignetteImage.color;
        c.a = 0f;
        vignetteImage.color = c;
    }

    private IEnumerator PulseRoutine(float minAlpha, float maxAlpha, float speed)
    {
        while (true)
        {
            float pulse = (Mathf.Sin(Time.time * speed) + 1f) / 2f;
            float alpha = Mathf.Lerp(minAlpha, maxAlpha, pulse);
            
            Color c = vignetteImage.color;
            c.a = alpha;
            vignetteImage.color = c;
            
            yield return null;
        }
    }

    private IEnumerator FlashRoutine(float maxAlpha, float duration)
    {
        float elapsed = 0f;
        float halfDuration = duration / 2f;
        
        // Появление
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / halfDuration;
            Color c = vignetteImage.color;
            c.a = Mathf.Lerp(0f, maxAlpha, t);
            vignetteImage.color = c;
            yield return null;
        }
        
        // Исчезновение
        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / halfDuration;
            Color c = vignetteImage.color;
            c.a = Mathf.Lerp(maxAlpha, 0f, t);
            vignetteImage.color = c;
            yield return null;
        }
        
        vignetteImage.gameObject.SetActive(false);
    }

    private IEnumerator FadeRoutine(float startAlpha, float endAlpha, float duration)
    {
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            Color c = vignetteImage.color;
            c.a = Mathf.Lerp(startAlpha, endAlpha, t);
            vignetteImage.color = c;
            yield return null;
        }
        
        Color finalColor = vignetteImage.color;
        finalColor.a = endAlpha;
        vignetteImage.color = finalColor;
        
        if (endAlpha <= 0f)
        {
            vignetteImage.gameObject.SetActive(false);
        }
    }

    private void StopPulsing()
    {
        if (activePulse != null)
        {
            StopCoroutine(activePulse);
            activePulse = null;
        }
    }

    private void StopAllEffects()
    {
        StopPulsing();
        if (activeFade != null)
        {
            StopCoroutine(activeFade);
            activeFade = null;
        }
    }
}