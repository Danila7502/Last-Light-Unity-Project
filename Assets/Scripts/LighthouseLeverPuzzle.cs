using System.Collections;
using UnityEngine;

public sealed class LighthouseLeverPuzzle : MonoBehaviour
{
    [SerializeField] private GeneratorRepair generator;
    [SerializeField] private LighthouseBeam lighthouse;
    [SerializeField] private Transform[] levers;
    [SerializeField] private AudioClip leverSound;

    [Header("Сюжетные триггеры")]
    [Tooltip("Дверь в дом, которая захлопнется после включения маяка")]
    [SerializeField] private DoorController houseDoorToLock;

    private static readonly int[] Sequence = { 1, 0, 2 };
    private static readonly string[] LeverNames = { "I", "II", "III" };
    private Quaternion[] restRotations;
    private AudioSource[] leverAudio;
    private Vector3 pivotAxis;
    private int steps;
    private bool moving;
    private bool solved;

    private void Start()
    {
        restRotations = new Quaternion[levers.Length];
        leverAudio = new AudioSource[levers.Length];
        pivotAxis = Vector3.ProjectOnPlane(levers[2].position - levers[0].position, Vector3.up).normalized;

        for (int index = 0; index < levers.Length; index++)
        {
            Transform lever = levers[index];
            restRotations[index] = lever.rotation;
            AddInteraction(lever, index);
            if (leverSound != null)
            {
                AudioSource source = lever.gameObject.AddComponent<AudioSource>();
                source.clip = leverSound;
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.dopplerLevel = 0f;
                source.minDistance = 1f;
                source.maxDistance = 8f;
                source.rolloffMode = AudioRolloffMode.Linear;
                leverAudio[index] = source;
            }
        }
    }

    private void AddInteraction(Transform lever, int index)
    {
        var handle = lever.GetComponentInChildren<MeshFilter>();
        var hitbox = lever.gameObject.AddComponent<BoxCollider>();
        hitbox.isTrigger = true;
        if (handle != null && handle.TryGetComponent(out Renderer renderer))
            hitbox.center = lever.InverseTransformPoint(renderer.bounds.center);
        Vector3 scale = lever.lossyScale;
        hitbox.size = new Vector3(0.16f / Mathf.Abs(scale.x), 0.16f / Mathf.Abs(scale.y), 0.16f / Mathf.Abs(scale.z));
        lever.gameObject.AddComponent<WorldAction>().Configure(() => Prompt(index), () => Pull(index));
    }

    private string Prompt(int index)
    {
        if (solved) return "Маяк работает";
        if (!generator.HasPower) return "Сначала запустите генератор";
        return "Нажмите E — рычаг " + LeverNames[index];
    }

    private void Pull(int index)
    {
        if (moving || solved || !generator.HasPower)
            return;
        StartCoroutine(MoveLever(index));
    }

    private IEnumerator MoveLever(int index)
    {
        moving = true;
        yield return Animate(index, Quaternion.AngleAxis(32f, pivotAxis) * restRotations[index]);
        if (Sequence[steps] != index)
        {
            yield return new WaitForSeconds(0.5f);
            for (int i = Sequence.Length - 1; i >= 0; i--)
                if (i == index || Mathf.Abs(Quaternion.Dot(levers[i].rotation, restRotations[i])) < 0.999f)
                    yield return Animate(i, restRotations[i], returning: true);
            steps = 0;
        }
        else
        {
            steps++;
            solved = steps == Sequence.Length;
            if (solved)
            {
                lighthouse.SetLit(true);
                
                // === НОВОЕ: Фраза при успешном включении маяка ===
                ThoughtsManager.TriggerThought("lighthouse_lit");

                // === НОВОЕ: Бесшумно запираем дверь в дом ===
                if (houseDoorToLock != null)
                {
                    houseDoorToLock.SilentLockAndClose();
                }
            }
        }
        moving = false;
    }

    private IEnumerator Animate(int index, Quaternion target, bool returning = false)
    {
        Transform lever = levers[index];
        Quaternion initial = lever.rotation;
        AudioSource source = leverAudio[index];
        if (source != null)
        {
            source.pitch = (returning ? 0.93f : 1f) + 0.035f * index;
            source.volume = returning ? 0.48f : 0.75f;
            source.Play();
        }

        const float duration = 0.22f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            lever.rotation = Quaternion.Slerp(initial, target, Mathf.SmoothStep(0f, 1f, elapsed / duration));
            yield return null;
        }
        lever.rotation = target;
    }
}
