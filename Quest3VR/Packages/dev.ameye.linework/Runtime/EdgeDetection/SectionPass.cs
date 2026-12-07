using UnityEngine;

namespace Linework.EdgeDetection
{
    [System.Serializable]
    public class SectionPass
    {
        public RenderingLayerMask RenderingLayer = RenderingLayerMask.defaultRenderingLayerMask;
        public Material customSectionMaterial;
    }
}