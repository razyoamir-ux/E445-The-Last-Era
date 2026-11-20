using UnityEngine;

/// <summary>
/// Lightweight melee AI with readable attack wind-up, hit feedback and difficulty scaling.
/// No voice lines: all combat feedback is visual or subtitle-based.
/// </summary>
public class E445Enemy : MonoBehaviour
{
    private E445Gameplay game;
    private float health;
    private float damage;
    private float attackRange;
    private float attackInterval;
    private float attackTimer;
    private float windupTimer;
    private float staggerTimer;
    private bool dead;
    private Renderer bodyRenderer;
    private Color baseColor;
    private bool initialized;

    public void Initialize(E445Gameplay owner, float hp, float hitDamage, float range, float interval)
    {
        game = owner;
        health = Mathf.Max(1f, hp);
        damage = hitDamage * E445Settings.EnemyDamageMultiplier;
        attackRange = range;
        attackInterval = interval;
        attackTimer = Random.Range(0.45f, 1.15f);
        bodyRenderer = GetComponent<Renderer>();
        if (bodyRenderer != null) baseColor = bodyRenderer.material.color;
        initialized = true;
    }

    private void Update()
    {
        if (dead || !initialized || game == null || E445Gameplay.Instance != game) return;
        if (game.IsCombatFrozen) return;
        Transform player = Camera.main != null ? Camera.main.transform : null;
        if (player == null) return;

        if (staggerTimer > 0f)
        {
            staggerTimer -= Time.deltaTime;
            SetFlash(new Color(1f, 0.72f, 0.22f));
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;
        if (distance > attackRange)
        {
            windupTimer = 0f;
            SetFlash(baseColor);
            if (distance > 0.01f)
            {
                Vector3 direction = toPlayer.normalized;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 4f);
                transform.position += direction * 1.65f * Time.deltaTime;
            }
            return;
        }

        attackTimer -= Time.deltaTime;
        if (windupTimer > 0f)
        {
            windupTimer -= Time.deltaTime;
            SetFlash(Color.Lerp(baseColor, new Color(1f, 0.12f, 0.08f), 0.75f));
            if (windupTimer <= 0f)
            {
                SetFlash(baseColor);
                game.DamagePlayer(damage, "ضربه نگهبان به تو برخورد کرد!", false, this);
                attackTimer = attackInterval;
            }
        }
        else
        {
            SetFlash(baseColor);
            if (attackTimer <= 0f)
            {
                // A visible warning window makes parry and dodge timing fair.
                windupTimer = 0.58f;
            }
        }
    }

    private void SetFlash(Color color)
    {
        if (bodyRenderer != null) bodyRenderer.material.color = color;
    }

    public void TakeDamage(float amount)
    {
        if (dead || amount <= 0f) return;
        health -= amount;
        staggerTimer = 0.1f;
        if (health <= 0f)
        {
            dead = true;
            if (game != null) game.OnSentinelKilled(transform.position);
            Destroy(gameObject);
        }
    }
}
