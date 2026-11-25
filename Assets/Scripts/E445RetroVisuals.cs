using UnityEngine;

/// <summary>
/// Lightweight single-pass retro image treatment inspired by late-90s arena shooters.
/// Uses the built-in render pipeline and gracefully disables itself if the shader is unavailable.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class E445RetroVisuals : MonoBehaviour
{
    private const string ShaderName = "Hidden/E445/RetroPSX";
    private Material material;
    private static readonly int PixelSizeId = Shader.PropertyToID("_PixelSize");
    private static readonly int ColorStepsId = Shader.PropertyToID("_ColorSteps");
    private static readonly int ContrastId = Shader.PropertyToID("_Contrast");
    private static readonly int SaturationId = Shader.PropertyToID("_Saturation");
    private static readonly int ScanlineId = Shader.PropertyToID("_ScanlineStrength");
    private static readonly int RedTintId = Shader.PropertyToID("_RedTint");

    private void OnEnable()
    {
        Shader shader = Resources.Load<Shader>("Shaders/E445RetroPSX");
        if (shader == null) shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            enabled = false;
            return;
        }
        material = new Material(shader);
        material.hideFlags = HideFlags.HideAndDontSave;
        ApplyProfile();
    }

    private void ApplyProfile()
    {
        if (material == null) return;
        int quality = E445Settings.Quality;
        // The lowest preset keeps the effect subtle and the pass inexpensive.
        material.SetFloat(PixelSizeId, quality == 0 ? 1f : (quality == 1 ? 1.5f : 2f));
        material.SetFloat(ColorStepsId, quality == 0 ? 16f : (quality == 1 ? 14f : 12f));
        material.SetFloat(ContrastId, 1.18f);
        material.SetFloat(SaturationId, 0.82f);
        material.SetFloat(ScanlineId, quality == 0 ? 0.012f : 0.035f);
        material.SetFloat(RedTintId, 0.035f);
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (material == null)
        {
            Graphics.Blit(source, destination);
            return;
        }
        Graphics.Blit(source, destination, material);
    }

    private void OnDisable()
    {
        if (material == null) return;
        if (Application.isPlaying) Destroy(material);
        else DestroyImmediate(material);
        material = null;
    }
}