using UnityEngine;

/// <summary>
/// Subtle low-cost pulse for the exposed core on a chapter guardian.
/// Uses a property block so the pulse does not create a material instance every frame.
/// </summary>
[RequireComponent(typeof(Renderer))]
public sealed class E445BossCorePulse : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private Renderer targetRenderer;
    private MaterialPropertyBlock properties;
    private Color emissionBase = new Color(1f, 0.12f, 0.035f) * 1.6f;

    private void Awake()
    {
        targetRenderer = GetComponent<Renderer>();
        properties = new MaterialPropertyBlock();
        if (targetRenderer != null)
        {
            targetRenderer.GetPropertyBlock(properties);
            properties.SetColor(EmissionColorId, emissionBase);
            targetRenderer.SetPropertyBlock(properties);
        }
    }

    private void Update()
    {
        if (targetRenderer == null) return;
        float pulse = 0.78f + 0.22f * Mathf.Sin(Time.time * 4.2f);
        targetRenderer.GetPropertyBlock(properties);
        properties.SetColor(EmissionColorId, emissionBase * pulse);
        targetRenderer.SetPropertyBlock(properties);
    }
}
