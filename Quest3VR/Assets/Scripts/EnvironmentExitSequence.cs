using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public sealed class EnvironmentExitSequence : MonoBehaviour
{
    [System.Serializable]
    public class DoorPiece
    {
        public Transform stone;
        public Transform openPose;
    }

    public ParticleSystem lightningEffect;
    public LightningStrikeCue lightningCue;
    public AudioSource thunderSource;
    public AudioSource stoneRollingSource;
    public AudioSource boatDrivingSource;
    public ParticleSystem[] stoneSmokeEffects = new ParticleSystem[0];
    public DoorPiece[] doorPieces = new DoorPiece[0];
    public Collider[] passageBlockers = new Collider[0];
    public Transform boat;
    public Transform boatStartPose;
    public Transform[] boatWaypoints = new Transform[0];
    public GameObject boardingHotspot;
    public GameObject boardingPrompt;
    public BoxCollider boardingZone;
    public Transform playerHead;
    public bool requireBoardingTeleport = true;
    [Min(0f)] public float thunderDelay = 1.5f;
    [Min(0f)] public float doorDelay = 0.3f;
    [Min(0.01f)] public float doorOpenDuration = 2f;
    [Min(0f)] public float boatDelay = 1f;
    [Min(0.01f)] public float boatTravelDuration = 6f;
    public UnityEvent onDoorOpened = new UnityEvent();
    public UnityEvent onBoatDocked = new UnityEvent();
    public UnityEvent onPlayerBoarded = new UnityEvent();

    private bool started;
    private bool docked;
    private bool boarded;
    private float timeOnBoard;
    private bool boardingTeleportConfirmed;

    public void ConfirmBoardingTeleport()
    {
        if (docked && !boarded) boardingTeleportConfirmed = true;
    }

    private void Awake()
    {
        if (boardingHotspot != null) boardingHotspot.SetActive(false);
        if (boardingPrompt != null) boardingPrompt.SetActive(false);
        if (lightningEffect != null)
            lightningEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        StopStoneSmoke(true);
        StopSounds();
        if (boat != null && boatStartPose != null)
            boat.SetPositionAndRotation(boatStartPose.position, boatStartPose.rotation);
    }

    [ContextMenu("Test/Begin Environment Sequence")]
    public void BeginSequence()
    {
        if (!Application.isPlaying || started) return;
        if (boat == null || boatWaypoints.Length == 0 ||
            System.Array.Exists(boatWaypoints, point => point == null) ||
            doorPieces.Length == 0 || System.Array.Exists(doorPieces,
                piece => piece == null || piece.stone == null || piece.openPose == null))
        {
            Debug.LogError("Assign the boat, route and each stone's open pose before starting.", this);
            return;
        }
        started = true;
        StartCoroutine(PlaySequence());
    }

    private IEnumerator PlaySequence()
    {
        if (lightningCue != null)
            lightningCue.PlayStrike();
        else if (lightningEffect != null)
        {
            lightningEffect.gameObject.SetActive(true);
            lightningEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            lightningEffect.Play(true);
        }
        yield return new WaitForSeconds(thunderDelay);
        if (thunderSource != null) thunderSource.Play();
        yield return new WaitForSeconds(doorDelay);
        if (stoneRollingSource != null) stoneRollingSource.Play();
        foreach (var smoke in stoneSmokeEffects)
        {
            if (smoke == null) continue;
            smoke.gameObject.SetActive(true);
            smoke.Play(true);
        }
        yield return OpenDoor();
        StopStoneSmoke(false);
        if (stoneRollingSource != null) stoneRollingSource.Stop();
        foreach (var blocker in passageBlockers)
            if (blocker != null) blocker.enabled = false;
        Physics.SyncTransforms();
        onDoorOpened.Invoke();
        yield return new WaitForSeconds(boatDelay);
        if (boatDrivingSource != null) boatDrivingSource.Play();
        yield return MoveBoat();
        if (boatDrivingSource != null) boatDrivingSource.Stop();
        Physics.SyncTransforms();
        docked = true;
        if (boardingHotspot != null) boardingHotspot.SetActive(true);
        if (boardingPrompt != null) boardingPrompt.SetActive(true);
        onBoatDocked.Invoke();
    }

    private IEnumerator OpenDoor()
    {
        var starts = new Vector3[doorPieces.Length];
        var rotations = new Quaternion[doorPieces.Length];
        for (int i = 0; i < doorPieces.Length; i++)
        {
            starts[i] = doorPieces[i].stone.position;
            rotations[i] = doorPieces[i].stone.rotation;
        }
        float elapsed = 0f;
        while (elapsed < doorOpenDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, doorOpenDuration)));
            for (int i = 0; i < doorPieces.Length; i++)
            {
                var piece = doorPieces[i];
                piece.stone.SetPositionAndRotation(Vector3.Lerp(starts[i], piece.openPose.position, t),
                    Quaternion.Slerp(rotations[i], piece.openPose.rotation, t));
            }
            yield return null;
        }
    }

    private IEnumerator MoveBoat()
    {
        var positions = new Vector3[boatWaypoints.Length + 1];
        var rotations = new Quaternion[positions.Length];
        var distances = new float[boatWaypoints.Length];
        positions[0] = boat.position;
        rotations[0] = boat.rotation;
        float total = 0f;
        for (int i = 0; i < boatWaypoints.Length; i++)
        {
            positions[i + 1] = boatWaypoints[i].position;
            rotations[i + 1] = boatWaypoints[i].rotation;
            distances[i] = Vector3.Distance(positions[i], positions[i + 1]);
            total += distances[i];
        }
        float elapsed = 0f;
        while (elapsed < boatTravelDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, boatTravelDuration)));
            float travel = total * progress;
            int segment = 0;
            while (segment < distances.Length - 1 && travel > distances[segment])
                travel -= distances[segment++];
            float t = distances[segment] > 0f ? Mathf.Clamp01(travel / distances[segment]) : 1f;
            boat.SetPositionAndRotation(Vector3.Lerp(positions[segment], positions[segment + 1], t),
                Quaternion.Slerp(rotations[segment], rotations[segment + 1], t));
            yield return null;
        }
        boat.SetPositionAndRotation(positions[positions.Length - 1], rotations[rotations.Length - 1]);
    }

    private void Update()
    {
        if (!docked || boarded || boardingZone == null || playerHead == null ||
            !boardingZone.enabled || !boardingZone.gameObject.activeInHierarchy) return;
        if (requireBoardingTeleport && !boardingTeleportConfirmed) return;
        Vector3 offset = boardingZone.transform.InverseTransformPoint(playerHead.position) - boardingZone.center;
        Vector3 half = boardingZone.size * 0.5f;
        bool inside = Mathf.Abs(offset.x) <= half.x && Mathf.Abs(offset.y) <= half.y && Mathf.Abs(offset.z) <= half.z;
        timeOnBoard = inside ? timeOnBoard + Time.deltaTime : 0f;
        if (timeOnBoard < 0.2f) return;
        boarded = true;
        if (boardingHotspot != null) boardingHotspot.SetActive(false);
        if (boardingPrompt != null) boardingPrompt.SetActive(false);
        onPlayerBoarded.Invoke();
    }

    private void StopSounds()
    {
        if (thunderSource != null) thunderSource.Stop();
        if (stoneRollingSource != null) stoneRollingSource.Stop();
        if (boatDrivingSource != null) boatDrivingSource.Stop();
    }

    private void StopStoneSmoke(bool clear)
    {
        foreach (var smoke in stoneSmokeEffects)
            if (smoke != null) smoke.Stop(true, clear
                ? ParticleSystemStopBehavior.StopEmittingAndClear
                : ParticleSystemStopBehavior.StopEmitting);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        StopSounds();
        StopStoneSmoke(true);
    }
}
