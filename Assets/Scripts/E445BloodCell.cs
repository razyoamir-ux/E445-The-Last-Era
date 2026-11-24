using UnityEngine;

/// <summary>Collectible blood essence that powers E445's dash system.</summary>
public class E445BloodCell : MonoBehaviour
{
    private E445Gameplay owner;
    private float fuelValue;
    private float spin = 75f;
    private Vector3 basePosition;
    private Transform playerTarget;
    private const float PickupRadiusSqr = 2.1025f; // 1.45 units squared.

    public void Initialize(E445Gameplay gameplay, float value)
    {
        owner = gameplay;
        fuelValue = value;
        basePosition = transform.position;

        Camera targetCamera = Camera.main;
        playerTarget = targetCamera != null ? targetCamera.transform : null;
    }

    private void Update()
    {
        transform.Rotate(Vector3.up, spin * Time.deltaTime, Space.World);
        transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * 3.2f) * 0.15f);

        if (owner == null || E445Gameplay.Instance != owner) return;
        if (playerTarget == null)
        {
            Camera targetCamera = Camera.main;
            if (targetCamera != null) playerTarget = targetCamera.transform;
        }

        if (playerTarget != null &&
            (playerTarget.position - transform.position).sqrMagnitude < PickupRadiusSqr)
        {
            if (owner.CollectBloodFuel(fuelValue)) Destroy(gameObject);
        }
    }
}