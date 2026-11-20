using UnityEngine;

/// <summary>Collectible blood essence that powers E445's dash system.</summary>
public class E445BloodCell : MonoBehaviour
{
    private E445Gameplay owner;
    private float fuelValue;
    private float spin = 75f;
    private Vector3 basePosition;

    public void Initialize(E445Gameplay gameplay, float value)
    {
        owner = gameplay;
        fuelValue = value;
        basePosition = transform.position;
    }

    private void Update()
    {
        transform.Rotate(Vector3.up, spin * Time.deltaTime, Space.World);
        transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * 3.2f) * 0.15f);

        if (owner == null || E445Gameplay.Instance != owner) return;
        Camera cam = Camera.main;
        if (cam != null && Vector3.Distance(cam.transform.position, transform.position) < 1.45f)
        {
            if (owner.CollectBloodFuel(fuelValue)) Destroy(gameObject);
        }
    }
}