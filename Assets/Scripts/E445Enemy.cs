using UnityEngine;

/// <summary>Small low-cost melee enemy used in the first E445 arena encounter.</summary>
public class E445Enemy : MonoBehaviour
{
    private E445Gameplay game;
    private float health;
    private float damage;
    private float attackRange;
    private float attackInterval;
    private float attackTimer;
    private bool dead;

    public void Initialize(E445Gameplay owner, float hp, float hitDamage, float range, float interval)
    {
        game = owner;
        health = hp;
        damage = hitDamage;
        attackRange = range;
        attackInterval = interval;
        attackTimer = Random.Range(0.4f, 1.2f);
    }

    private void Update()
    {
        if (dead || game == null || E445Gameplay.Instance != game) return;
        Transform player = Camera.main != null ? Camera.main.transform : null;
        if (player == null) return;
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float distance = toPlayer.magnitude;
        if (distance > attackRange)
        {
            Vector3 direction = toPlayer.normalized;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 4f);
            transform.position += direction * 1.65f * Time.deltaTime;
        }
        else
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f)
            {
                attackTimer = attackInterval;
                game.DamagePlayer(damage, "نگهبان آرکادیا به تو ضربه زد!");
            }
        }
    }

    public void TakeDamage(float amount)
    {
        if (dead) return;
        health -= amount;
        if (health <= 0f)
        {
            dead = true;
            if (game != null) game.OnSentinelKilled(transform.position);
            Destroy(gameObject);
        }
    }
}