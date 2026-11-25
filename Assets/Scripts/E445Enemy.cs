using UnityEngine;

/// <summary>
/// Lightweight melee AI with readable attack wind-up, hit feedback and elite phase.
/// No voice lines: combat feedback is visual or subtitle-based.
/// </summary>
public class E445Enemy : MonoBehaviour
{
    private E445Gameplay game;
    private float health;
    private float maximumHealth;
    private float damage;
    private float attackRange;
    private float attackInterval;
    private float attackTimer;
    private float windupTimer;
    private float staggerTimer;
    private bool dead;
    private bool elite;
    private bool enraged;
    private bool rangedWindup;
    private bool echoTrial;
    private int archetype;
    private int strafeSign;
    private Renderer bodyRenderer;
    private MaterialPropertyBlock colorBlock;
    private static readonly int ColorPropertyId = Shader.PropertyToID("_Color");
    private Transform playerTarget;
    private Color baseColor;
    private bool initialized;

    public float CurrentHealth { get { return Mathf.Max(0f, health); } }
    public float MaximumHealth { get { return Mathf.Max(1f, maximumHealth); } }

    public void Initialize(E445Gameplay owner, float hp, float hitDamage, float range, float interval, bool isElite = false, bool isEchoTrial = false, int enemyArchetype = 0)
    {
        game = owner;
        Camera targetCamera = Camera.main;
        playerTarget = targetCamera != null ? targetCamera.transform : null;
        archetype = Mathf.Clamp(enemyArchetype, 0, 2);
        strafeSign = Random.value < 0.5f ? -1 : 1;
        float healthScale = archetype == 1 ? 0.78f : (archetype == 2 ? 1.55f : 1f);
        float damageScale = archetype == 1 ? 0.88f : (archetype == 2 ? 1.32f : 1f);
        health = Mathf.Max(1f, hp * E445Settings.EnemyHealthMultiplier * healthScale);
        maximumHealth = health;
        damage = hitDamage * E445Settings.EnemyDamageMultiplier * damageScale;
        attackRange = range * (archetype == 2 ? 1.2f : 1f);
        attackInterval = interval * (archetype == 1 ? 0.78f : (archetype == 2 ? 1.32f : 1f));
        elite = isElite;
        echoTrial = isEchoTrial;
        attackTimer = Random.Range(0.45f, 1.15f);
        bodyRenderer = GetComponent<Renderer>();
        if (bodyRenderer != null)
        {
            baseColor = bodyRenderer.sharedMaterial != null ? bodyRenderer.sharedMaterial.color : Color.white;
            if (!elite && archetype == 1) baseColor = Color.Lerp(baseColor, new Color(0.22f, 0.85f, 0.78f), 0.3f);
            if (!elite && archetype == 2) baseColor = Color.Lerp(baseColor, new Color(0.85f, 0.34f, 0.18f), 0.32f);
            SetBodyColor(baseColor);
        }
        if (!elite && archetype == 1) transform.localScale *= 0.82f;
        if (!elite && archetype == 2) transform.localScale *= 1.24f;
        if (!elite) BuildEnemyArmor();
        initialized = true;
    }

    private void BuildEnemyArmor()
    {
        Color armorColor = archetype == 1
            ? new Color(0.12f, 0.58f, 0.58f)
            : (archetype == 2 ? new Color(0.52f, 0.19f, 0.12f) : new Color(0.19f, 0.24f, 0.32f));
        CreateArmorPiece("Shoulder Plate L", new Vector3(-0.34f, 0.48f, 0f), new Vector3(0.34f, 0.28f, 0.42f), armorColor, -12f);
        CreateArmorPiece("Shoulder Plate R", new Vector3(0.34f, 0.48f, 0f), new Vector3(0.34f, 0.28f, 0.42f), armorColor, 12f);
        CreateArmorPiece("Chest Signal", new Vector3(0f, 0.12f, 0.39f), new Vector3(0.16f, 0.34f, 0.055f),
            archetype == 1 ? new Color(0.22f, 0.95f, 0.88f) : (archetype == 2 ? new Color(1f, 0.28f, 0.12f) : new Color(0.72f, 0.16f, 0.2f)), 0f);
    }

    private void CreateArmorPiece(string pieceName, Vector3 localPosition, Vector3 localScale, Color color, float yaw)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
        piece.name = pieceName;
        piece.transform.SetParent(transform, false);
        piece.transform.localPosition = localPosition;
        piece.transform.localScale = localScale;
        piece.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        Collider pieceCollider = piece.GetComponent<Collider>();
        if (pieceCollider != null) Destroy(pieceCollider);
        Renderer pieceRenderer = piece.GetComponent<Renderer>();
        if (pieceRenderer != null)
        {
            if (colorBlock == null) colorBlock = new MaterialPropertyBlock();
            pieceRenderer.GetPropertyBlock(colorBlock);
            colorBlock.SetColor(ColorPropertyId, color);
            pieceRenderer.SetPropertyBlock(colorBlock);
        }
    }

    private void Update()
    {
        if (dead || !initialized || game == null || E445Gameplay.Instance != game) return;
        if (game.IsCombatFrozen) return;
        if (playerTarget == null)
        {
            Camera targetCamera = Camera.main;
            if (targetCamera == null) return;
            playerTarget = targetCamera.transform;
        }
        Transform player = playerTarget;

        if (elite && !enraged && health <= maximumHealth * 0.5f)
        {
            enraged = true;
            attackInterval *= 0.72f;
            damage *= 1.22f;
            if (bodyRenderer != null)
            {
                baseColor = Color.Lerp(baseColor, new Color(0.9f, 0.12f, 0.08f), 0.35f);
                SetBodyColor(baseColor);
            }
        }

        if (staggerTimer > 0f)
        {
            staggerTimer -= Time.deltaTime;
            SetFlash(new Color(1f, 0.72f, 0.22f));
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        // Use squared distances for range checks; most frames do not need a square root.
        float distanceSqr = toPlayer.sqrMagnitude;
        float normalSpeed = archetype == 1 ? 2.65f : (archetype == 2 ? 1.15f : 1.65f);
        float moveSpeed = elite ? (enraged ? 2.8f : 2.15f) : (enraged ? normalSpeed * 1.22f : normalSpeed);
        float engagementRange = elite ? 9f : attackRange;
        if (distanceSqr > engagementRange * engagementRange)
        {
            windupTimer = 0f;
            SetFlash(baseColor);
            if (distanceSqr > 0.0001f)
            {
                Vector3 direction = toPlayer.normalized;
                // Fast units flank at medium range instead of running in a straight line.
                if (!elite && archetype == 1 && distanceSqr < 36f && distanceSqr > 9f)
                {
                    Vector3 lateral = Vector3.Cross(Vector3.up, direction) * strafeSign;
                    direction = (direction * 0.58f + lateral * 0.82f).normalized;
                }
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), Time.deltaTime * (elite ? 5f : 4f));
                transform.position += direction * moveSpeed * Time.deltaTime;
            }
            return;
        }

        attackTimer -= Time.deltaTime;
        if (windupTimer > 0f)
        {
            windupTimer -= Time.deltaTime;
            float flash = elite && enraged ? 0.95f : 0.75f;
            SetFlash(Color.Lerp(baseColor, new Color(1f, 0.12f, 0.08f), flash));
            if (windupTimer <= 0f)
            {
                SetFlash(baseColor);
                if (rangedWindup)
                {
                    game.LaunchBossProjectile(this, damage * 0.85f, transform.position + Vector3.up * 1.25f);
                }
                else if (distanceSqr <= (attackRange + 0.6f) * (attackRange + 0.6f))
                {
                    game.DamagePlayer(damage, elite ? "ضربه سنگین نگهبان فصل به تو برخورد کرد!" : "ضربه نگهبان به تو برخورد کرد!", false, this);
                }
                else if (elite)
                {
                    game.ShowCombatMessage("با جاخالی به‌موقع از ضربه نزدیک باس فرار کردی.");
                }
                rangedWindup = false;
                attackTimer = attackInterval;
            }
        }
        else
        {
            SetFlash(baseColor);
            if (attackTimer <= 0f)
            {
                rangedWindup = elite && distanceSqr > 10.24f; // 3.2 units squared.
                windupTimer = elite
                    ? (rangedWindup ? (enraged ? 0.55f : 0.82f) : (enraged ? 0.42f : 0.64f))
                    : (archetype == 1 ? 0.42f : (archetype == 2 ? 0.82f : 0.58f));
                if (elite && rangedWindup)
                    game.ShowCombatMessage("باس انرژی جمع می‌کند؛ از مسیر موج دور شو!");
            }
        }
    }

    private void SetFlash(Color color)
    {
        SetBodyColor(color);
    }

    private void SetBodyColor(Color color)
    {
        if (bodyRenderer == null) return;
        if (colorBlock == null) colorBlock = new MaterialPropertyBlock();
        bodyRenderer.GetPropertyBlock(colorBlock);
        colorBlock.SetColor(ColorPropertyId, color);
        bodyRenderer.SetPropertyBlock(colorBlock);
    }

    public void TakeDamage(float amount)
    {
        if (dead || amount <= 0f) return;
        // Heavy units trade speed for durability; their armor reduces incoming damage.
        if (!elite && archetype == 2) amount *= 0.82f;
        health -= amount;
        staggerTimer = elite ? 0.06f : 0.1f;
        if (health <= 0f)
        {
            dead = true;
            if (game != null) game.OnSentinelKilled(transform.position, elite, echoTrial);
            Destroy(gameObject);
        }
    }
}
