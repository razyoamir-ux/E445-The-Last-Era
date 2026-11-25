using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Reusable, dodgeable energy projectile fired by chapter guardians.
/// A small per-process pool avoids repeated primitive, collider and material allocation.
/// </summary>
public class E445Projectile : MonoBehaviour
{
    private const int MaximumPooledProjectiles = 32;
    private static readonly Stack<E445Projectile> Pool = new Stack<E445Projectile>();
    private static Material sharedBoltMaterial;
    private static MaterialPropertyBlock boltProperties;

    private E445Gameplay game;
    private E445Enemy source;
    private Transform playerTarget;
    private Vector3 direction;
    private float damage;
    private float speed;
    private float lifetime;
    private bool isInPool;

    public static E445Projectile Spawn(E445Gameplay owner, E445Enemy attacker,
        Vector3 origin, Vector3 target, float hitDamage, float travelSpeed, Color boltColor)
    {
        if (owner == null) return null;

        E445Projectile projectile = null;
        while (Pool.Count > 0 && projectile == null)
            projectile = Pool.Pop();

        if (projectile == null)
        {
            GameObject boltObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boltObject.name = "Guardian Energy Bolt";
            Collider boltCollider = boltObject.GetComponent<Collider>();
            if (boltCollider != null) boltCollider.enabled = false;
            projectile = boltObject.AddComponent<E445Projectile>();
            projectile.BuildBoltSilhouette();
        }

        projectile.transform.SetParent(owner.transform, false);
        projectile.transform.position = origin;
        projectile.transform.localScale = Vector3.one * 0.42f;

        Material boltMaterial = GetSharedBoltMaterial();
        ApplyBoltColor(projectile.GetComponent<Renderer>(), boltColor, boltMaterial);
        Renderer[] finRenderers = projectile.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < finRenderers.Length; i++)
            if (finRenderers[i] != projectile.GetComponent<Renderer>())
                ApplyBoltColor(finRenderers[i], boltColor, boltMaterial);

        projectile.gameObject.SetActive(true);
        projectile.Initialize(owner, attacker, target, hitDamage, travelSpeed);
        return projectile;
    }

    private void BuildBoltSilhouette()
    {
        Material material = GetSharedBoltMaterial();
        CreateBoltFin("Bolt Fin A", new Vector3(0f, 0f, -0.34f), new Vector3(0.075f, 0.34f, 0.12f), 45f, material);
        CreateBoltFin("Bolt Fin B", new Vector3(0f, 0f, -0.34f), new Vector3(0.075f, 0.34f, 0.12f), -45f, material);
    }

    private void CreateBoltFin(string finName, Vector3 localPosition, Vector3 localScale, float roll, Material material)
    {
        GameObject fin = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fin.name = finName;
        fin.transform.SetParent(transform, false);
        fin.transform.localPosition = localPosition;
        fin.transform.localScale = localScale;
        fin.transform.localRotation = Quaternion.Euler(0f, 0f, roll);
        Collider finCollider = fin.GetComponent<Collider>();
        if (finCollider != null) finCollider.enabled = false;
        Renderer finRenderer = fin.GetComponent<Renderer>();
        if (finRenderer != null && material != null) finRenderer.sharedMaterial = material;
    }

    private static Material GetSharedBoltMaterial()
    {
        if (sharedBoltMaterial == null)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            if (shader != null)
            {
                sharedBoltMaterial = new Material(shader);
                sharedBoltMaterial.EnableKeyword("_EMISSION");
                sharedBoltMaterial.color = Color.white;
            }
        }

        return sharedBoltMaterial;
    }

    private static void ApplyBoltColor(Renderer target, Color color, Material material)
    {
        if (target == null || material == null) return;
        target.sharedMaterial = material;
        if (boltProperties == null) boltProperties = new MaterialPropertyBlock();
        target.GetPropertyBlock(boltProperties);
        boltProperties.SetColor("_Color", color);
        boltProperties.SetColor("_EmissionColor", color * 1.8f);
        target.SetPropertyBlock(boltProperties);
    }

    public void Initialize(E445Gameplay owner, E445Enemy attacker, Vector3 target,
        float hitDamage, float travelSpeed)
    {
        game = owner;
        source = attacker;
        Camera targetCamera = Camera.main;
        playerTarget = targetCamera != null ? targetCamera.transform : null;
        Vector3 delta = target - transform.position;
        direction = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector3.forward;
        damage = Mathf.Max(0f, hitDamage);
        speed = Mathf.Max(1f, travelSpeed);
        lifetime = 0f;
        isInPool = false;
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
            ReturnToPool();
            return;
        }

        if (lifetime >= 3.5f) ReturnToPool();
    }

    private void ReturnToPool()
    {
        if (isInPool) return;
        isInPool = true;
        game = null;
        source = null;
        playerTarget = null;
        direction = Vector3.zero;
        damage = 0f;
        speed = 0f;
        lifetime = 0f;

        gameObject.SetActive(false);
        if (Pool.Count < MaximumPooledProjectiles)
            Pool.Push(this);
        else
            Destroy(gameObject);
    }
}
