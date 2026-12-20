using System.Collections;
using UnityEngine;

public sealed class LighthouseLeverPuzzle : MonoBehaviour
{
    [SerializeField] private GeneratorRepair generator;
    [SerializeField] private LighthouseBeam lighthouse;
    [SerializeField] private Transform[] levers;
    [SerializeField] private AudioClip leverSound;
    [SerializeField] private AudioClip resetSound;

    [Header("Сюжетные триггеры")]
    [Tooltip("Дверь в дом, которая захлопнется после включения маяка")]
    [SerializeField] private DoorController houseDoorToLock;

    // Scene transforms run left to right: III, II, I. Pull II, III, I.
    private static readonly int[] Sequence = { 1, 0, 2 };
    private int[] order = Sequence;
    private DoorController lampDoor;
    private bool restarting, restartFailed;
    ManualDrive drive;
    public void RetryFromStove()
    {
        StopAllCoroutines();
        moving = restartFailed = restarting = false;
        solved = true;
        steps = 0;
        for (int i = 0; i < 3; i++)
            levers[i].rotation = Quaternion.AngleAxis(32, pivotAxis) * restRotations[i];
    }

    public void SetHandle(int i, bool active)
    {
        if (!active && resetSound && leverAudio[i]) leverAudio[i].PlayOneShot(resetSound);
        StartCoroutine(Animate(i, active ? Quaternion.AngleAxis(32, pivotAxis) * restRotations[i] :
            restRotations[i], !active, .12f));
    }

    public void FinishDrive()
    {
        restartFailed = false;
        solved = true;
    }

    public void PrepareRestart(DoorController door)
    {
        if (restarting || !solved) return;
        lampDoor = door;
        restarting = true;
        order = (int[])Sequence.Clone();
        for (int i = order.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
        solved = false;
        steps = 0;
        for (int i = 0; i < levers.Length; i++)
            levers[i].rotation = restRotations[i];
    }
    private static readonly string[] LeverNames = { "III", "II", "I" };
    private Quaternion[] restRotations;
    private AudioSource[] leverAudio;
    private Vector3 pivotAxis;
    private int steps;
    private bool moving;
    private bool solved;
    internal bool Solved => solved;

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
            if (leverSound || resetSound)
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
        if (restartFailed && drive && drive.Playing) return "E — рычаг " + LeverNames[index];
        if (restartFailed || moving) return "";
        if (solved) return "Маяк работает";
        if (!generator.HasPower) return "Сначала запустите генератор";
        return "Нажмите E — рычаг " + LeverNames[index];
    }

    private void Pull(int index)
    {
        if (restartFailed && drive && drive.Playing) { drive.Pull(index); return; }
        if (moving || solved || restartFailed || !generator.HasPower)
            return;
        StartCoroutine(MoveLever(index));
    }

    private IEnumerator MoveLever(int index)
    {
        moving = true;
        yield return Animate(index, Quaternion.AngleAxis(32f, pivotAxis) * restRotations[index]);
        if (order[steps] != index)
        {
            steps = 0;
            yield return new WaitForSeconds(.16f);
            yield return ResetHandles();
        }
        else
        {
            steps++;
            solved = steps == Sequence.Length;
            if (solved)
            {
                lighthouse.SetLit(true);
                if (restarting)
                {
                    yield return new WaitForSeconds(.5f);
                    lighthouse.FadeOut();
                    restartFailed = true;
                    solved = false;
                    steps = 0;
                    lampDoor.SealForManualDrive();
                    ThoughtsManager.TriggerThought("manual_drive");
                    yield return ResetHandles();
                    while (lighthouse.IsFading) yield return null;
                    drive = FindFirstObjectByType<ManualDrive>();
                    drive.Begin(this, lighthouse, lampDoor);
                    moving = false;
                    yield break;
                }
                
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

    private IEnumerator ResetHandles()
    {
        if (resetSound && leverAudio[1])
            leverAudio[1].PlayOneShot(resetSound, .95f);
        Coroutine last = null;
        for (int i = 0; i < levers.Length; i++)
            if (Quaternion.Angle(levers[i].rotation, restRotations[i]) > .1f)
                last = StartCoroutine(Animate(i, restRotations[i], returning: true, duration: .11f));
        if (last != null) yield return last;
    }

    private IEnumerator Animate(int index, Quaternion target, bool returning = false, float duration = .22f)
    {
        Transform lever = levers[index];
        Quaternion initial = lever.rotation;
        AudioSource source = leverAudio[index];
        if (source && leverSound && !(returning && resetSound))
        {
            source.pitch = (returning ? 0.93f : 1f) + 0.035f * index;
            source.volume = returning ? 0.48f : 0.75f;
            source.Play();
        }

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            lever.rotation = Quaternion.Slerp(initial, target, Mathf.SmoothStep(0f, 1f, elapsed / duration));
            yield return null;
        }
        lever.rotation = target;
    }
}
