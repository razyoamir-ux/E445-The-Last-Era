using UnityEngine;

/// <summary>
/// Lightweight, dodgeable energy projectile fired by chapter guardians.
/// It has no voice or external asset dependency.
/// </summary>
public class E445Projectile : MonoBehaviour
{
    private E445Gameplay game;
    private E445Enemy source;
    private Transform playerTarget;
    private Vector3 direction;
    private float damage;
    private float speed;
    private float lifetime;

    public void Initialize(E445Gameplay owner, E445Enemy attacker, Vector3 target, float hitDamage, float travelSpeed)
    {
        game = owner;
        Camera targetCamera = Camera.main;
        playerTarget = targetCamera != null ? targetCamera.transform : null;
        source = attacker;
        Vector3 delta = target - transform.position;
        direction = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector3.forward;
        damage = Mathf.Max(0f, hitDamage);
        speed = Mathf.Max(1f, travelSpeed);
    }

    private void Update()
    {
        if (game == null || game.IsCombatFrozen) return;
        float step = speed * Time.deltaTime;
        transform.position += direction * step;
        transform.Rotate(Vector3.one * 240f * Time.deltaTime, Space.Self);
        lifetime += Time.deltaTime;

        if (playerTarget == null)
        {
            Camera targetCamera = Camera.main;
            if (targetCamera != null) playerTarget = targetCamera.transform;
        }
        if (playerTarget != null &&
            (transform.position - playerTarget.position).sqrMagnitude <= 1.1025f)
        {
            game.DamagePlayer(damage, "پرتابه انرژی نگهبان به تو برخورد کرد!", false, source);
            Destroy(gameObject);
            return;
        }

        if (lifetime >= 3.5f) Destroy(gameObject);
    }
}
