using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace ForestGarden
{
    public sealed class GardenPot : MonoBehaviour
    {
        public enum PlantStage { Empty, Planted, Growing, Bloomed, Picked, Sprouted }
        public string flowerId;
        public string displayName;
        public GardenSession session;
        public Transform soilAnchor;
        public Collider seedVolume;
        public GameObject plantedSeedVisual;
        public Transform sproutVisual;
        public GardenFlower flower;
        public Transform flowerVisual;
        [FormerlySerializedAs("statusText")] public TMP_Text nameText;
        public Image stepImage;
        public Sprite seedIcon;
        public Sprite waterIcon;
        public ParticleSystem growthEffect;
        [Min(0.1f)] public float requiredWaterSeconds = 3f;
        [Min(0.1f)] public float growthDuration = 5f;
        [Min(0.02f)] public float wateringRadius = 0.15f;
        public UnityEvent onPlanted = new UnityEvent();
        public UnityEvent onBloomed = new UnityEvent();
        public UnityEvent onPicked = new UnityEvent();
        public PlantStage Stage { get; private set; }
        public float WaterProgress => Mathf.Clamp01(waterSeconds / requiredWaterSeconds);
        public bool NeedsWater => (Stage == PlantStage.Planted || Stage == PlantStage.Sprouted) && !needsPourBreak;

        float waterSeconds;
        Vector3 matureScale;
        Vector3 sproutScale;
        bool needsPourBreak;

        void Awake()
        {
            if (flowerVisual != null) matureScale = flowerVisual.localScale;
            if (sproutVisual != null) sproutScale = sproutVisual.localScale;
            if (plantedSeedVisual != null) plantedSeedVisual.SetActive(false);
            if (sproutVisual != null) sproutVisual.gameObject.SetActive(false);
            if (flower != null) flower.gameObject.SetActive(false);
            RefreshUI();
        }

        void Update()
        {
            if (Stage != PlantStage.Empty || session == null || seedVolume == null) return;
            foreach (var seed in session.seeds)
            {
                if (seed == null || !seed.CanPlant) continue;
                Vector3 point = seed.transform.position;
                if ((seedVolume.ClosestPoint(point) - point).sqrMagnitude < 0.0001f && Plant(seed)) break;
            }
        }

        public bool Plant(GardenSeed seed)
        {
            if (Stage != PlantStage.Empty || seed == null ||
                (!string.IsNullOrEmpty(seed.matchingFlowerId) && seed.matchingFlowerId != flowerId) || !seed.Consume()) return false;
            Stage = PlantStage.Planted;
            if (plantedSeedVisual != null)
            {
                var target = plantedSeedVisual.transform;
                Vector3 parentScale = target.parent != null ? target.parent.lossyScale : Vector3.one;
                Vector3 seedScale = seed.transform.lossyScale;
                target.localScale = new Vector3(seedScale.x / parentScale.x, seedScale.y / parentScale.y, seedScale.z / parentScale.z);
                plantedSeedVisual.SetActive(true);
                var mesh = plantedSeedVisual.GetComponent<Renderer>();
                if (soilAnchor != null && mesh != null) target.position += Vector3.up * (soilAnchor.position.y + 0.005f - mesh.bounds.min.y);
            }
            if (session != null)
            {
                session.Record("seed_planted", flowerId, 0, seed.seedId);
                session.PlayFeedback(session.plantingClip);
            }
            onPlanted.Invoke();
            RefreshUI();
            return true;
        }

        public void ReceiveWater(float seconds)
        {
            if (!NeedsWater || seconds <= 0f) return;
            waterSeconds = Mathf.Min(requiredWaterSeconds, waterSeconds + seconds);
            RefreshUI();
            if (waterSeconds >= requiredWaterSeconds) StartCoroutine(Grow());
        }

        public void EndWatering() => needsPourBreak = false;

        IEnumerator Grow()
        {
            bool blooming = Stage == PlantStage.Sprouted;
            Stage = PlantStage.Growing;
            waterSeconds = 0f;
            needsPourBreak = true;
            RefreshUI();
            if (session != null) session.FlowerGrowing(flowerId);
            if (plantedSeedVisual != null) plantedSeedVisual.SetActive(false);
            if (growthEffect != null) growthEffect.Play(true);
            if (blooming)
            {
                if (sproutVisual != null) sproutVisual.gameObject.SetActive(false);
                if (flower != null) { flower.gameObject.SetActive(true); flower.SetMature(false); }
                yield return GrowVisual(flowerVisual, matureScale, growthDuration * 0.5f);
            }
            else yield return GrowVisual(sproutVisual, sproutScale, growthDuration * 0.5f);
            if (growthEffect != null) growthEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Stage = blooming ? PlantStage.Bloomed : PlantStage.Sprouted;
            if (blooming)
            {
                if (flower != null) { flower.gameObject.SetActive(true); flower.SetMature(true); }
                if (session != null) session.FlowerBloomed(flowerId);
                onBloomed.Invoke();
            }
            else if (session != null) session.FlowerSprouted(flowerId);
            RefreshUI();
        }

        IEnumerator GrowVisual(Transform model, Vector3 targetScale, float duration)
        {
            if (model != null)
            {
                model.localScale = targetScale * 0.65f;
                model.gameObject.SetActive(true);
            }
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (model != null) model.localScale = targetScale * Mathf.SmoothStep(0.65f, 1f, Mathf.Clamp01(elapsed / (duration * 0.65f)));
                yield return null;
            }
            if (model != null) model.localScale = targetScale;
        }

        public void MarkPicked()
        {
            if (Stage != PlantStage.Bloomed) return;
            Stage = PlantStage.Picked;
            if (session != null) session.FlowerPicked(flowerId);
            onPicked.Invoke();
            RefreshUI();
        }

        void RefreshUI()
        {
            if (nameText != null && nameText.text != displayName) nameText.text = displayName;
            if (stepImage == null) return;
            Sprite icon = Stage == PlantStage.Empty ? seedIcon : Stage == PlantStage.Planted || Stage == PlantStage.Sprouted ? waterIcon : null;
            stepImage.sprite = icon;
            stepImage.enabled = icon != null;
        }
    }
}
