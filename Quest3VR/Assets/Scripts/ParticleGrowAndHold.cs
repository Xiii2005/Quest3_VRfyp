using System.Collections.Generic;
using UnityEngine;

/// <summary>Holds the shard systems while the remaining effects play once and dissipate.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ParticleSystem))]
public sealed class ParticleGrowAndHold : MonoBehaviour
{
    [Header("Growth")]
    [Tooltip("Visible growth time in scaled game seconds. Shards gradually reach full size over this entire duration, then hold.")]
    [SerializeField, Min(0.01f)] private float growthDuration = 2f;
    [Tooltip("Approximate stage to hold, measured in seconds of the ORIGINAL effect at speed 1. Choose before the shards disappear.")]
    [SerializeField, Min(0.01f)] private float holdAtTime = 0.6f;
    [Tooltip("Keep the authored mesh lists, particle sizes and randomness. Recommended for the original natural-looking clusters. Shape Seed and Shape Mesh are ignored while enabled.")]
    [SerializeField] private bool preserveOriginalShape = true;
    [SerializeField, Min(1)] private int shapeSeed = 101;

    [Header("Growth Sound")]
    [SerializeField] private AudioClip growthClip = null;
    [Tooltip("Optional dedicated source for the growth sound. Leave empty to create a separate 3D source on this FX.")]
    [SerializeField] private AudioSource growthAudioSource = null;
    [SerializeField, Range(0f, 1f)] private float growthVolume = 0.5f;
    [Tooltip("Repeat a short sound until growth ends. Disable for a recording that already covers the whole growth.")]
    [SerializeField] private bool loopSoundDuringGrowth = true;
    [Tooltip("Fade-in and fade-out time in seconds, within Growth Duration.")]
    [SerializeField, Min(0f)] private float soundFadeTime = 0.2f;

    [Header("Additional Systems To Hold")]
    [Tooltip("The root system is always held. Add other shard systems here. Systems in Additional Shape Renderers are also held automatically. Leave smoke, sparks and explosions out.")]
    [SerializeField] private ParticleSystem[] additionalHeldSystems = new ParticleSystem[0];

    [Header("Optional Shape Override")]
    [Tooltip("A mesh asset, e.g. FX_Crystal_01. Overrides the root particle renderer. Leave empty to preserve its original meshes.")]
    [SerializeField] private Mesh shapeMesh = null;
    [Tooltip("Optional mesh particle renderers to use the SAME shape, e.g. FX_ShardIce_Smaller_01. Do not add dust/sparks renderers.")]
    [SerializeField] private ParticleSystemRenderer[] additionalShapeRenderers =
        new ParticleSystemRenderer[0];

    public bool IsHolding { get; private set; }

    private ParticleSystem rootSystem;
    private ParticleSystem[] systems;
    private float[] originalSimulationSpeeds;
    private bool[] originalAutoRandomSeeds;
    private uint[] originalRandomSeeds;
    private readonly Dictionary<ParticleSystemRenderer, Mesh[]> originalMeshes =
        new Dictionary<ParticleSystemRenderer, Mesh[]>();
    private readonly HashSet<ParticleSystem> heldSystems = new HashSet<ParticleSystem>();
    private readonly Dictionary<ParticleSystem, GrowthSizeSettings> originalGrowthSizes =
        new Dictionary<ParticleSystem, GrowthSizeSettings>();
    private float elapsed;
    private bool isGrowing;
    private bool isGrowthSoundActive;
    private GameObject ownedAudioObject;

    private struct GrowthSizeSettings
    {
        public bool separateAxes;
        public ParticleSystem.MinMaxCurve x;
        public ParticleSystem.MinMaxCurve y;
        public ParticleSystem.MinMaxCurve z;
    }

    private void Awake()
    {
        CacheSystems();
        foreach (ParticleSystem system in systems)
        {
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.prewarm = false;
            main.stopAction = ParticleSystemStopAction.None;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        }
        rootSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void Start()
    {
        ReplayGrowth();
    }

    [ContextMenu("Replay Growth (Play Mode)")]
    public void ReplayGrowth()
    {
        if (!Application.isPlaying || !isActiveAndEnabled)
            return;

        CacheSystems();
        rootSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // End smoke/debris was originally emitted when shards died. The shards now never die,
        // so play all auxiliary child systems independently once instead of coupling their
        // simulation to a held parent through its sub-emitter module.
        foreach (ParticleSystem system in heldSystems)
        {
            var subEmitters = system.subEmitters;
            subEmitters.enabled = false;
        }

        for (int i = 0; i < systems.Length; i++)
        {
            ParticleSystem system = systems[i];
            if (preserveOriginalShape)
            {
                system.useAutoRandomSeed = originalAutoRandomSeeds[i];
                if (!originalAutoRandomSeeds[i])
                    system.randomSeed = originalRandomSeeds[i];
            }
            else
            {
                uint seed = unchecked((uint)Mathf.Max(1, shapeSeed) + (uint)i * 104729u);
                system.useAutoRandomSeed = false;
                system.randomSeed = seed == 0 ? 1u : seed;
            }
            // Auxiliary effects keep their authored speed rather than the slower growth speed.
            var main = system.main;
            main.simulationSpeed = originalSimulationSpeeds[i];
        }

        if (preserveOriginalShape)
        {
            foreach (var entry in originalMeshes)
            {
                if (entry.Key != null)
                    entry.Key.SetMeshes(entry.Value);
            }
        }
        else if (shapeMesh != null)
        {
            SetShape(rootSystem.GetComponent<ParticleSystemRenderer>());
            foreach (ParticleSystemRenderer renderer in additionalShapeRenderers)
                SetShape(renderer);
        }

        // Only slow the shards. Smoke, sparks and blasts play once at their normal speed.
        SetSimulationSpeed(Mathf.Max(0.01f, holdAtTime) / Mathf.Max(0.01f, growthDuration));
        elapsed = 0f;
        IsHolding = false;
        isGrowing = true;
        ApplyVisibleGrowth(0f);
        rootSystem.Play(true);
        StartGrowthSound();
    }

    private void Update()
    {
        if (!isGrowing)
            return;

        elapsed += Time.deltaTime;
        UpdateGrowthSoundVolume();
        ApplyVisibleGrowth(Mathf.Clamp01(elapsed / Mathf.Max(0.01f, growthDuration)));
        if (elapsed >= Mathf.Max(0.01f, growthDuration))
            HoldChosenFrame();
    }

    [ContextMenu("Hold Now (Play Mode)")]
    public void HoldChosenFrame()
    {
        if (!Application.isPlaying || !isActiveAndEnabled)
            return;

        CacheSystems();
        ApplyVisibleGrowth(1f);
        // Pause in place. Restarting/Simulating a shard can also reset its sub-emitter effects,
        // so do not resimulate the hierarchy when only the shards should stop.
        foreach (ParticleSystem system in heldSystems)
        {
            system.Pause(false);
        }
        isGrowing = false;
        IsHolding = true;
        StopGrowthSound();
    }

    private void StartGrowthSound()
    {
        StopGrowthSound();
        if (growthClip == null)
            return;

        if (growthAudioSource == null)
        {
            // A separate source keeps the explosion or other audio on this FX independent.
            ownedAudioObject = new GameObject("Thorn Growth Audio");
            ownedAudioObject.transform.SetParent(transform, false);
            growthAudioSource = ownedAudioObject.AddComponent<AudioSource>();
            growthAudioSource.playOnAwake = false;
            growthAudioSource.spatialBlend = 1f;
            growthAudioSource.dopplerLevel = 0f;
            growthAudioSource.minDistance = 1f;
            growthAudioSource.maxDistance = 10f;
        }

        if (!growthAudioSource.isActiveAndEnabled)
        {
            Debug.LogWarning("The thorn Growth Audio Source must be active and enabled.", this);
            return;
        }

        growthAudioSource.clip = growthClip;
        growthAudioSource.loop = loopSoundDuringGrowth;
        growthAudioSource.volume = soundFadeTime > 0f ? 0f : growthVolume;
        growthAudioSource.Play();
        isGrowthSoundActive = true;
    }

    private void UpdateGrowthSoundVolume()
    {
        if (!isGrowthSoundActive || growthAudioSource == null)
            return;

        float fade = Mathf.Min(soundFadeTime, Mathf.Max(0.01f, growthDuration) * 0.5f);
        float envelope = fade > 0f
            ? Mathf.Min(Mathf.Clamp01(elapsed / fade),
                Mathf.Clamp01((growthDuration - elapsed) / fade))
            : 1f;
        growthAudioSource.volume = growthVolume * envelope;
    }

    private void StopGrowthSound()
    {
        if (isGrowthSoundActive && growthAudioSource != null)
            growthAudioSource.Stop();
        isGrowthSoundActive = false;
    }

    private void SetShape(ParticleSystemRenderer renderer)
    {
        if (renderer == null || renderer.renderMode != ParticleSystemRenderMode.Mesh)
            return;

        // A one-mesh list prevents random selection from the original mesh list.
        renderer.SetMeshes(new[] { shapeMesh });
    }

    private void SetSimulationSpeed(float speed)
    {
        foreach (ParticleSystem system in heldSystems)
        {
            var main = system.main;
            main.simulationSpeed = speed;
        }
    }

    private void ApplyVisibleGrowth(float progress)
    {
        // The original burst reaches peak size very early, then stays almost constant.
        // Add a gradual size envelope without changing its meshes, random sizes or layout.
        foreach (ParticleSystem system in heldSystems)
        {
            if (system == null || !originalGrowthSizes.TryGetValue(system, out GrowthSizeSettings original))
                continue;

            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.separateAxes = original.separateAxes;
            if (original.separateAxes)
            {
                size.x = ScaleSizeCurve(original.x, progress);
                size.y = ScaleSizeCurve(original.y, progress);
                size.z = ScaleSizeCurve(original.z, progress);
            }
            else
            {
                size.size = ScaleSizeCurve(original.x, progress);
            }
        }
    }

    private static ParticleSystem.MinMaxCurve ScaleSizeCurve(ParticleSystem.MinMaxCurve original, float scale)
    {
        // Handle both constant and curve modes. Never edit the shared AnimationCurve keys.
        original.constantMin *= scale;
        original.constantMax *= scale;
        original.curveMultiplier *= scale;
        return original;
    }

    private void CacheSystems()
    {
        if (rootSystem == null)
            rootSystem = GetComponent<ParticleSystem>();
        if (systems == null)
        {
            systems = GetComponentsInChildren<ParticleSystem>(true);
            originalSimulationSpeeds = new float[systems.Length];
            originalAutoRandomSeeds = new bool[systems.Length];
            originalRandomSeeds = new uint[systems.Length];
            for (int i = 0; i < systems.Length; i++)
            {
                originalSimulationSpeeds[i] = systems[i].main.simulationSpeed;
                originalAutoRandomSeeds[i] = systems[i].useAutoRandomSeed;
                originalRandomSeeds[i] = systems[i].randomSeed;
                var size = systems[i].sizeOverLifetime;
                originalGrowthSizes[systems[i]] = new GrowthSizeSettings
                {
                    separateAxes = size.enabled && size.separateAxes,
                    x = size.enabled ? size.x : new ParticleSystem.MinMaxCurve(1f),
                    y = size.enabled ? size.y : new ParticleSystem.MinMaxCurve(1f),
                    z = size.enabled ? size.z : new ParticleSystem.MinMaxCurve(1f)
                };
                ParticleSystemRenderer renderer = systems[i].GetComponent<ParticleSystemRenderer>();
                if (renderer != null && renderer.renderMode == ParticleSystemRenderMode.Mesh &&
                    renderer.meshCount > 0)
                {
                    Mesh[] meshes = new Mesh[renderer.meshCount];
                    renderer.GetMeshes(meshes);
                    originalMeshes[renderer] = meshes;
                }
            }
        }

        heldSystems.Clear();
        heldSystems.Add(rootSystem);
        foreach (ParticleSystem system in additionalHeldSystems)
        {
            if (system != null && system.transform.IsChildOf(transform))
                heldSystems.Add(system);
        }
        foreach (ParticleSystemRenderer renderer in additionalShapeRenderers)
        {
            if (renderer == null || !renderer.transform.IsChildOf(transform))
                continue;
            ParticleSystem system = renderer.GetComponent<ParticleSystem>();
            if (system != null)
                heldSystems.Add(system);
        }
    }

    private void OnDisable()
    {
        StopGrowthSound();
        foreach (ParticleSystem system in heldSystems)
        {
            if (system != null)
                system.Pause(false);
        }
        isGrowing = false;
    }

    private void OnDestroy()
    {
        if (ownedAudioObject != null)
            Destroy(ownedAudioObject);
    }
}
