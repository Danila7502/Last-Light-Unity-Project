using UnityEngine;
using System.Collections;

[RequireComponent(typeof(Light))]
public sealed class StormLightning : MonoBehaviour
{
    [Min(3)] public float minInterval = 14;
    [Min(3)] public float maxInterval = 38;
    [Range(0, 1)] public float strength = .55f;
    public AudioClip thunderSound;
    [Range(0, 1)] public float thunderVolume = .52f;
    AudioSource thunder;

    Light moon;
    Material originalSky, sky;
    Color tint, moonColor;
    float exposure, intensity;

    void OnEnable()
    {
        moon = GetComponent<Light>();
        if (!thunder)
        {
            thunder = gameObject.AddComponent<AudioSource>();
            thunder.playOnAwake = false;
            thunder.spatialBlend = 0;
        }
        originalSky = RenderSettings.skybox;
        if (!originalSky || !originalSky.HasProperty("_Tint") || !originalSky.HasProperty("_Exposure")) return;
        sky = new Material(originalSky);
        RenderSettings.skybox = sky;
        tint = sky.GetColor("_Tint");
        exposure = sky.GetFloat("_Exposure");
        intensity = moon.intensity;
        moonColor = moon.color;
        StartCoroutine(Storm());
    }

    IEnumerator Storm()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minInterval, Mathf.Max(minInterval, maxInterval)));
            float peak = Random.Range(.55f, 1f);
            if (Random.value < .58f)
            {
                yield return Flash(peak * .45f, .09f);
                yield return new WaitForSeconds(Random.Range(.075f, .19f));
            }
            if (thunderSound && strength > 0)
            {
                thunder.clip = thunderSound;
                thunder.pitch = Random.Range(.88f, 1.06f);
                thunder.volume = thunderVolume * peak;
                thunder.PlayDelayed(Random.Range(.65f, 2.4f));
            }
            yield return Flash(peak, Random.Range(.21f, .4f));
        }
    }

    IEnumerator Flash(float peak, float duration)
    {
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            float decay = 1 - t / duration;
            Illuminate(strength * peak * decay * decay);
            yield return null;
        }
        Illuminate(0);
    }

    void Illuminate(float amount)
    {
        sky.SetColor("_Tint", Color.Lerp(tint, Color.white, amount));
        sky.SetFloat("_Exposure", exposure + amount * 1.65f);
        moon.color = Color.Lerp(moonColor, Color.white, amount);
        moon.intensity = intensity + amount * .72f;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (thunder) thunder.Stop();
        if (!sky) return;
        Illuminate(0);
        if (RenderSettings.skybox == sky) RenderSettings.skybox = originalSky;
        Destroy(sky);
    }
}
