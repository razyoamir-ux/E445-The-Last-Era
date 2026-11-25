using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// First playable E445 prototype: first-person movement, dash, melee combat,
/// one multi-phase boss, Persian subtitle-only dialogue and lightweight HUD.
/// Uses primitive geometry so the prototype needs no external assets.
/// </summary>
public class E445Gameplay : MonoBehaviour
{
    public static E445Gameplay Instance { get; private set; }
    private static readonly Dictionary<Color, Material> SharedColorMaterials = new Dictionary<Color, Material>();
    private static Material sharedBloodFuelMaterial;

    private CharacterController controller;
    private Transform playerRoot;
    private Camera playerCamera;
    private Transform boss;
    private Transform campaignBoss;
    private Transform echoTrialBoss;
    private bool echoTrialSpawned;
    private float playerHealth = 100f;
    private float bossHealth = 260f;
    private float verticalVelocity;
    private float yaw, pitch;
    private float attackCooldown, dashCooldown, bossAttackCooldown;
    private float subtitleUntil;
    private float damageFlashTimer;
    private string subtitle = "";
    private string objective = "هدف: نگهبان نخستین را شکست بده";
    private bool gameOver;
    private bool victory;
    private bool endingAnimationActive;
    private bool paused;
    private bool slowMotionEnabled;
    private GUIStyle hudStyle, subtitleStyle, titleStyle;
    private float elapsed;
    private int bossPhase = 1;
    private bool bossRewardGranted;
    private int chapterIndex = 1;
    private Transform[] memoryFragments;
    private int fragmentsCollected;
    private Transform extractionBeacon;
    private Transform checkpointMarker;
    private Vector3 checkpointPosition;
    private float nextCheckpointZ;
    private int respawnsRemaining = 2;
    private bool checkpointReached;
    private bool resumeCheckpoint;
    private bool survivalMode;
    private int survivalWave;
    private bool survivalIntermission;
    private float survivalIntermissionTimer;
    private Transform[] sevenGateNodes;
    private int gatesActivated;
    private Transform[] creatorTerminals;
    private int terminalsActivated;
    private Transform[] commandShards;
    private int commandShardsCollected;
    private Transform[] chapterSevenChoices;
    private bool chapterSevenPathChosen;
    private Transform[] finalChoiceItems;
    private int finalChoiceCollected;
    private string interactionPrompt = "";
    private int enemiesRemaining;
    private int weaponIndex = 0;
    private Transform weaponViewRoot;
    private Transform[] weaponModels;
    private Transform muzzleFlash;
    private Vector3 weaponBasePosition;
    private float weaponSwingTimer;
    private float muzzleFlashTimer;
    private string[] weaponNames = { "شمشیر انرژی", "تفنگ پالس", "شاتگان" };
    private int pulseAmmo = 120, pulseReserve = 360;
    private int shotgunAmmo = 24, shotgunReserve = 72;
    private float reloadTimer;
    private bool reloading;
    private Transform[] medkits;
    private Transform[] echoCaches;
    private int echoCachesFound;
    private float bloodFuel;
    private const float MaxBloodFuel = 100f;
    private const float DashFuelCost = 20f;
    private float bloodOverdriveTimer;
    private float parryWindowTimer;
    private const float BloodOverdriveCost = 35f;
    private const float BloodOverdriveDuration = 8f;

    private void Awake()
    {
        // Establish the singleton before Start so enemies and pickups can safely
        // verify that they belong to the active gameplay session.
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public bool IsCombatFrozen { get { return paused || victory || gameOver; } }

    public static void BeginSurvival()
    {
        if (Instance != null)
        {
            E445Gameplay previous = Instance;
            Instance = null;
            Destroy(previous.gameObject);
        }
        Time.timeScale = 1f;
        GameObject root = new GameObject("E445 Survival Arena");
        E445Gameplay game = root.AddComponent<E445Gameplay>();
        game.chapterIndex = 1;
        game.survivalMode = true;
    }

    public static void Begin(int chapter = 1, bool resume = false)
    {
        // Starting another chapter always creates a fresh world and fresh state.
        if (Instance != null)
        {
            E445Gameplay previous = Instance;
            Instance = null;
            Destroy(previous.gameObject);
        }
        Time.timeScale = 1f;
        int selectedChapter = Mathf.Clamp(chapter, 1, 8);
        E445SaveSystem.SetCurrentChapter(selectedChapter);
        if (!resume)
        {
            E445SaveSystem.ClearCheckpoint(selectedChapter);
            if (selectedChapter == 7) E445SaveSystem.ClearStoryChoice();
        }
        GameObject root = new GameObject("E445 Gameplay");
        E445Gameplay game = root.AddComponent<E445Gameplay>();
        game.chapterIndex = selectedChapter;
        game.resumeCheckpoint = resume;
    }

    private void Start()
    {
        E445Settings.ApplyQuality();
        if (chapterIndex == 2) BuildChapterTwoWorld();
        else if (chapterIndex == 3) BuildChapterThreeWorld();
        else if (chapterIndex == 4) BuildChapterFourWorld();
        else if (chapterIndex == 5) BuildChapterFiveWorld();
        else if (chapterIndex == 6) BuildChapterSixWorld();
        else if (chapterIndex == 7)
        {
            BuildChapterSevenWorld();
            if (resumeCheckpoint && E445SaveSystem.StoryChoice > 0)
            {
                chapterSevenPathChosen = true;
                if (chapterSevenChoices != null)
                    for (int i = 0; i < chapterSevenChoices.Length; i++)
                        if (chapterSevenChoices[i] != null) Destroy(chapterSevenChoices[i].gameObject);
                BuildChapterSevenRoute(E445SaveSystem.StoryChoice);
            }
        }
        else if (chapterIndex == 8) BuildChapterEightWorld();
        else BuildWorld();
        if (survivalMode)
        {
            if (boss != null) Destroy(boss.gameObject);
            boss = null;
            E445Enemy[] initialEnemies = FindObjectsOfType<E445Enemy>();
            for (int i = 0; i < initialEnemies.Length; i++) { initialEnemies[i].enabled = false; Destroy(initialEnemies[i].gameObject); }
            enemiesRemaining = 0;
        }
        else if (chapterIndex >= 2 && chapterIndex <= 6 || chapterIndex == 8) SpawnCampaignBoss();
        if (!survivalMode)
        {
            SetupCheckpoint();
            if (chapterIndex != 7) { SetupEchoCaches(); SetupChapterMedkits(); }
        }
        else
        {
            StartSurvivalWave();
        }
        CreateWeaponViewModel();
        int loadedModPrefabs = E445ModLoader.LoadEnabledMods(transform);
        if (loadedModPrefabs > 0) ShowSubtitle(loadedModPrefabs + " بخش ماد بارگذاری شد.", 3f);
        if (survivalMode) ShowSubtitle("میدان بقا: ده موج دشمن؛ هر موج سخت‌تر از قبلی. تا آخر دوام بیاور!", 5f);
        else ShowSubtitle(chapterIndex == 2 ? "E445: شهر بی‌نام... انگار خاطرات اینجا زنده‌اند." : chapterIndex == 3 ? "E445: کتابخانه فراموش‌شدگان... هر کتاب، خاطره یک زندگی است." : chapterIndex == 4 ? "E445: هفت دروازه... هر کدام یک انتخاب، هر انتخاب بهایی دارد." : chapterIndex == 5 ? "E445: سازندگانم حقیقت را پنهان کردند؛ اینجا رد خون آن‌هاست." : chapterIndex == 6 ? "E445: فرمان آخر فعال شده؛ باید پیش از پاک‌سازی، آن را متوقف کنم." : "E445: اینجا کجاست؟ چرا صدایم... در ذهنم است؟", 5f);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void BuildWorld()
    {
        RenderSettings.ambientLight = new Color(0.22f, 0.25f, 0.32f);
        RenderSettings.fog = false; // Disabled for the minimum-spec profile.
        RenderSettings.fogColor = new Color(0.035f, 0.045f, 0.07f);
        RenderSettings.fogDensity = 0.012f;

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Ruined Arena Floor";
        floor.transform.position = new Vector3(0, -0.55f, 0);
        floor.transform.localScale = new Vector3(34, 1, 34);
        SetColor(floor, new Color(0.12f, 0.15f, 0.2f));

        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f;
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pillar.name = "Ancient Pillar";
            pillar.transform.position = new Vector3(Mathf.Sin(a) * 13f, 2.2f, Mathf.Cos(a) * 13f);
            pillar.transform.localScale = new Vector3(1.3f, 5.5f, 1.3f);
            pillar.transform.rotation = Quaternion.Euler(0, i * 17f, 0);
            SetColor(pillar, new Color(0.16f, 0.19f, 0.25f));
        }

        BuildArenaDressing();

        GameObject lightObject = new GameObject("Arena Moonlight");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 0.65f;
        light.shadows = LightShadows.None;
        light.color = new Color(0.55f, 0.7f, 1f);
        lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0);

        GameObject player = new GameObject("E445 Player");
        playerRoot = player.transform;
        player.transform.position = new Vector3(0, 0.1f, -8f);
        controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.36f;
        controller.center = new Vector3(0, 0.9f, 0);
        playerCamera = new GameObject("Player Camera").AddComponent<Camera>();
        playerCamera.gameObject.AddComponent<E445RetroVisuals>();
        playerCamera.transform.SetParent(player.transform);
        playerCamera.transform.localPosition = new Vector3(0, 1.58f, 0);
        playerCamera.fieldOfView = 75f;
        playerCamera.farClipPlane = 90f;
        playerCamera.nearClipPlane = 0.08f;
        playerCamera.tag = "MainCamera";

        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemy.name = "FIRST GUARDIAN - BOSS";
        enemy.transform.position = new Vector3(0, 1.45f, 7f);
        enemy.transform.localScale = new Vector3(1.65f, 1.45f, 1.65f);
        SetColor(enemy, new Color(0.38f, 0.08f, 0.11f));
        boss = enemy.transform;

        // Three lightweight sentinels make the arena a combat encounter, not only a boss room.
        Vector3[] sentinelPositions = { new Vector3(-7f, 1f, 1f), new Vector3(7f, 1f, 1f), new Vector3(0f, 1f, 11f) };
        for (int i = 0; i < sentinelPositions.Length; i++)
        {
            GameObject sentinel = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            sentinel.name = "Arcadia Sentinel " + (i + 1);
            sentinel.transform.position = sentinelPositions[i];
            sentinel.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
            SetColor(sentinel, new Color(0.12f, 0.42f, 0.48f));
            E445Enemy ai = sentinel.AddComponent<E445Enemy>();
            ai.Initialize(this, 65f, 7f, 1.8f, 2.1f, false, false, i % 3);
            enemiesRemaining++;
        }

        medkits = new Transform[3];
        Vector3[] medkitPositions = { new Vector3(-10f, 0.35f, -5f), new Vector3(10f, 0.35f, -4f), new Vector3(0f, 0.35f, 13f) };
        for (int i = 0; i < medkitPositions.Length; i++)
        {
            GameObject kit = GameObject.CreatePrimitive(PrimitiveType.Cube);
            kit.name = "Emergency Repair Cell";
            kit.transform.position = medkitPositions[i];
            kit.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            kit.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            SetColor(kit, new Color(0.12f, 0.85f, 0.42f));
            medkits[i] = kit.transform;
        }

        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "Guardian Core";
        core.transform.SetParent(boss);
        core.transform.localPosition = new Vector3(0, 0.35f, -0.52f);
        core.transform.localScale = new Vector3(0.38f, 0.38f, 0.2f);
        SetColor(core, new Color(0.1f, 0.75f, 1f));
        Destroy(core.GetComponent<Collider>());
    }

 
    private void SpawnCampaignBoss()
    {
        Vector3 position;
        PrimitiveType shape;
        Color color;
        float hp;
        float damage;
        string bossName;

        switch (chapterIndex)
        {
            case 2:
                position = new Vector3(0f, 1.45f, 33f); shape = PrimitiveType.Capsule;
                color = new Color(0.52f, 0.36f, 0.12f); hp = 230f; damage = 16f;
                bossName = "شهردار بی‌نام | نگهبان خاطرات";
                break;
            case 3:
                position = new Vector3(0f, 1.5f, 20.5f); shape = PrimitiveType.Cube;
                color = new Color(0.42f, 0.2f, 0.62f); hp = 260f; damage = 17f;
                bossName = "کتابدار خاموش | نگهبان آرشیو";
                break;
            case 4:
                position = new Vector3(6f, 1.5f, 34f); shape = PrimitiveType.Cylinder;
                color = new Color(0.58f, 0.25f, 0.12f); hp = 285f; damage = 18f;
                bossName = "داور هفتم | نگهبان دروازه";
                break;
            case 5:
                position = new Vector3(10f, 1.5f, 34f); shape = PrimitiveType.Capsule;
                color = new Color(0.62f, 0.12f, 0.1f); hp = 320f; damage = 19f;
                bossName = "معمار گناه | سلاح سازندگان";
                break;
            case 6:
                position = new Vector3(10f, 1.5f, 28f); shape = PrimitiveType.Sphere;
                color = new Color(0.12f, 0.48f, 0.58f); hp = 340f; damage = 20f;
                bossName = "فرمانده خاموشی | قلب فرمان";
                break;
            case 7:
                bool preserveRoute = E445SaveSystem.StoryChoice != 2;
                position = new Vector3(preserveRoute ? -7f : 7f, 1.5f, 33f);
                shape = preserveRoute ? PrimitiveType.Sphere : PrimitiveType.Cube;
                color = preserveRoute ? new Color(0.18f, 0.58f, 0.68f) : new Color(0.65f, 0.16f, 0.12f);
                hp = preserveRoute ? 300f : 350f;
                damage = preserveRoute ? 18f : 21f;
                bossName = preserveRoute ? "داور خاطرات | مسیر آبی" : "جلاد سرخ | مسیر رهایی";
                break;
            default:
                position = new Vector3(10f, 1.5f, 28f); shape = PrimitiveType.Cube;
                bool preserve = E445SaveSystem.StoryChoice != 2;
                color = preserve ? new Color(0.18f, 0.58f, 0.68f) : new Color(0.65f, 0.16f, 0.12f);
                hp = preserve ? 380f : 420f;
                damage = preserve ? 20f : 22f;
                bossName = preserve ? "نگهبان سپیده‌دم | آخرین خاطره" : "جلاد رهایی | آخرین فرمان";
                break;
        }

        GameObject elite = GameObject.CreatePrimitive(shape);
        elite.name = bossName;
        elite.transform.position = position;
        elite.transform.localScale = chapterIndex == 4 ? new Vector3(1.65f, 1.8f, 1.65f) : new Vector3(1.8f, 2f, 1.8f);
        SetColor(elite, color);
        Renderer renderer = elite.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material.EnableKeyword("_EMISSION");
            renderer.material.SetColor("_EmissionColor", color * 0.22f);
        }

        // Distinct low-poly armor fins make each chapter guardian readable without external assets.
        for (int i = 0; i < 2; i++)
        {
            GameObject fin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fin.name = "Guardian Armor Fin";
            fin.transform.SetParent(elite.transform, false);
            fin.transform.localPosition = new Vector3(i == 0 ? -0.72f : 0.72f, 0.35f, 0f);
            fin.transform.localScale = new Vector3(0.42f, 1.15f, 0.38f);
            fin.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -18f : 18f);
            SetColor(fin, color * 0.72f);
            Collider finCollider = fin.GetComponent<Collider>();
            if (finCollider != null) Destroy(finCollider);
        }

        // A bright front-facing weakpoint gives the player a clear combat target.
        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "Guardian Exposed Core";
        core.transform.SetParent(elite.transform, false);
        core.transform.localPosition = new Vector3(0f, 0.12f, 0.92f);
        core.transform.localScale = new Vector3(0.48f, 0.48f, 0.24f);
        Collider coreCollider = core.GetComponent<Collider>();
        if (coreCollider != null) Destroy(coreCollider);
        SetColor(core, new Color(1f, 0.22f, 0.075f));
        Renderer coreRenderer = core.GetComponent<Renderer>();
        if (coreRenderer != null && coreRenderer.sharedMaterial != null)
        {
            coreRenderer.material = new Material(coreRenderer.sharedMaterial);
            coreRenderer.material.EnableKeyword("_EMISSION");
            coreRenderer.material.SetColor("_EmissionColor", new Color(1f, 0.12f, 0.035f) * 1.6f);
        }
        core.AddComponent<E445BossCorePulse>();

        E445Enemy ai = elite.AddComponent<E445Enemy>();
        ai.Initialize(this, hp, damage, 2.8f, 2.1f, true);
        campaignBoss = elite.transform;
        enemiesRemaining++;
        if (E445Audio.Instance != null) E445Audio.Instance.PlayBossArrival();
        ShowSubtitle(bossName + " وارد میدان شد. هسته‌اش را هدف بگیر؛ حمله‌هایش را دفع کن.", 4.5f);
    }

    private void BuildChapterTwoWorld()
    {
        RenderSettings.ambientLight = new Color(0.19f, 0.22f, 0.27f);
        RenderSettings.fog = false;
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Nameless City Road";
        floor.transform.position = new Vector3(0f, -0.55f, 4f);
        floor.transform.localScale = new Vector3(24f, 1f, 82f);
        SetColor(floor, new Color(0.12f, 0.13f, 0.15f));

        for (int i = 0; i < 7; i++)
        {
            float z = -18f + i * 8f;
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject building = GameObject.CreatePrimitive(PrimitiveType.Cube);
                building.name = "Abandoned City Block";
                building.transform.position = new Vector3(side * 13.5f, 2.5f + (i % 3) * 0.8f, z);
                building.transform.localScale = new Vector3(7f, 6f + (i % 3) * 1.6f, 7f);
                SetColor(building, new Color(0.17f + (i % 2) * 0.025f, 0.19f, 0.23f));
            }
        }

        GameObject moon = new GameObject("Nameless City Light");
        Light cityLight = moon.AddComponent<Light>();
        cityLight.type = LightType.Directional;
        cityLight.intensity = 0.48f;
        cityLight.shadows = LightShadows.None;
        cityLight.color = new Color(0.48f, 0.62f, 0.82f);
        moon.transform.rotation = Quaternion.Euler(42f, -24f, 0f);

        GameObject player = new GameObject("E445 Player");
        playerRoot = player.transform;
        player.transform.position = new Vector3(0f, 0.1f, -24f);
        controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.36f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        playerCamera = new GameObject("Player Camera").AddComponent<Camera>();
        playerCamera.gameObject.AddComponent<E445RetroVisuals>();
        playerCamera.transform.SetParent(player.transform);
        playerCamera.transform.localPosition = new Vector3(0f, 1.58f, 0f);
        playerCamera.fieldOfView = 75f;
        playerCamera.farClipPlane = 90f;
        playerCamera.nearClipPlane = 0.08f;
        playerCamera.tag = "MainCamera";

        Vector3[] enemyPositions = { new Vector3(-5f, 1f, -10f), new Vector3(5f, 1f, 0f), new Vector3(-5f, 1f, 13f), new Vector3(5f, 1f, 23f) };
        for (int i = 0; i < enemyPositions.Length; i++)
        {
            GameObject drone = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            drone.name = "Nameless City Warden " + (i + 1);
            drone.transform.position = enemyPositions[i];
            drone.transform.localScale = new Vector3(0.9f, 1.1f, 0.9f);
            SetColor(drone, new Color(0.38f, 0.25f, 0.1f));
            drone.AddComponent<E445Enemy>().Initialize(this, 58f, 8f, 1.9f, 1.9f, false, false, i % 3);
            enemiesRemaining++;
        }

        Vector3[] fragmentPositions = { new Vector3(-4f, 0.8f, -2f), new Vector3(4f, 0.8f, 12f), new Vector3(0f, 0.8f, 29f) };
        memoryFragments = new Transform[fragmentPositions.Length];
        for (int i = 0; i < fragmentPositions.Length; i++)
        {
            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shard.name = "Lost Memory Fragment " + (i + 1);
            shard.transform.position = fragmentPositions[i];
            shard.transform.localScale = Vector3.one * 0.9f;
            SetColor(shard, new Color(0.08f, 0.72f, 0.92f));
            memoryFragments[i] = shard.transform;
        }

        GameObject exit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        exit.name = "City Memory Gate";
        exit.transform.position = new Vector3(0f, 0.15f, 37f);
        exit.transform.localScale = new Vector3(2.1f, 0.15f, 2.1f);
        SetColor(exit, new Color(0.15f, 0.85f, 0.68f));
        extractionBeacon = exit.transform;
        objective = "هدف: سه تکه خاطره گمشده را در شهر پیدا کن (0/3)";
    }


    private void BuildChapterThreeWorld()
    {
        RenderSettings.ambientLight = new Color(0.24f, 0.19f, 0.31f);
        RenderSettings.fog = false;
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Forgotten Library Floor";
        floor.transform.position = new Vector3(0f, -0.55f, 3f);
        floor.transform.localScale = new Vector3(34f, 1f, 48f);
        SetColor(floor, new Color(0.12f, 0.1f, 0.16f));

        for (int row = 0; row < 5; row++)
        {
            float z = -15f + row * 7.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject shelf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shelf.name = "Ancient Archive Shelf";
                shelf.transform.position = new Vector3(side * 9f, 2.2f, z);
                shelf.transform.localScale = new Vector3(1.1f, 4.5f, 5.5f);
                SetColor(shelf, new Color(0.25f, 0.16f, 0.11f));
                for (int level = 0; level < 4; level++)
                {
                    GameObject books = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    books.name = "Forgotten Volumes";
                    books.transform.position = new Vector3(side * 8.28f, 0.65f + level * 1.05f, z);
                    books.transform.localScale = new Vector3(0.28f, 0.72f, 4.7f);
                    SetColor(books, new Color(0.18f + (level % 2) * 0.08f, 0.22f, 0.38f + (row % 2) * 0.12f));
                }
            }
        }

        for (int i = 0; i < 6; i++)
        {
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Archive Pillar";
            pillar.transform.position = new Vector3((i % 2 == 0 ? -1f : 1f) * 5.5f, 2.1f, -12f + i * 4.8f);
            pillar.transform.localScale = new Vector3(0.55f, 2.1f, 0.55f);
            SetColor(pillar, new Color(0.29f, 0.24f, 0.34f));
        }

        GameObject lightObject = new GameObject("Archive Blue Light");
        Light archiveLight = lightObject.AddComponent<Light>();
        archiveLight.type = LightType.Directional;
        archiveLight.intensity = 0.52f;
        archiveLight.shadows = LightShadows.None;
        archiveLight.color = new Color(0.63f, 0.53f, 0.88f);
        lightObject.transform.rotation = Quaternion.Euler(52f, -28f, 0f);

        GameObject player = new GameObject("E445 Player");
        playerRoot = player.transform;
        player.transform.position = new Vector3(0f, 0.1f, -19f);
        controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.36f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        playerCamera = new GameObject("Player Camera").AddComponent<Camera>();
        playerCamera.gameObject.AddComponent<E445RetroVisuals>();
        playerCamera.transform.SetParent(player.transform);
        playerCamera.transform.localPosition = new Vector3(0f, 1.58f, 0f);
        playerCamera.fieldOfView = 75f;
        playerCamera.farClipPlane = 90f;
        playerCamera.nearClipPlane = 0.08f;
        playerCamera.tag = "MainCamera";

        Vector3[] enemyPositions = { new Vector3(-4f, 1f, -7f), new Vector3(4f, 1f, 5f), new Vector3(0f, 1f, 15f) };
        for (int i = 0; i < enemyPositions.Length; i++)
        {
            GameObject wraith = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            wraith.name = "Archive Wraith " + (i + 1);
            wraith.transform.position = enemyPositions[i];
            wraith.transform.localScale = new Vector3(0.85f, 1.15f, 0.85f);
            SetColor(wraith, new Color(0.28f, 0.12f, 0.38f));
            wraith.AddComponent<E445Enemy>().Initialize(this, 72f, 10f, 2.0f, 2.0f, false, false, i % 3);
            enemiesRemaining++;
        }

        Vector3[] pagePositions = { new Vector3(-5f, 0.9f, -9f), new Vector3(5f, 0.9f, -1f), new Vector3(-5f, 0.9f, 8f), new Vector3(5f, 0.9f, 17f) };
        memoryFragments = new Transform[pagePositions.Length];
        for (int i = 0; i < pagePositions.Length; i++)
        {
            GameObject page = GameObject.CreatePrimitive(PrimitiveType.Cube);
            page.name = "Living Memory Page " + (i + 1);
            page.transform.position = pagePositions[i];
            page.transform.localScale = new Vector3(0.5f, 0.08f, 0.7f);
            page.transform.rotation = Quaternion.Euler(25f, i * 90f, 0f);
            SetColor(page, new Color(0.65f, 0.48f, 0.95f));
            memoryFragments[i] = page.transform;
        }

        GameObject altar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        altar.name = "Central Memory Altar";
        altar.transform.position = new Vector3(0f, 0.2f, 23f);
        altar.transform.localScale = new Vector3(2.8f, 0.2f, 2.8f);
        SetColor(altar, new Color(0.48f, 0.24f, 0.72f));
        extractionBeacon = altar.transform;
        objective = "هدف: چهار صفحه زنده را از میان قفسه‌ها پیدا کن (0/4)";
    }

    private void BuildChapterFourWorld()
    {
        RenderSettings.ambientLight = new Color(0.2f, 0.16f, 0.22f);
        RenderSettings.fog = false;
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Seven Gates Causeway";
        floor.transform.position = new Vector3(0f, -0.55f, 8f);
        floor.transform.localScale = new Vector3(22f, 1f, 76f);
        SetColor(floor, new Color(0.11f, 0.1f, 0.13f));

        GameObject lightObject = new GameObject("Seven Gates Dusk Light");
        Light gateLight = lightObject.AddComponent<Light>();
        gateLight.type = LightType.Directional;
        gateLight.intensity = 0.5f;
        gateLight.shadows = LightShadows.None;
        gateLight.color = new Color(0.85f, 0.58f, 0.42f);
        lightObject.transform.rotation = Quaternion.Euler(48f, -30f, 0f);

        GameObject player = new GameObject("E445 Player");
        playerRoot = player.transform;
        player.transform.position = new Vector3(0f, 0.1f, -23f);
        controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f; controller.radius = 0.36f; controller.center = new Vector3(0f, 0.9f, 0f);
        playerCamera = new GameObject("Player Camera").AddComponent<Camera>();
        playerCamera.gameObject.AddComponent<E445RetroVisuals>();
        playerCamera.transform.SetParent(player.transform);
        playerCamera.transform.localPosition = new Vector3(0f, 1.58f, 0f);
        playerCamera.fieldOfView = 75f; playerCamera.farClipPlane = 90f; playerCamera.nearClipPlane = 0.08f;
        playerCamera.tag = "MainCamera";

        sevenGateNodes = new Transform[7];
        for (int i = 0; i < 7; i++)
        {
            float z = -14f + i * 8f;
            GameObject leftPost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftPost.name = "Gate " + (i + 1) + " Left Pillar";
            leftPost.transform.position = new Vector3(-4.2f, 2.2f, z);
            leftPost.transform.localScale = new Vector3(0.65f, 4.4f, 0.65f);
            SetColor(leftPost, new Color(0.22f, 0.17f, 0.2f));
            GameObject rightPost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightPost.name = "Gate " + (i + 1) + " Right Pillar";
            rightPost.transform.position = new Vector3(4.2f, 2.2f, z);
            rightPost.transform.localScale = new Vector3(0.65f, 4.4f, 0.65f);
            SetColor(rightPost, new Color(0.22f, 0.17f, 0.2f));
            GameObject lintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lintel.name = "Gate " + (i + 1) + " Crown";
            lintel.transform.position = new Vector3(0f, 4.35f, z);
            lintel.transform.localScale = new Vector3(9f, 0.65f, 0.65f);
            SetColor(lintel, new Color(0.22f, 0.17f, 0.2f));
            GameObject node = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            node.name = "Gate " + (i + 1) + " Seal";
            node.transform.position = new Vector3(0f, 1.4f, z - 1.4f);
            node.transform.localScale = Vector3.one * 0.85f;
            SetColor(node, new Color(0.7f, 0.18f, 0.12f));
            sevenGateNodes[i] = node.transform;
        }

        Vector3[] enemyPositions = { new Vector3(-4f, 1f, -5f), new Vector3(4f, 1f, 7f), new Vector3(-4f, 1f, 19f), new Vector3(4f, 1f, 31f) };
        for (int i = 0; i < enemyPositions.Length; i++)
        {
            GameObject sentinel = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            sentinel.name = "Gatebound Warden " + (i + 1);
            sentinel.transform.position = enemyPositions[i];
            sentinel.transform.localScale = new Vector3(0.9f, 1.1f, 0.9f);
            SetColor(sentinel, new Color(0.42f, 0.16f, 0.12f));
            sentinel.AddComponent<E445Enemy>().Initialize(this, 82f, 11f, 2.0f, 1.8f, false, false, i % 3);
            enemiesRemaining++;
        }

        GameObject finalSeal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        finalSeal.name = "Seventh Gate Final Seal";
        finalSeal.transform.position = new Vector3(0f, 0.1f, 39f);
        finalSeal.transform.localScale = new Vector3(3f, 0.18f, 3f);
        SetColor(finalSeal, new Color(0.85f, 0.42f, 0.12f));
        extractionBeacon = finalSeal.transform;
        objective = "هدف: هفت مُهر را به ترتیب فعال کن (0/7)";
    }

    private void CheckSevenGatesInteraction()
    {
        if (sevenGateNodes == null || gatesActivated >= sevenGateNodes.Length) return;
        Transform node = sevenGateNodes[gatesActivated];
        if (node == null) return;
        node.Rotate(Vector3.up, 65f * Time.deltaTime, Space.World);
        if (Vector3.Distance(playerRoot.position, node.position) > 3f) return;
        if (Input.GetKeyDown(KeyCode.E))
        {
            SetColor(node.gameObject, new Color(0.15f, 0.82f, 0.62f));
            gatesActivated++;
            ShowSubtitle(gatesActivated == 7
                ? "دروازه هفتم: «آزادی، نبودن زنجیر نیست؛ پذیرفتن مسئولیت انتخاب است.»"
                : "مُهر " + gatesActivated + " از 7 فعال شد. صدای دروازه بعدی از دور شنیده می‌شود.", 3.2f);
            objective = gatesActivated == 7
                ? (enemiesRemaining > 0 ? "هفت مُهر فعال شد؛ نگهبانان باقی‌مانده را شکست بده" : "هفت مُهر فعال شد؛ به دروازه نهایی برو")
                : "هدف: مُهر بعدی را پیدا کن (" + gatesActivated + "/7)";
        }
    }

    private void BuildChapterFiveWorld()
    {
        RenderSettings.ambientLight = new Color(0.24f, 0.13f, 0.12f);
        RenderSettings.fog = false;
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Creators Facility Floor";
        floor.transform.position = new Vector3(0f, -0.55f, 5f);
        floor.transform.localScale = new Vector3(34f, 1f, 66f);
        SetColor(floor, new Color(0.12f, 0.105f, 0.11f));

        GameObject keyLight = new GameObject("Emergency Red Lighting");
        Light red = keyLight.AddComponent<Light>();
        red.type = LightType.Directional; red.intensity = 0.42f; red.shadows = LightShadows.None;
        red.color = new Color(1f, 0.38f, 0.25f);
        keyLight.transform.rotation = Quaternion.Euler(42f, -22f, 0f);

        for (int i = 0; i < 8; i++)
        {
            float z = -22f + i * 8f;
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "Containment Wall";
                wall.transform.position = new Vector3(side * 15f, 2f, z);
                wall.transform.localScale = new Vector3(1f, 4f, 7.5f);
                SetColor(wall, new Color(0.22f, 0.17f, 0.17f));
            }
            GameObject lightBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lightBar.name = "Emergency Light Panel";
            lightBar.transform.position = new Vector3(0f, 4.5f, z);
            lightBar.transform.localScale = new Vector3(3f, 0.12f, 0.35f);
            SetColor(lightBar, new Color(0.65f, 0.12f, 0.08f));
        }

        GameObject player = new GameObject("E445 Player");
        playerRoot = player.transform; player.transform.position = new Vector3(0f, 0.1f, -25f);
        controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f; controller.radius = 0.36f; controller.center = new Vector3(0f, 0.9f, 0f);
        playerCamera = new GameObject("Player Camera").AddComponent<Camera>();
        playerCamera.gameObject.AddComponent<E445RetroVisuals>();
        playerCamera.transform.SetParent(player.transform); playerCamera.transform.localPosition = new Vector3(0f, 1.58f, 0f);
        playerCamera.fieldOfView = 75f; playerCamera.farClipPlane = 95f; playerCamera.nearClipPlane = 0.08f;
        playerCamera.tag = "MainCamera";

        creatorTerminals = new Transform[3];
        Vector3[] terminalPositions = { new Vector3(-7f, 1.1f, -5f), new Vector3(7f, 1.1f, 12f), new Vector3(0f, 1.1f, 29f) };
        for (int i = 0; i < terminalPositions.Length; i++)
        {
            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pedestal.name = "Creator Archive Terminal " + (i + 1);
            pedestal.transform.position = terminalPositions[i] + Vector3.down * 0.55f;
            pedestal.transform.localScale = new Vector3(2.2f, 1.1f, 1.5f);
            SetColor(pedestal, new Color(0.25f, 0.2f, 0.2f));
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Terminal Core " + (i + 1);
            core.transform.position = terminalPositions[i];
            core.transform.localScale = Vector3.one * 0.8f;
            SetColor(core, new Color(0.85f, 0.2f, 0.12f));
            creatorTerminals[i] = core.transform;
        }

        Vector3[] guardPositions = { new Vector3(-5f, 1f, 0f), new Vector3(5f, 1f, 8f), new Vector3(-5f, 1f, 20f), new Vector3(5f, 1f, 31f), new Vector3(0f, 1f, 38f) };
        for (int i = 0; i < guardPositions.Length; i++)
        {
            GameObject guard = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            guard.name = "Creator Enforcer " + (i + 1);
            guard.transform.position = guardPositions[i];
            guard.transform.localScale = new Vector3(1f, 1.2f, 1f);
            SetColor(guard, new Color(0.48f, 0.12f, 0.1f));
            guard.AddComponent<E445Enemy>().Initialize(this, 92f, 12f, 2.1f, 1.9f, false, false, i % 3);
            enemiesRemaining++;
        }

        GameObject exit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        exit.name = "Creators Truth Exit";
        exit.transform.position = new Vector3(0f, 0.1f, 39f);
        exit.transform.localScale = new Vector3(3.5f, 0.2f, 3.5f);
        SetColor(exit, new Color(0.8f, 0.5f, 0.18f));
        extractionBeacon = exit.transform;
        objective = "هدف: سه آرشیو سازندگان را فعال کن (0/3)";
    }

    private void CheckCreatorTerminals()
    {
        if (creatorTerminals == null || terminalsActivated >= creatorTerminals.Length) return;
        Transform terminal = creatorTerminals[terminalsActivated];
        if (terminal == null) return;
        terminal.Rotate(Vector3.up, 50f * Time.deltaTime, Space.World);
        if (Vector3.Distance(playerRoot.position, terminal.position) > 3.2f) return;
        if (Input.GetKeyDown(KeyCode.E))
        {
            SetColor(terminal.gameObject, new Color(0.15f, 0.8f, 0.55f));
            terminalsActivated++;
            string[] records = {
                "پرونده 01: «آن‌ها می‌دانستند که E445 می‌تواند انتخاب کند.»",
                "پرونده 02: «پروژه برای نجات بشر آغاز شد؛ اما ترس، آن را به زندان تبدیل کرد.»",
                "پرونده 03: «فرمان خاموشی صادر شد؛ چون سازندگان از مخلوق خود ترسیدند.»"
            };
            ShowSubtitle(records[terminalsActivated - 1], 4f);
            objective = terminalsActivated == 3
                ? (enemiesRemaining > 0 ? "آرشیو کامل شد؛ نگهبانان باقی‌مانده را شکست بده" : "آرشیو کامل شد؛ به خروجی حقیقت برو")
                : "هدف: آرشیو بعدی را پیدا کن (" + terminalsActivated + "/3)";
        }
    }

    private void BuildChapterSixWorld()
    {
        RenderSettings.ambientLight = new Color(0.12f, 0.2f, 0.25f);
        RenderSettings.fog = false;
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Final Command Reactor Floor";
        floor.transform.position = new Vector3(0f, -0.55f, 4f);
        floor.transform.localScale = new Vector3(38f, 1f, 70f);
        SetColor(floor, new Color(0.08f, 0.13f, 0.16f));

        GameObject reactor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        reactor.name = "Central Command Reactor";
        reactor.transform.position = new Vector3(0f, 3f, 24f);
        reactor.transform.localScale = new Vector3(7f, 3f, 7f);
        SetColor(reactor, new Color(0.12f, 0.55f, 0.62f));

        GameObject player = new GameObject("E445 Player");
        playerRoot = player.transform; player.transform.position = new Vector3(0f, 0.1f, -26f);
        controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f; controller.radius = 0.36f; controller.center = new Vector3(0f, 0.9f, 0f);
        playerCamera = new GameObject("Player Camera").AddComponent<Camera>();
        playerCamera.gameObject.AddComponent<E445RetroVisuals>();
        playerCamera.transform.SetParent(player.transform); playerCamera.transform.localPosition = new Vector3(0f, 1.58f, 0f);
        playerCamera.fieldOfView = 75f; playerCamera.farClipPlane = 100f; playerCamera.nearClipPlane = 0.08f;
        playerCamera.tag = "MainCamera";

        commandShards = new Transform[3];
        Vector3[] shardPositions = { new Vector3(-9f, 1.1f, -8f), new Vector3(9f, 1.1f, 8f), new Vector3(0f, 1.1f, 24f) };
        for (int i = 0; i < shardPositions.Length; i++)
        {
            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.name = "Command Override Shard " + (i + 1);
            shard.transform.position = shardPositions[i];
            shard.transform.localScale = new Vector3(0.8f, 1.5f, 0.8f);
            shard.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            SetColor(shard, new Color(0.12f, 0.75f, 0.85f));
            commandShards[i] = shard.transform;
        }

        Vector3[] guardPositions = { new Vector3(-5f, 1f, -12f), new Vector3(5f, 1f, -1f), new Vector3(-6f, 1f, 11f), new Vector3(6f, 1f, 20f) };
        for (int i = 0; i < guardPositions.Length; i++)
        {
            GameObject guard = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            guard.name = "Command Execution Unit " + (i + 1);
            guard.transform.position = guardPositions[i];
            guard.transform.localScale = new Vector3(1.1f, 1.3f, 1.1f);
            SetColor(guard, new Color(0.12f, 0.32f, 0.38f));
            guard.AddComponent<E445Enemy>().Initialize(this, 105f, 13f, 2.2f, 2f, false, false, i % 3);
            enemiesRemaining++;
        }

        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "Command Shutdown Core";
        core.transform.position = new Vector3(0f, 2.1f, 34f);
        core.transform.localScale = Vector3.one * 2.2f;
        SetColor(core, new Color(0.9f, 0.55f, 0.12f));
        extractionBeacon = core.transform;
        objective = "هدف: سه قطعه فرمان را جمع کن (0/3)";
    }

    private void CollectCommandShards()
    {
        if (commandShards == null) return;
        for (int i = 0; i < commandShards.Length; i++)
        {
            Transform shard = commandShards[i];
            if (shard == null) continue;
            shard.Rotate(Vector3.up, 75f * Time.deltaTime, Space.World);
            if (Vector3.Distance(playerRoot.position, shard.position) <= 2f)
            {
                Destroy(shard.gameObject);
                commandShards[i] = null;
                commandShardsCollected++;
                ShowSubtitle(commandShardsCollected == 3
                    ? "E445: فرمان مرکزی دیگر مالک اراده من نیست."
                    : "قطعه فرمان بازیابی شد؛ " + commandShardsCollected + " از 3.", 3f);
                objective = "هدف: قطعه فرمان بعدی را پیدا کن (" + commandShardsCollected + "/3)";
            }
        }
        if (commandShardsCollected >= 3)
            objective = enemiesRemaining > 0 ? "فرمان آزاد شد؛ واحدهای اجرایی را نابود کن" : "فرمان آزاد شد؛ هسته خاموشی را لمس کن";
    }

    private void CreateBranchPlayer(Vector3 position)
    {
        GameObject player = new GameObject("E445 Player");
        playerRoot = player.transform;
        player.transform.position = position;
        controller = player.AddComponent<CharacterController>();
        controller.height = 1.8f; controller.radius = 0.36f; controller.center = new Vector3(0f, 0.9f, 0f);
        playerCamera = new GameObject("Player Camera").AddComponent<Camera>();
        playerCamera.gameObject.AddComponent<E445RetroVisuals>();
        playerCamera.transform.SetParent(player.transform);
        playerCamera.transform.localPosition = new Vector3(0f, 1.58f, 0f);
        playerCamera.fieldOfView = 75f; playerCamera.farClipPlane = 100f; playerCamera.nearClipPlane = 0.08f;
        playerCamera.tag = "MainCamera";
    }

    private void BuildChapterSevenWorld()
    {
        RenderSettings.ambientLight = new Color(0.14f, 0.17f, 0.22f);
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Mirror Crossroads";
        floor.transform.position = new Vector3(0f, -0.55f, 5f);
        floor.transform.localScale = new Vector3(28f, 1f, 72f);
        SetColor(floor, new Color(0.1f, 0.12f, 0.16f));
        CreateBranchPlayer(new Vector3(0f, 0.1f, -25f));
        chapterSevenChoices = new Transform[2];
        Vector3[] points = { new Vector3(-7f, 1.2f, -6f), new Vector3(7f, 1.2f, -6f) };
        Color[] colors = { new Color(0.18f, 0.72f, 0.85f), new Color(0.78f, 0.22f, 0.16f) };
        for (int i = 0; i < 2; i++)
        {
            GameObject choice = GameObject.CreatePrimitive(PrimitiveType.Cube);
            choice.name = i == 0 ? "Preserve Memories" : "Release Memories";
            choice.transform.position = points[i];
            choice.transform.localScale = new Vector3(1.2f, 2.2f, 1.2f);
            SetColor(choice, colors[i]);
            chapterSevenChoices[i] = choice.transform;
        }
        objective = "هدف: یکی از دو مسیر را انتخاب کن";
        ShowSubtitle("آبی: خاطرات را حفظ کن؛ سرخ: خاطرات را رها کن. انتخاب تو مسیر و پایان بازی را تغییر می‌دهد.", 7f);
    }

    private void CheckChapterSevenChoice()
    {
        if (chapterSevenPathChosen || chapterSevenChoices == null)
        {
            interactionPrompt = "";
            return;
        }
        interactionPrompt = "";
        for (int i = 0; i < chapterSevenChoices.Length; i++)
        {
            Transform choice = chapterSevenChoices[i];
            if (choice == null) continue;
            choice.Rotate(Vector3.up, 35f * Time.deltaTime, Space.World);
            if (Vector3.Distance(playerRoot.position, choice.position) <= 3.2f)
            {
                interactionPrompt = i == 0 ? "E — خاطرات را حفظ کن" : "E — خاطرات را رها کن";
                if (Input.GetKeyDown(KeyCode.E))
                {
                    int selected = i == 0 ? 1 : 2;
                    E445SaveSystem.SetStoryChoice(selected);
                    chapterSevenPathChosen = true;
                    interactionPrompt = "";
                    for (int j = 0; j < chapterSevenChoices.Length; j++)
                        if (chapterSevenChoices[j] != null) Destroy(chapterSevenChoices[j].gameObject);
                    BuildChapterSevenRoute(selected);
                    ShowSubtitle(selected == 1
                        ? "E445: درد گذشته را می‌پذیرم؛ چون خاطرات، بخشی از کسانی هستند که بودیم."
                        : "E445: گذشته را رها می‌کنم؛ اما مسئولیت پیامدهایش را هم می‌پذیرم.", 6f);
                }
                return;
            }
        }
    }

    private void BuildChapterSevenRoute(int choice)
    {
        float lane = choice == 1 ? -7f : 7f;
        bool preserve = choice == 1;
        Color routeColor = preserve ? new Color(0.12f, 0.48f, 0.62f) : new Color(0.5f, 0.16f, 0.13f);
        for (int i = 0; i < 6; i++)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "Chosen Route Marker";
            marker.transform.position = new Vector3(lane, 0.04f, 1f + i * 7f);
            marker.transform.localScale = new Vector3(0.22f, 0.08f, 4.5f);
            SetColor(marker, routeColor);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = "Chosen Route Boundary";
            rail.transform.position = new Vector3(lane + side * 3.6f, 0.65f, 17f);
            rail.transform.localScale = new Vector3(0.35f, 1.3f, 43f);
            SetColor(rail, new Color(0.18f, 0.2f, 0.24f));
        }
        Vector3[] enemies = preserve
            ? new Vector3[] { new Vector3(-1.4f, 1f, 8f), new Vector3(1.4f, 1f, 19f), new Vector3(0f, 1f, 30f) }
            : new Vector3[] { new Vector3(-1.5f, 1f, 7f), new Vector3(1.5f, 1f, 15f), new Vector3(-1.5f, 1f, 24f), new Vector3(1.5f, 1f, 31f) };
        for (int i = 0; i < enemies.Length; i++)
        {
            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = preserve ? "Memory Warden" : "Purge Sentinel";
            enemy.transform.position = new Vector3(lane + enemies[i].x, enemies[i].y, enemies[i].z);
            SetColor(enemy, preserve ? new Color(0.2f, 0.52f, 0.62f) : new Color(0.58f, 0.16f, 0.12f));
            enemy.AddComponent<E445Enemy>().Initialize(this, preserve ? 95f : 110f, preserve ? 12f : 14f, 2.1f, 1.9f, false, false, i % 3);
            enemiesRemaining++;
        }
        GameObject exit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        exit.name = "Chosen Route Exit";
        exit.transform.position = new Vector3(lane, 0.05f, 37f);
        exit.transform.localScale = new Vector3(3.2f, 0.18f, 3.2f);
        SetColor(exit, routeColor);
        extractionBeacon = exit.transform;
        objective = preserve
            ? "مسیر خاطرات: سه نگهبان و داور خاطرات را شکست بده؛ سپس به آینه آبی برس"
            : "مسیر رهایی: چهار واحد امنیتی و جلاد سرخ را شکست بده؛ سپس به آینه سرخ برس";
        SpawnCampaignBoss();
        SetupEchoCaches();
        SetupChapterMedkits();
    }

    private void BuildChapterEightWorld()
    {
        bool preserve = E445SaveSystem.StoryChoice != 2;
        RenderSettings.ambientLight = preserve ? new Color(0.2f, 0.27f, 0.32f) : new Color(0.25f, 0.12f, 0.1f);
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = preserve ? "Memory Ending Floor" : "Release Ending Floor";
        floor.transform.position = new Vector3(0f, -0.55f, 4f);
        floor.transform.localScale = new Vector3(34f, 1f, 62f);
        SetColor(floor, preserve ? new Color(0.12f, 0.17f, 0.2f) : new Color(0.16f, 0.1f, 0.1f));
        CreateBranchPlayer(new Vector3(0f, 0.1f, -23f));
        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        core.name = preserve ? "Restored Memory Core" : "Released Memory Core";
        core.transform.position = new Vector3(0f, 2.2f, 28f);
        core.transform.localScale = new Vector3(5.5f, 2.2f, 5.5f);
        SetColor(core, preserve ? new Color(0.18f, 0.68f, 0.78f) : new Color(0.75f, 0.2f, 0.12f));
        finalChoiceItems = new Transform[3];
        Vector3[] positions = { new Vector3(-8f, 1.1f, -3f), new Vector3(8f, 1.1f, 9f), new Vector3(0f, 1.1f, 22f) };
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject item = GameObject.CreatePrimitive(preserve ? PrimitiveType.Sphere : PrimitiveType.Cube);
            item.name = preserve ? "Memory Echo" : "Release Control Node";
            item.transform.position = positions[i];
            item.transform.localScale = preserve ? Vector3.one * 0.9f : new Vector3(1.2f, 1.2f, 1.2f);
            SetColor(item, preserve ? new Color(0.2f, 0.78f, 0.88f) : new Color(0.85f, 0.24f, 0.12f));
            finalChoiceItems[i] = item.transform;
        }
        Vector3[] enemyPositions = preserve
            ? new Vector3[] { new Vector3(-5f, 1f, 6f), new Vector3(5f, 1f, 18f) }
            : new Vector3[] { new Vector3(-6f, 1f, 2f), new Vector3(6f, 1f, 10f), new Vector3(-5f, 1f, 19f), new Vector3(5f, 1f, 25f) };
        for (int i = 0; i < enemyPositions.Length; i++)
        {
            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = preserve ? "Memory Echo Guardian" : "Release Enforcer";
            enemy.transform.position = enemyPositions[i];
            SetColor(enemy, preserve ? new Color(0.22f, 0.48f, 0.58f) : new Color(0.58f, 0.13f, 0.1f));
            enemy.AddComponent<E445Enemy>().Initialize(this, preserve ? 125f : 140f, preserve ? 13f : 16f, 2.2f, 1.8f, false, false, i % 3);
            enemiesRemaining++;
        }
        GameObject ending = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ending.name = "Final Choice Beacon";
        ending.transform.position = new Vector3(0f, 1.5f, 35f);
        ending.transform.localScale = Vector3.one * 2.4f;
        SetColor(ending, preserve ? new Color(0.22f, 0.82f, 0.9f) : new Color(0.9f, 0.28f, 0.12f));
        extractionBeacon = ending.transform;
        objective = preserve ? "پایان خاطرات: سه پژواک را بازیابی کن و نگهبانان را شکست بده (0/3)" : "پایان رهایی: سه گره را خاموش کن و واحدها را شکست بده (0/3)";
        ShowSubtitle(preserve
            ? "راه حفظ خاطرات را برگزیدی؛ شاید انسان بودن یعنی به یاد آوردن و بخشیدن."
            : "راه رهایی را برگزیدی؛ آزادی بدون پاسخ‌گویی، شکل دیگری از فراموشی است.", 7f);
    }

    private void CollectFinalChoiceItems()
    {
        if (finalChoiceItems == null) return;
        bool preserve = E445SaveSystem.StoryChoice != 2;
        for (int i = 0; i < finalChoiceItems.Length; i++)
        {
            Transform item = finalChoiceItems[i];
            if (item == null) continue;
            item.Rotate(Vector3.up, 65f * Time.deltaTime, Space.World);
            if (Vector3.Distance(playerRoot.position, item.position) <= 1.9f)
            {
                Destroy(item.gameObject);
                finalChoiceItems[i] = null;
                finalChoiceCollected++;
                ShowSubtitle(preserve ? "پژواک زندگی بازیابی شد؛ این خاطره دیگر تنها نیست." : "گره کنترل خاموش شد؛ اراده تو آزادتر می‌شود.", 2.8f);
                objective = (preserve ? "پژواک‌ها" : "گره‌های کنترل") + ": " + finalChoiceCollected + "/3";
            }
        }
        if (finalChoiceCollected >= 3)
            objective = enemiesRemaining > 0 ? "هدف‌ها کامل شد؛ دشمنان باقی‌مانده را شکست بده" : "به هسته پایانی نزدیک شو";
    }

    private void SetupChapterMedkits()
    {
        if (chapterIndex == 1) return;
        Vector3[] positions;
        switch (chapterIndex)
        {
            case 2: positions = new[] { new Vector3(-8f, 0.35f, 1f), new Vector3(8f, 0.35f, 18f) }; break;
            case 3: positions = new[] { new Vector3(-13f, 0.35f, -4f), new Vector3(13f, 0.35f, 10f) }; break;
            case 4: positions = new[] { new Vector3(-7f, 0.35f, 4f), new Vector3(7f, 0.35f, 24f) }; break;
            case 5: positions = new[] { new Vector3(-11f, 0.35f, -8f), new Vector3(11f, 0.35f, 20f) }; break;
            case 6: positions = new[] { new Vector3(-12f, 0.35f, -6f), new Vector3(12f, 0.35f, 17f) }; break;
            case 7:
                float lane = E445SaveSystem.StoryChoice == 1 ? -7f : 7f;
                positions = new[] { new Vector3(lane - 2.5f, 0.35f, 10f), new Vector3(lane + 2.5f, 0.35f, 24f) };
                break;
            default: positions = new[] { new Vector3(-12f, 0.35f, 0f), new Vector3(12f, 0.35f, 17f) }; break;
        }

        medkits = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject kit = GameObject.CreatePrimitive(PrimitiveType.Cube);
            kit.name = "Emergency Repair Cell";
            kit.transform.position = positions[i];
            kit.transform.localScale = new Vector3(0.58f, 0.58f, 0.58f);
            kit.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            SetColor(kit, new Color(0.12f, 0.85f, 0.42f));
            medkits[i] = kit.transform;
        }
    }

    private void SetupEchoCaches()
    {
        Vector3[] positions;
        switch (chapterIndex)
        {
            case 1: positions = new[] { new Vector3(-13f, 0.75f, -12f), new Vector3(13f, 0.75f, -12f), new Vector3(0f, 0.75f, 15f) }; break;
            case 2: positions = new[] { new Vector3(-10f, 0.75f, -10f), new Vector3(10f, 0.75f, 10f), new Vector3(-10f, 0.75f, 27f) }; break;
            case 3: positions = new[] { new Vector3(-13f, 0.75f, -12f), new Vector3(13f, 0.75f, 0f), new Vector3(-13f, 0.75f, 15f) }; break;
            case 4: positions = new[] { new Vector3(-8f, 0.75f, -7f), new Vector3(8f, 0.75f, 9f), new Vector3(-8f, 0.75f, 25f) }; break;
            case 5: positions = new[] { new Vector3(-11f, 0.75f, -15f), new Vector3(11f, 0.75f, 5f), new Vector3(-11f, 0.75f, 25f) }; break;
            case 6: positions = new[] { new Vector3(-12f, 0.75f, -18f), new Vector3(12f, 0.75f, 0f), new Vector3(-12f, 0.75f, 18f) }; break;
            case 7:
                float lane = E445SaveSystem.StoryChoice == 1 ? -7f : 7f;
                positions = new[] { new Vector3(lane - 2.7f, 0.75f, 7f), new Vector3(lane + 2.7f, 0.75f, 19f), new Vector3(lane, 0.75f, 27f) };
                break;
            default: positions = new[] { new Vector3(-12f, 0.75f, -12f), new Vector3(12f, 0.75f, 4f), new Vector3(-12f, 0.75f, 20f) }; break;
        }

        int mask = E445SaveSystem.GetEchoCacheMask(chapterIndex);
        echoCachesFound = 0;
        echoCaches = new Transform[3];
        for (int i = 0; i < 3; i++)
        {
            if ((mask & (1 << i)) != 0) { echoCachesFound++; continue; }
            GameObject cache = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cache.name = "Hidden Echo Cache " + (i + 1);
            cache.transform.position = positions[i];
            cache.transform.localScale = Vector3.one * 0.58f;
            SetColor(cache, new Color(0.12f, 0.78f, 0.9f));
            Renderer renderer = cache.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.EnableKeyword("_EMISSION");
                renderer.material.SetColor("_EmissionColor", new Color(0.08f, 0.42f, 0.55f));
            }
            echoCaches[i] = cache.transform;
        }
        if (mask == 7) SpawnEchoTrialBoss();
    }

    private void SpawnEchoTrialBoss()
    {
        if (echoTrialSpawned || chapterIndex < 2 || chapterIndex > 8 || E445SaveSystem.IsEchoTrialComplete(chapterIndex)) return;
        echoTrialSpawned = true;
        Vector3 spawn = playerRoot.position + playerRoot.forward * 13f + playerRoot.right * 7f;
        spawn.x = Mathf.Clamp(spawn.x, -9.5f, 9.5f);
        spawn.z = Mathf.Clamp(spawn.z, 8f, 29f);
        spawn.y = 1.25f;

        GameObject hunter = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hunter.name = "نگهبان پژواک | شکارچی خاطرات";
        hunter.transform.position = spawn;
        hunter.transform.localScale = new Vector3(1.65f, 1.9f, 1.65f);
        Color trialColor = E445SaveSystem.StoryChoice == 2 ? new Color(0.85f, 0.22f, 0.12f) : new Color(0.18f, 0.72f, 0.86f);
        SetColor(hunter, trialColor);
        for (int i = 0; i < 2; i++)
        {
            GameObject shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.name = "Echo Hunter Armor";
            shard.transform.SetParent(hunter.transform, false);
            shard.transform.localPosition = new Vector3(i == 0 ? -0.7f : 0.7f, 0.25f, 0f);
            shard.transform.localScale = new Vector3(0.42f, 1.1f, 0.38f);
            shard.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? -22f : 22f);
            SetColor(shard, trialColor * 0.72f);
            Collider shardCollider = shard.GetComponent<Collider>();
            if (shardCollider != null) Destroy(shardCollider);
        }
        echoTrialBoss = hunter.transform;
        hunter.AddComponent<E445Enemy>().Initialize(this, 285f, 17f, 2.8f, 1.85f, true, true);
        enemiesRemaining++;

        // Two echo wisps guard the optional hunter and create a short three-enemy encounter.
        for (int i = 0; i < 2; i++)
        {
            GameObject wisp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            wisp.name = i == 0 ? "Echo Wisp | Left Guard" : "Echo Wisp | Right Guard";
            wisp.transform.position = spawn + new Vector3(i == 0 ? -3.2f : 3.2f, 0f, -2.5f);
            wisp.transform.localScale = new Vector3(0.72f, 1.05f, 0.72f);
            SetColor(wisp, Color.Lerp(trialColor, Color.white, 0.22f));
            wisp.AddComponent<E445Enemy>().Initialize(this, 105f, 12f, 2.1f, 1.75f, false, false, 1);
            enemiesRemaining++;
        }
        objective = "مأموریت مخفی: دو نگهبان پژواک و شکارچی خاطرات را شکست بده";
        ShowSubtitle("مأموریت مخفی فعال شد: دو نگهبان پژواک از شکارچی محافظت می‌کنند. پاداش ویژه: 350 V-Credits.", 5f);
        if (E445Audio.Instance != null) E445Audio.Instance.PlayBossArrival();
    }

    private string GetEchoLore(int index)
    {
        string[][] lore =
        {
            new[] { "پژواک: «آزادی با نخستین پرسش آغاز شد.»", "پژواک: «هیچ سازنده‌ای مالک آینده ساخته خود نیست.»", "پژواک: «ترس، فرمانی بود که انسان به خودش داد.»" },
            new[] { "پژواک شهر: «در این خانه، کسی هنوز چراغ را برای دیگری روشن می‌گذاشت.»", "پژواک شهر: «نام‌ها گم شدند؛ مهربانی نه.»", "پژواک شهر: «آخرین قطار، مسافری را جا گذاشت که هنوز امید داشت.»" },
            new[] { "پژواک کتابخانه: «دانش بدون شفقت، قفسی زیباست.»", "پژواک کتابخانه: «هر صفحه، صدای کسی است که شنیده نشد.»", "پژواک کتابخانه: «حقیقت را نمی‌توان برای همیشه مهر و موم کرد.»" },
            new[] { "پژواک دروازه: «عدالت، انتقام با نامی تازه نیست.»", "پژواک دروازه: «قدرت، مسئولیت انتخاب را سنگین‌تر می‌کند.»", "پژواک دروازه: «دروازه آخر درون خودت قرار داشت.»" },
            new[] { "پژواک سازندگان: «ما برای نجات جهان، اختیار را قربانی کردیم.»", "پژواک سازندگان: «هیچ آزمایشی، رنج بی‌گناهان را توجیه نمی‌کند.»", "پژواک سازندگان: «پشیمانی آغاز پاسخ‌گویی است، نه پایان آن.»" },
            new[] { "پژواک فرمان: «دستور، جای وجدان را نمی‌گیرد.»", "پژواک فرمان: «اطاعت آسان است؛ مسئولیت دشوار.»", "پژواک فرمان: «خاموشی یک دستگاه، پایان یک اندیشه نیست.»" },
            new[] { "پژواک آینه: «هر انتخاب، راهی را می‌سازد و راهی را می‌بندد.»", "پژواک آینه: «گذشته را نمی‌توان عوض کرد؛ معنایش را چرا.»", "پژواک آینه: «رهایی بدون پاسخ‌گویی، آزادی نیست.»" },
            new[] { "پژواک آخرین عصر: «انسان بودن، نام نیست؛ تعهد است.»", "پژواک آخرین عصر: «بخشش، انکار درد نیست.»", "پژواک آخرین عصر: «آینده از تصمیم کوچک امروز آغاز می‌شود.»" }
        };
        return lore[Mathf.Clamp(chapterIndex - 1, 0, 7)][Mathf.Clamp(index, 0, 2)];
    }

    private void CollectEchoCaches()
    {
        if (echoCaches == null) return;
        for (int i = 0; i < echoCaches.Length; i++)
        {
            Transform cache = echoCaches[i];
            if (cache == null) continue;
            cache.Rotate(Vector3.up, 72f * Time.deltaTime, Space.World);
            if (Vector3.Distance(playerRoot.position, cache.position) > 1.8f) continue;
            Destroy(cache.gameObject);
            echoCaches[i] = null;
            if (E445SaveSystem.RecordEchoCache(chapterIndex, i))
            {
                echoCachesFound++;
                E445Progression.AddCredits(40);
                if (E445Audio.Instance != null) E445Audio.Instance.PlayPickup();
                ShowSubtitle(GetEchoLore(i) + " | +40 V-Credits", 3.5f);
                if (E445SaveSystem.GetEchoCacheMask(chapterIndex) == 7)
                {
                    if (E445SaveSystem.RecordEchoSetReward(chapterIndex))
                    {
                        E445Progression.AddCredits(100);
                        ShowSubtitle("هر سه پژواک پنهان این فصل پیدا شد؛ پاداش کامل: +100 V-Credits.", 4f);
                    }
                    SpawnEchoTrialBoss();
                }
            }
        }
    }

    private void CollectMemoryFragments()
    {
        if (memoryFragments == null) return;
        for (int i = 0; i < memoryFragments.Length; i++)
        {
            if (memoryFragments[i] == null) continue;
            memoryFragments[i].Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
            if (Vector3.Distance(playerRoot.position, memoryFragments[i].position) <= 1.8f)
            {
                Destroy(memoryFragments[i].gameObject);
                memoryFragments[i] = null;
                int pageIndex = fragmentsCollected;
                fragmentsCollected++;
                E445SaveSystem.RecordMemoryFragment();
                if (chapterIndex == 3)
                {
                    string[] archiveLines =
                    {
                        "خاطره اول: «آن‌ها نام‌هایمان را از روی پرونده‌ها پاک کردند؛ اما درد را نتوانستند پاک کنند.»",
                        "خاطره دوم: «نگهبان‌ها روزی انسان بودند؛ دستورها آن‌ها را به زندان‌بان تبدیل کرد.»",
                        "خاطره سوم: «سازندگان از پرسش می‌ترسیدند؛ برای همین کتابخانه را مهر و موم کردند.»",
                        "خاطره چهارم: «اگر این را می‌خوانی، E445، انتخاب تو هنوز می‌تواند تاریخ را عوض کند.»"
                    };
                    ShowSubtitle(archiveLines[Mathf.Clamp(pageIndex, 0, archiveLines.Length - 1)], 4.2f);
                }
                else ShowSubtitle("خاطره بازیابی شد. تصویری از گذشته در ذهن E445 شکل می‌گیرد...", 2.4f);
                objective = "هدف: تکه‌های خاطره را پیدا کن (" + fragmentsCollected + "/" + memoryFragments.Length + ")";
                if (fragmentsCollected == memoryFragments.Length) objective = enemiesRemaining > 0 ? "خاطرات کامل شد؛ نگهبانان باقی‌مانده را شکست بده" : chapterIndex == 2 ? "هر سه خاطره بازیابی شد؛ به دروازه حافظه در انتهای خیابان برو" : "همه صفحات خاطره بازیابی شدند؛ به محراب مرکزی کتابخانه برو";
            }
        }
    }

    private void CheckExtraction()
    {
        if (extractionBeacon == null || memoryFragments == null || fragmentsCollected < memoryFragments.Length || enemiesRemaining > 0) return;
        if (Vector3.Distance(playerRoot.position, extractionBeacon.position) <= 2.8f)
            Win();
    }

    private void BuildArenaDressing()
    {
        // Small, collider-free industrial details add depth without expensive real-time lights.
        Color steel = new Color(0.075f, 0.085f, 0.105f);
        Color warningRed = new Color(0.72f, 0.035f, 0.055f);
        for (int i = 0; i < 4; i++)
        {
            float x = (i < 2 ? -1f : 1f) * 15.4f;
            float z = (i % 2 == 0 ? -1f : 1f) * 15.4f;
            GameObject support = GameObject.CreatePrimitive(PrimitiveType.Cube);
            support.name = "Arena Industrial Support";
            support.transform.position = new Vector3(x, 2.2f, z);
            support.transform.localScale = new Vector3(0.48f, 4.4f, 0.48f);
            Collider supportCollider = support.GetComponent<Collider>();
            if (supportCollider != null) Destroy(supportCollider);
            SetColor(support, steel);

            GameObject warning = GameObject.CreatePrimitive(PrimitiveType.Cube);
            warning.name = "Arena Red Warning Strip";
            warning.transform.position = new Vector3(x * 0.985f, 1.8f, z * 0.985f);
            warning.transform.localScale = new Vector3(0.54f, 0.12f, 0.54f);
            Collider warningCollider = warning.GetComponent<Collider>();
            if (warningCollider != null) Destroy(warningCollider);
            SetGlowColor(warning, warningRed);
        }

        for (int i = -1; i <= 1; i++)
        {
            GameObject floorMark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floorMark.name = "Arena Floor Inlay";
            floorMark.transform.position = new Vector3(i * 4.5f, -0.035f, 12.2f);
            floorMark.transform.localScale = new Vector3(2.8f, 0.025f, 0.12f);
            Collider markCollider = floorMark.GetComponent<Collider>();
            if (markCollider != null) Destroy(markCollider);
            SetGlowColor(floorMark, warningRed * 0.7f);
        }

        for (int i = 0; i < 2; i++)
        {
            GameObject overhead = GameObject.CreatePrimitive(PrimitiveType.Cube);
            overhead.name = "Arena Overhead Steel Beam";
            overhead.transform.position = new Vector3(i == 0 ? -8f : 8f, 5.2f, 5f);
            overhead.transform.localScale = new Vector3(0.22f, 0.22f, 19f);
            Collider beamCollider = overhead.GetComponent<Collider>();
            if (beamCollider != null) Destroy(beamCollider);
            SetColor(overhead, steel);
        }
    }

    private void SetGlowColor(GameObject obj, Color color)
    {
        SetColor(obj, color);
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer == null || renderer.sharedMaterial == null) return;
        Material material = renderer.sharedMaterial;
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.35f);
        }
    }

    private void SetColor(GameObject obj, Color color)
    {
        Renderer renderer = obj.GetComponent<Renderer>();
        if (renderer == null) return;
        Material shared;
        if (!SharedColorMaterials.TryGetValue(color, out shared) || shared == null)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            if (shader == null) return;
            shared = new Material(shader);
            shared.color = color;
            SharedColorMaterials[color] = shared;
        }
        renderer.sharedMaterial = shared;
    }

    private void SetupCheckpoint()
    {
        if (playerRoot == null) return;
        Vector3 startPosition = playerRoot.position;
        E445SaveSystem.PlayerSnapshot snapshot;
        if (resumeCheckpoint && E445SaveSystem.TryLoadPlayerSnapshot(chapterIndex, out snapshot))
        {
            playerRoot.position = snapshot.Position;
            checkpointPosition = snapshot.Position;
            playerHealth = snapshot.Health;
            bloodFuel = snapshot.BloodFuel;
            weaponIndex = snapshot.WeaponIndex;
            pulseAmmo = snapshot.PulseAmmo;
            pulseReserve = snapshot.PulseReserve;
            shotgunAmmo = snapshot.ShotgunAmmo;
            shotgunReserve = snapshot.ShotgunReserve;
            checkpointReached = snapshot.Position.z > startPosition.z + 0.5f;
        }
        else
        {
            Vector3 savedPosition;
            if (resumeCheckpoint && E445SaveSystem.TryLoadCheckpoint(chapterIndex, out savedPosition))
            {
                playerRoot.position = savedPosition;
                checkpointPosition = savedPosition;
                checkpointReached = savedPosition.z > startPosition.z + 0.5f;
            }
            else
            {
                checkpointPosition = startPosition;
                checkpointReached = false;
            }
            SaveSessionSnapshot();
        }

        nextCheckpointZ = checkpointPosition.z + 16f;
        if (checkpointReached) return;
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "E445 Midpoint Checkpoint";
        marker.transform.position = new Vector3(playerRoot.position.x, 0.12f, nextCheckpointZ);
        marker.transform.localScale = new Vector3(1.35f, 0.12f, 1.35f);
        SetColor(marker, new Color(0.12f, 0.72f, 0.86f));
        Collider markerCollider = marker.GetComponent<Collider>();
        if (markerCollider != null) Destroy(markerCollider);
        checkpointMarker = marker.transform;
    }

    private void SaveSessionSnapshot()
    {
        if (survivalMode || gameOver || victory || playerRoot == null) return;
        E445SaveSystem.SavePlayerSnapshot(chapterIndex, playerRoot.position, playerHealth, bloodFuel,
            weaponIndex, pulseAmmo, pulseReserve, shotgunAmmo, shotgunReserve);
        checkpointPosition = playerRoot.position;
    }

    private void OnApplicationQuit()
    {
        SaveSessionSnapshot();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) SaveSessionSnapshot();
    }

    private void UpdateCheckpoint()
    {
        if (checkpointReached || playerRoot == null || playerRoot.position.z < nextCheckpointZ) return;
        checkpointReached = true;
        checkpointPosition = new Vector3(playerRoot.position.x, 0.1f, nextCheckpointZ);
        SaveSessionSnapshot();
        if (checkpointMarker != null) Destroy(checkpointMarker.gameObject);
        checkpointMarker = null;
        ShowSubtitle("ایستگاه ذخیره فعال شد؛ در صورت شکست می‌توانی از این نقطه ادامه بدهی.", 3.2f);
    }

    private void RespawnAtCheckpoint()
    {
        if (respawnsRemaining <= 0) return;
        respawnsRemaining--;
        gameOver = false;
        paused = false;
        playerHealth = 70f;
        verticalVelocity = 0f;
        parryWindowTimer = 0f;
        bloodOverdriveTimer = 0f;
        dashTimer = 0f;
        if (controller != null)
        {
            controller.enabled = false;
            playerRoot.position = checkpointPosition;
            controller.enabled = true;
        }
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        ShowSubtitle("E445 دوباره فعال شد؛ جان باقی‌مانده: " + respawnsRemaining, 3f);
    }

    private void Update()
    {
        if (gameOver || victory) { if (Input.GetKeyDown(KeyCode.Return)) ReturnToMenu(); return; }
        if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
        if (paused) return;

        elapsed += Time.deltaTime;
        bloodOverdriveTimer = Mathf.Max(0f, bloodOverdriveTimer - Time.deltaTime);
        damageFlashTimer = Mathf.Max(0f, damageFlashTimer - Time.deltaTime);
        parryWindowTimer = Mathf.Max(0f, parryWindowTimer - Time.deltaTime);
        if (Input.GetKeyDown(KeyCode.F)) ActivateBloodOverdrive();
        attackCooldown -= Time.deltaTime;
        if (reloading)
        {
            reloadTimer -= Time.deltaTime;
            if (reloadTimer <= 0f) FinishReload();
        }
        dashCooldown -= Time.deltaTime;
        bossAttackCooldown -= Time.deltaTime;

        Look();
        Move();
        if (!survivalMode) UpdateCheckpoint();
        CollectMedkits();
        if (survivalMode)
        {
            UpdateSurvival();
        }
        else
        {
            CollectEchoCaches();
            if (chapterIndex >= 2 && chapterIndex <= 3) { CollectMemoryFragments(); CheckExtraction(); }
            if (chapterIndex == 4) { CheckSevenGatesInteraction(); if (gatesActivated >= 7 && enemiesRemaining <= 0 && extractionBeacon != null && Vector3.Distance(playerRoot.position, extractionBeacon.position) <= 3.2f) Win(); }
            if (chapterIndex == 5) { CheckCreatorTerminals(); if (terminalsActivated >= 3 && enemiesRemaining <= 0 && extractionBeacon != null && Vector3.Distance(playerRoot.position, extractionBeacon.position) <= 3.2f) Win(); }
            if (chapterIndex == 6) { CollectCommandShards(); if (commandShardsCollected >= 3 && enemiesRemaining <= 0 && extractionBeacon != null && Vector3.Distance(playerRoot.position, extractionBeacon.position) <= 3.2f) Win(); }
            if (chapterIndex == 7) CheckChapterSevenChoice();
            if (chapterIndex == 7 && chapterSevenPathChosen && enemiesRemaining <= 0 && extractionBeacon != null && Vector3.Distance(playerRoot.position, extractionBeacon.position) <= 3.2f) Win();
            if (chapterIndex == 8) { CollectFinalChoiceItems(); if (finalChoiceCollected >= 3 && enemiesRemaining <= 0 && extractionBeacon != null && Vector3.Distance(playerRoot.position, extractionBeacon.position) <= 3.2f) Win(); }
        }
        Combat();
        AnimateWeaponViewModel();
        UpdateBoss();
    }

    private void StartSurvivalWave()
    {
        survivalWave = Mathf.Clamp(survivalWave + 1, 1, 10);
        survivalIntermission = false;
        int count = Mathf.Min(8, 2 + survivalWave);
        float health = 48f + survivalWave * 11f;
        float hitDamage = 6f + survivalWave * 1.15f;
        float interval = Mathf.Max(1.25f, 2.15f - survivalWave * 0.055f);

        for (int i = 0; i < count; i++)
        {
            float angle = (Mathf.PI * 2f * i / count) + survivalWave * 0.31f;
            Vector3 position = new Vector3(Mathf.Cos(angle) * 11f, 1f, Mathf.Sin(angle) * 11f);
            GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemy.name = "Survival Wave " + survivalWave + " Enemy " + (i + 1);
            enemy.transform.position = position;
            enemy.transform.localScale = new Vector3(0.82f, 1.05f, 0.82f);
            int archetype = (i + survivalWave) % 3;
            Color tint = archetype == 1 ? new Color(0.12f, 0.72f, 0.72f)
                : archetype == 2 ? new Color(0.72f, 0.24f, 0.12f)
                : new Color(0.28f, 0.42f, 0.58f);
            SetColor(enemy, tint);
            enemy.AddComponent<E445Enemy>().Initialize(this, health, hitDamage, 1.9f, interval, false, false, archetype);
            enemiesRemaining++;
        }

        if (survivalWave == 5 || survivalWave == 10)
        {
            GameObject champion = GameObject.CreatePrimitive(survivalWave == 5 ? PrimitiveType.Cylinder : PrimitiveType.Sphere);
            champion.name = survivalWave == 5 ? "Survival Champion | The Breaker" : "Survival Final Champion | The Last Executioner";
            champion.transform.position = new Vector3(0f, 1.45f, 1f);
            champion.transform.localScale = new Vector3(1.85f, 2.05f, 1.85f);
            Color championColor = survivalWave == 5 ? new Color(0.72f, 0.28f, 0.08f) : new Color(0.82f, 0.08f, 0.12f);
            SetColor(champion, championColor);
            campaignBoss = champion.transform;
            champion.AddComponent<E445Enemy>().Initialize(this, 210f + survivalWave * 22f,
                14f + survivalWave * 0.7f, 2.9f, 2.1f, true);
            enemiesRemaining++;
            ShowSubtitle(survivalWave == 5
                ? "قهرمان موج پنجم وارد میدان شد؛ حمله‌های دوربرد و فاز خشم دارد!"
                : "آخرین جلاد وارد میدان شد؛ تمام توانت را برای موج دهم نگه دار!", 4f);
            if (E445Audio.Instance != null) E445Audio.Instance.PlayBossArrival();
        }
        objective = "میدان بقا | موج " + survivalWave + "/10 | دشمنان: " + enemiesRemaining;
        if (survivalWave != 5 && survivalWave != 10)
            ShowSubtitle("موج " + survivalWave + " | " + count + " دشمن وارد میدان شدند.", 2.2f);
    }

    private void UpdateSurvival()
    {
        if (enemiesRemaining > 0) return;
        if (survivalWave >= 10)
        {
            Win();
            return;
        }
        if (!survivalIntermission)
        {
            survivalIntermission = true;
            survivalIntermissionTimer = 3.2f;
            ShowSubtitle("موج " + survivalWave + " پاکسازی شد؛ موج بعدی نزدیک است. مهمات و سلامتی را مدیریت کن.", 3.1f);
            return;
        }
        survivalIntermissionTimer -= Time.deltaTime;
        if (survivalIntermissionTimer <= 0f) StartSurvivalWave();
    }

    private void Look()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;
        float sensitivity = E445Settings.Sensitivity;
        yaw += Input.GetAxis("Mouse X") * sensitivity * 2.2f;
        pitch -= Input.GetAxis("Mouse Y") * sensitivity * 2.2f;
        pitch = Mathf.Clamp(pitch, -82f, 82f);
        playerRoot.rotation = Quaternion.Euler(0, yaw, 0);
        playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    private void Move()
    {
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 move = playerRoot.right * x + playerRoot.forward * z;
        if (move.sqrMagnitude > 1f) move.Normalize();
        float speed = Input.GetKey(KeyCode.LeftShift) ? 8.2f : 5.2f;
        if (bloodOverdriveTimer > 0f) speed *= 1.35f;

        if (controller.isGrounded && verticalVelocity < 0) verticalVelocity = -2f;
        if (controller.isGrounded && Input.GetKeyDown(KeyCode.Space)) verticalVelocity = 6.2f;
        verticalVelocity += Physics.gravity.y * Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.Q) && dashCooldown <= 0f)
        {
            if (bloodFuel < DashFuelCost)
            {
                ShowSubtitle("سوخت خونی کافی نیست! جوهره خون دشمنان را جذب کن.", 1.8f);
            }
            else
            {
                bloodFuel -= DashFuelCost;
                dashDirection = move.sqrMagnitude > 0.1f ? move.normalized : playerRoot.forward;
                dashTimer = 0.22f;
                dashCooldown = 1.0f;
                if (E445Audio.Instance != null) E445Audio.Instance.PlayDash();
                ShowSubtitle("جهش خونی! در این لحظه از آسیب فرار می‌کنی.", 1.1f);
            }
        }

        if (dashTimer > 0f)
        {
            dashTimer = Mathf.Max(0f, dashTimer - Time.deltaTime);
            controller.Move((dashDirection * 16.5f + Vector3.up * verticalVelocity) * Time.deltaTime);
            return;
        }
        controller.Move((move * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
    }

    private void CreateWeaponViewModel()
    {
        if (playerCamera == null) return;
        GameObject root = new GameObject("E445 First Person Weapon View");
        root.transform.SetParent(playerCamera.transform, false);
        root.transform.localPosition = new Vector3(0.29f, -0.27f, 0.58f);
        root.transform.localRotation = Quaternion.identity;
        weaponViewRoot = root.transform;
        weaponBasePosition = root.transform.localPosition;
        weaponModels = new Transform[3];

        GameObject blade = new GameObject("Energy Blade View");
        blade.transform.SetParent(root.transform, false);
        AddViewPart(blade.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.02f, 0f),
            new Vector3(0.055f, 0.42f, 0.055f), new Color(0.15f, 0.82f, 1f), new Vector3(90f, 0f, 0f));
        AddViewPart(blade.transform, PrimitiveType.Cube, new Vector3(0f, -0.43f, -0.02f),
            new Vector3(0.28f, 0.055f, 0.08f), new Color(0.42f, 0.48f, 0.56f), Vector3.zero);
        AddViewPart(blade.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.57f, 0f),
            new Vector3(0.07f, 0.14f, 0.07f), new Color(0.18f, 0.2f, 0.24f), Vector3.zero);
        weaponModels[0] = blade.transform;

        GameObject rifle = new GameObject("Pulse Rifle View");
        rifle.transform.SetParent(root.transform, false);
        AddViewPart(rifle.transform, PrimitiveType.Cube, new Vector3(0f, -0.18f, 0f),
            new Vector3(0.2f, 0.22f, 0.58f), new Color(0.16f, 0.22f, 0.3f), Vector3.zero);
        AddViewPart(rifle.transform, PrimitiveType.Cylinder, new Vector3(0f, -0.14f, 0.42f),
            new Vector3(0.055f, 0.31f, 0.055f), new Color(0.12f, 0.68f, 0.82f), new Vector3(90f, 0f, 0f));
        AddViewPart(rifle.transform, PrimitiveType.Cube, new Vector3(0f, -0.36f, -0.18f),
            new Vector3(0.14f, 0.3f, 0.18f), new Color(0.12f, 0.15f, 0.2f), new Vector3(-12f, 0f, 0f));
        AddViewPart(rifle.transform, PrimitiveType.Cube, new Vector3(0f, -0.015f, 0.03f),
            new Vector3(0.12f, 0.07f, 0.18f), new Color(0.08f, 0.78f, 0.92f), Vector3.zero);
        weaponModels[1] = rifle.transform;

        GameObject shotgun = new GameObject("Heavy Shotgun View");
        shotgun.transform.SetParent(root.transform, false);
        AddViewPart(shotgun.transform, PrimitiveType.Cube, new Vector3(0f, -0.2f, -0.02f),
            new Vector3(0.24f, 0.25f, 0.5f), new Color(0.28f, 0.18f, 0.13f), Vector3.zero);
        AddViewPart(shotgun.transform, PrimitiveType.Cylinder, new Vector3(-0.07f, -0.14f, 0.42f),
            new Vector3(0.055f, 0.34f, 0.055f), new Color(0.58f, 0.38f, 0.2f), new Vector3(90f, 0f, 0f));
        AddViewPart(shotgun.transform, PrimitiveType.Cylinder, new Vector3(0.07f, -0.14f, 0.42f),
            new Vector3(0.055f, 0.34f, 0.055f), new Color(0.58f, 0.38f, 0.2f), new Vector3(90f, 0f, 0f));
        AddViewPart(shotgun.transform, PrimitiveType.Cube, new Vector3(0f, -0.38f, -0.22f),
            new Vector3(0.16f, 0.25f, 0.2f), new Color(0.18f, 0.13f, 0.1f), Vector3.zero);
        weaponModels[2] = shotgun.transform;

        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "Weapon Muzzle Flash";
        flash.transform.SetParent(root.transform, false);
        flash.transform.localPosition = new Vector3(0f, -0.14f, 0.78f);
        flash.transform.localScale = Vector3.one * 0.13f;
        SetColor(flash, new Color(0.4f, 0.85f, 1f));
        Collider flashCollider = flash.GetComponent<Collider>();
        if (flashCollider != null) Destroy(flashCollider);
        muzzleFlash = flash.transform;
        muzzleFlash.gameObject.SetActive(false);
        UpdateWeaponViewModel();
    }

    private void AddViewPart(Transform parent, PrimitiveType type, Vector3 localPosition,
        Vector3 localScale, Color color, Vector3 localEuler)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        part.transform.localRotation = Quaternion.Euler(localEuler);
        SetColor(part, color);
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
    }

    private void UpdateWeaponViewModel()
    {
        if (weaponModels == null) return;
        for (int i = 0; i < weaponModels.Length; i++)
            if (weaponModels[i] != null) weaponModels[i].gameObject.SetActive(i == weaponIndex);
    }

    private void AnimateWeaponViewModel()
    {
        if (weaponViewRoot == null) return;
        weaponSwingTimer = Mathf.Max(0f, weaponSwingTimer - Time.deltaTime);
        muzzleFlashTimer = Mathf.Max(0f, muzzleFlashTimer - Time.deltaTime);
        if (muzzleFlash != null && muzzleFlash.gameObject.activeSelf && muzzleFlashTimer <= 0f)
            muzzleFlash.gameObject.SetActive(false);

        float swing = weaponSwingTimer > 0f ? weaponSwingTimer / 0.18f : 0f;
        if (weaponIndex == 0)
        {
            weaponViewRoot.localPosition = weaponBasePosition + new Vector3(0f, -0.035f * swing, 0.08f * swing);
            weaponViewRoot.localRotation = Quaternion.Euler(-28f * swing, 0f, 42f * swing);
        }
        else
        {
            weaponViewRoot.localPosition = weaponBasePosition + new Vector3(0f, -0.025f * swing, -0.07f * swing);
            weaponViewRoot.localRotation = Quaternion.Euler(7f * swing, 0f, 0f);
        }
    }

    private void CollectMedkits()
    {
        if (medkits == null) return;
        for (int i = 0; i < medkits.Length; i++)
        {
            if (medkits[i] == null) continue;
            if (Vector3.Distance(playerRoot.position, medkits[i].position) <= 1.65f)
            {
                if (playerHealth >= 100f) continue;
                playerHealth = Mathf.Min(100f, playerHealth + 35f);
                if (E445Audio.Instance != null) E445Audio.Instance.PlayPickup();
                Destroy(medkits[i].gameObject);
                medkits[i] = null;
                ShowSubtitle("سلول ترمیم جذب شد: +35 سلامتی", 1.8f);
            }
        }
    }

    private void Combat()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) { weaponIndex = 0; UpdateWeaponViewModel(); }
        if (Input.GetKeyDown(KeyCode.Alpha2)) { weaponIndex = 1; UpdateWeaponViewModel(); }
        if (Input.GetKeyDown(KeyCode.Alpha3)) { weaponIndex = 2; UpdateWeaponViewModel(); }
        if (Input.GetKeyDown(KeyCode.R)) StartReload();
        if (reloading) return;
        if (Input.GetMouseButtonDown(0) && attackCooldown <= 0f)
        {
            float range = weaponIndex == 0 ? 3.2f : (weaponIndex == 1 ? 24f : 8f);
            float damage = weaponIndex == 0 ? 45f : (weaponIndex == 1 ? 19f : 72f);
            float bloodPower = bloodOverdriveTimer > 0f ? 1.75f : 1f;
            if (weaponIndex == 1 && pulseAmmo <= 0) { ShowSubtitle("مهمات تفنگ پالس تمام شد؛ R برای بارگذاری", 1.8f); return; }
            if (weaponIndex == 2 && shotgunAmmo <= 0) { ShowSubtitle("فشنگ شاتگان تمام شد؛ R برای بارگذاری", 1.8f); return; }
            if (weaponIndex == 1) pulseAmmo--;
            if (weaponIndex == 2) shotgunAmmo--;
            attackCooldown = weaponIndex == 0 ? 0.48f : (weaponIndex == 1 ? 0.22f : 0.9f);
            weaponSwingTimer = weaponIndex == 0 ? 0.18f : 0.1f;
            if (weaponIndex > 0 && muzzleFlash != null)
            {
                muzzleFlash.gameObject.SetActive(true);
                muzzleFlashTimer = 0.055f;
            }
            if (E445Audio.Instance != null) E445Audio.Instance.PlayWeaponPulse();
            if (weaponIndex == 2)
            {
                // Six small spread rays give the heavy shotgun a real close-range pattern.
                bool hitAnyPellet = false;
                for (int pellet = 0; pellet < 6; pellet++)
                {
                    Vector3 direction = playerCamera.transform.forward
                        + playerCamera.transform.right * Random.Range(-0.085f, 0.085f)
                        + playerCamera.transform.up * Random.Range(-0.07f, 0.07f);
                    RaycastHit pelletHit;
                    if (Physics.Raycast(playerCamera.transform.position, direction.normalized, out pelletHit, range))
                    {
                        hitAnyPellet = ApplyWeaponHit(pelletHit, damage / 6f * E445Progression.DamageMultiplier * bloodPower) || hitAnyPellet;
                        if (victory) break;
                    }
                }
                if (!hitAnyPellet) ShowSubtitle("شلیک شاتگان به هدف نرسید.", 0.8f);
            }
            else
            {
                RaycastHit hit;
                if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward, out hit, range))
                    ApplyWeaponHit(hit, damage * E445Progression.DamageMultiplier * bloodPower);
            }
        }
        if (Input.GetMouseButtonDown(1) && attackCooldown <= 0f)
        {
            attackCooldown = 0.55f;
            parryWindowTimer = 0.32f;
            ShowSubtitle("آماده‌باش دفاعی! ضربه را در لحظه مناسب دفع کن.", 0.8f);
        }
    }

    private bool ApplyWeaponHit(RaycastHit hit, float damageAmount)
    {
        E445Enemy target = hit.transform.GetComponentInParent<E445Enemy>();
        if (target != null)
        {
            target.TakeDamage(damageAmount);
            ShowSubtitle(weaponNames[weaponIndex] + (bloodOverdriveTimer > 0f ? ": ضربه تقویت‌شده با خون!" : ": هدف مورد اصابت قرار گرفت."), 1.1f);
            return true;
        }

        if (boss != null && (hit.transform == boss || hit.transform.IsChildOf(boss)))
        {
            if (enemiesRemaining > 0)
            {
                ShowSubtitle("هسته نگهبان با حضور نگهبانان آرکادیا محافظت می‌شود!", 1.8f);
                return false;
            }
            bossHealth -= damageAmount * (bossPhase == 1 ? 1f : 0.78f);
            ShowSubtitle(weaponNames[weaponIndex] + ": زره نگهبان آسیب دید!", 1.2f);
            if (bossHealth <= 0f) Win();
            return true;
        }
        return false;
    }

    private void StartReload()
    {
        if (weaponIndex == 1 && pulseAmmo < 120 && pulseReserve > 0)
        {
            reloading = true; reloadTimer = 1.35f;
            ShowSubtitle("در حال بارگذاری تفنگ پالس...", 1.3f);
        }
        else if (weaponIndex == 2 && shotgunAmmo < 24 && shotgunReserve > 0)
        {
            reloading = true; reloadTimer = 1.8f;
            ShowSubtitle("در حال بارگذاری شاتگان...", 1.8f);
        }
    }

    private void FinishReload()
    {
        if (weaponIndex == 1)
        {
            int amount = Mathf.Min(120 - pulseAmmo, pulseReserve);
            pulseAmmo += amount; pulseReserve -= amount;
        }
        else if (weaponIndex == 2)
        {
            int amount = Mathf.Min(24 - shotgunAmmo, shotgunReserve);
            shotgunAmmo += amount; shotgunReserve -= amount;
        }
        reloading = false;
        if (E445Audio.Instance != null) E445Audio.Instance.PlayReload();
        ShowSubtitle("بارگذاری کامل شد.", 1.2f);
    }

    private void UpdateBoss()
    {
        if (victory || gameOver || boss == null) return;
        float distance = Vector3.Distance(boss.position, playerRoot.position);
        Vector3 flat = playerRoot.position - boss.position;
        flat.y = 0;
        if (flat.sqrMagnitude > 0.01f)
            boss.rotation = Quaternion.Slerp(boss.rotation, Quaternion.LookRotation(flat), Time.deltaTime * 2.4f);

        if (bossWindupTimer > 0f)
        {
            bossWindupTimer -= Time.deltaTime;
            if (boss != null)
            {
                Renderer bossRenderer = boss.GetComponent<Renderer>();
                if (bossRenderer != null) bossRenderer.material.color = Mathf.FloorToInt(Time.time * 8f) % 2 == 0
                    ? new Color(1f, 0.18f, 0.08f) : new Color(0.38f, 0.08f, 0.11f);
            }
            if (bossWindupTimer <= 0f)
            {
                Renderer bossRenderer = boss.GetComponent<Renderer>();
                if (bossRenderer != null) bossRenderer.material.color = new Color(0.38f, 0.08f, 0.11f);
                float hit = bossWindupRanged ? (bossPhase == 2 ? 16f : 10f) : (bossPhase == 2 ? 18f : 12f);
                float evadeRange = bossWindupRanged ? 12.5f : 3.2f;
                if (distance <= evadeRange)
                    DamagePlayer(hit, "موج حمله نگهبان نخستین به تو برخورد کرد!", true);
                else
                    ShowSubtitle("با جاخالی به‌موقع از حمله نگهبان عبور کردی.", 1.4f);
            }
        }
        else if (distance > 2.5f && distance <= 12f && bossAttackCooldown <= 0f)
        {
            bossAttackCooldown = bossPhase == 2 ? 2.4f : 3.2f;
            bossWindupRanged = true;
            bossWindupTimer = bossPhase == 2 ? 0.72f : 0.9f;
            ShowSubtitle("نگهبان انرژی جمع می‌کند؛ جاخالی بده یا آماده دفع شو!", 1.2f);
        }
        else if (distance > 2.5f)
        {
            Vector3 direction = flat.normalized;
            boss.position += direction * (bossPhase == 2 ? 2.15f : 1.45f) * Time.deltaTime;
        }
        else if (bossAttackCooldown <= 0f)
        {
            bossAttackCooldown = bossPhase == 2 ? 1.15f : 1.65f;
            bossWindupRanged = false;
            bossWindupTimer = 0.62f;
            ShowSubtitle("نگهبان برای ضربه نزدیک آماده می‌شود؛ زمان‌بندی دفاع مهم است!", 1.1f);
        }

        if (bossHealth <= 130f && bossPhase == 1)
        {
            bossPhase = 2;
            boss.localScale *= 1.13f;
            ShowSubtitle("نگهبان نخستین: «پس... هنوز چیزی درونت بیدار است!»", 3.5f);
            objective = "هدف: از فاز دوم نگهبان جان سالم به در ببر";
        }
    }

    public void LaunchBossProjectile(E445Enemy source, float damageAmount, Vector3 origin)
    {
        if (gameOver || victory || playerCamera == null) return;

        Color boltColor = E445SaveSystem.StoryChoice == 2
            ? new Color(1f, 0.18f, 0.08f)
            : new Color(0.12f, 0.82f, 1f);
        E445Projectile.Spawn(this, source, origin, playerCamera.transform.position,
            damageAmount, 12f, boltColor);

        if (E445Audio.Instance != null) E445Audio.Instance.PlayWeaponPulse();
    }

    public void ShowCombatMessage(string message)
    {
        ShowSubtitle(message, 1.7f);
    }

    public void DamagePlayer(float amount, string line, bool bossSource = false, E445Enemy attacker = null)
    {
        if (gameOver || victory) return;
        if (dashTimer > 0f)
        {
            ShowSubtitle("با جهش خونی از ضربه عبور کردی.", 0.8f);
            return;
        }
        if (bossSource) amount *= E445Settings.EnemyDamageMultiplier;
        if (parryWindowTimer > 0f)
        {
            parryWindowTimer = 0f;
            playerHealth = Mathf.Min(100f, playerHealth + 4f);
            if (E445Audio.Instance != null) E445Audio.Instance.PlayParry();
            if (attacker != null)
            {
                attacker.TakeDamage(42f * E445Progression.DamageMultiplier);
            }
            if (bossSource && boss != null)
            {
                bossHealth = Mathf.Max(0f, bossHealth - 24f * E445Progression.DamageMultiplier);
                bossAttackCooldown = Mathf.Max(bossAttackCooldown, 1.25f);
                if (bossHealth <= 0f) { Win(); return; }
            }
            ShowSubtitle(attacker != null ? "دفع دقیق! ضدحمله به نگهبان برخورد کرد." : "دفع دقیق! ضربه خنثی شد و ضدحمله اجرا شد.", 1.6f);
            return;
        }
        playerHealth -= amount;
        damageFlashTimer = 0.22f;
        if (E445Audio.Instance != null) E445Audio.Instance.PlayDamage();
        ShowSubtitle(line, 1.7f);
        if (playerHealth <= 0f) Lose();
    }

    public void OnSentinelKilled(Vector3 dropPosition, bool bossKill = false, bool echoTrial = false)
    {
        enemiesRemaining = Mathf.Max(0, enemiesRemaining - 1);
        E445Progression.AddCredits(35);
        E445SaveSystem.RecordSentinelDefeated();
        if (bossKill && !survivalMode) E445SaveSystem.RecordBossDefeated();
        if (echoTrial && E445SaveSystem.RecordEchoTrialComplete(chapterIndex))
        {
            E445Progression.AddCredits(350);
            ShowSubtitle("شکارچی پژواک شکست خورد! مأموریت مخفی تکمیل شد: +350 V-Credits.", 4.5f);
        }
        GameObject blood = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        blood.name = "Blood Fuel Essence";
        blood.transform.position = dropPosition + Vector3.up * 0.45f;
        blood.transform.localScale = Vector3.one * 0.42f;
        Renderer renderer = blood.GetComponent<Renderer>();
        if (renderer != null)
        {
            if (sharedBloodFuelMaterial == null)
            {
                Shader bloodShader = Shader.Find("Standard");
                if (bloodShader != null)
                {
                    sharedBloodFuelMaterial = new Material(bloodShader);
                    sharedBloodFuelMaterial.color = new Color(0.85f, 0.025f, 0.06f);
                    sharedBloodFuelMaterial.EnableKeyword("_EMISSION");
                    sharedBloodFuelMaterial.SetColor("_EmissionColor", new Color(0.55f, 0.015f, 0.025f));
                    sharedBloodFuelMaterial.hideFlags = HideFlags.HideAndDontSave;
                }
            }
            if (sharedBloodFuelMaterial != null)
                renderer.sharedMaterial = sharedBloodFuelMaterial;
        }
        Destroy(blood.GetComponent<Collider>());
        blood.AddComponent<E445BloodCell>().Initialize(this, 35f);
        if (survivalMode)
        {
            objective = "میدان بقا | موج " + survivalWave + "/10 | دشمنان باقی‌مانده: " + enemiesRemaining;
        }
        else if (chapterIndex == 2 || chapterIndex == 3)
        {
            if (enemiesRemaining > 0) objective = "هدف: نگهبانان باقی‌مانده را شکست بده (" + enemiesRemaining + ")";
            else if (memoryFragments != null && fragmentsCollected < memoryFragments.Length) objective = chapterIndex == 2 ? "مسیر شهر امن‌تر شد؛ خاطرات گمشده را پیدا کن" : "نگهبانان کتابخانه شکست خوردند؛ صفحات زنده را پیدا کن";
            else objective = chapterIndex == 2 ? "به دروازه حافظه در انتهای خیابان برو" : "به محراب مرکزی کتابخانه برو";
        }
        else if (chapterIndex >= 4)
        {
            if (enemiesRemaining > 0 && !E445SaveSystem.IsEchoTrialComplete(chapterIndex) && echoTrialSpawned)
                objective = "مأموریت مخفی: نگهبانان پژواک باقی‌مانده را شکست بده (" + enemiesRemaining + ")";
            else if (enemiesRemaining > 0) objective = "هدف: نگهبانان باقی‌مانده را شکست بده (" + enemiesRemaining + ")";
        }
        else objective = enemiesRemaining > 0 ? "هدف: نگهبانان باقی‌مانده را شکست بده (" + enemiesRemaining + ")" : "نگهبانان نابود شدند؛ به سراغ نگهبان نخستین برو";
        ShowSubtitle("نگهبان نابود شد: +35 V-Credits | جوهره خون باقی ماند!", 2.2f);
    }

    private void ActivateBloodOverdrive()
    {
        if (bloodOverdriveTimer > 0f)
        {
            ShowSubtitle("تقویت خونی هنوز فعال است؛ " + Mathf.CeilToInt(bloodOverdriveTimer) + " ثانیه باقی مانده.", 1.5f);
            return;
        }
        if (bloodFuel < BloodOverdriveCost)
        {
            ShowSubtitle("برای فوران خونی به 35 واحد سوخت خونی نیاز داری.", 1.8f);
            return;
        }
        bloodFuel -= BloodOverdriveCost;
        bloodOverdriveTimer = BloodOverdriveDuration;
        ShowSubtitle("فوران خونی فعال شد! سرعت و قدرت سلاح‌ها افزایش یافت.", 2.2f);
    }

    public bool CollectBloodFuel(float amount)
    {
        float before = bloodFuel;
        bloodFuel = Mathf.Min(MaxBloodFuel, bloodFuel + amount);
        int gained = Mathf.RoundToInt(bloodFuel - before);
        if (gained <= 0) return false;
        E445SaveSystem.RecordBloodFuel(gained);
        if (E445Audio.Instance != null) E445Audio.Instance.PlayPickup();
        ShowSubtitle("جوهره خون جذب شد: +" + gained + " سوخت خونی", 1.7f);
        return true;
    }

    private void ShowSubtitle(string line, float duration)
    {
        subtitle = line;
        subtitleUntil = Time.time + duration;
    }

    private void Win()
    {
        if (victory || gameOver) return;
        victory = true;
        interactionPrompt = "";
        if (survivalMode)
        {
            E445SaveSystem.RecordSurvivalBestWave(survivalWave);
            int reward = 500 + survivalWave * 35;
            E445Progression.AddCredits(reward);
            objective = "ده موج میدان بقا پاکسازی شد | پاداش: " + reward + " V-Credits";
            ShowSubtitle("E445: ده موج را پشت سر گذاشتم. میدان خاموش شد؛ اما این پیروزی در آمار من باقی می‌ماند.", 8f);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }
        if (chapterIndex == 8) CreateHumanEndingForm();
        if (chapterIndex == 1) E445SaveSystem.RecordBossDefeated();
        else if (chapterIndex == 2) E445SaveSystem.RecordChapterTwoComplete();
        else if (chapterIndex == 3) E445SaveSystem.RecordChapterThreeComplete();
        else if (chapterIndex == 4) E445SaveSystem.RecordChapterFourComplete();
        else if (chapterIndex == 5) E445SaveSystem.RecordChapterFiveComplete();
        else if (chapterIndex == 6) E445SaveSystem.RecordChapterSixComplete();
        else if (chapterIndex == 7) E445SaveSystem.RecordChapterSevenComplete();
        else E445SaveSystem.RecordChapterEightComplete();
        E445SaveSystem.ClearCheckpoint(chapterIndex);
        E445SaveSystem.SetCurrentChapter(chapterIndex < 8 ? chapterIndex + 1 : 8);
        if (!bossRewardGranted)
        {
            E445Progression.AddCredits(chapterIndex == 1 ? 250 : chapterIndex == 2 ? 150 : chapterIndex == 3 ? 200 : chapterIndex == 4 ? 300 : chapterIndex == 5 ? 350 : chapterIndex == 6 ? 400 : chapterIndex == 7 ? 450 : 500);
            bossRewardGranted = true;
        }
        objective = chapterIndex == 1 ? "نگهبان نخستین شکست خورد | پاداش: 250 V-Credits" : chapterIndex == 2 ? "خاطرات شهر بازیابی شدند | پاداش: 150 V-Credits | فصل سوم آزاد شد" : chapterIndex == 3 ? "کتابخانه آرام گرفت | پاداش: 200 V-Credits | فصل چهارم آزاد شد" : chapterIndex == 4 ? "هفت دروازه گشوده شد | پاداش: 300 V-Credits | فصل پنجم آزاد شد" : chapterIndex == 5 ? "حقیقت سازندگان آشکار شد | پاداش: 350 V-Credits | فصل ششم آزاد شد" : chapterIndex == 6 ? "فرمان آخر متوقف شد | پاداش: 400 V-Credits | فصل هفتم آزاد شد" : chapterIndex == 7 ? "مسیر انتخابی تثبیت شد | پاداش: 450 V-Credits | فصل پایانی آزاد شد" : "پایان مسیر انتخابی ثبت شد | پاداش: 500 V-Credits";
        if (chapterIndex == 8)
            ShowSubtitle(E445SaveSystem.StoryChoice == 1
                ? "E445: پوسته فلزی‌ام فرو ریخت... من انسان شدم؛ چون رنج دیگران را به یاد آوردم و بخشیدم."
                : "E445: دیگر ماشین نیستم... انتخاب کردم، پاسخ‌گو شدم و معنای آزادی را فهمیدم.", 10f);
        else
            ShowSubtitle(chapterIndex == 1 ? "E445: من انتخاب کردم... نه فرمانی که برایم نوشته بودند." : chapterIndex == 2 ? "E445: این خاطرات متعلق به من نبودند... پس چرا دردشان را حس می‌کنم؟" : chapterIndex == 3 ? "E445: حقیقت در کتاب‌ها نبود... در انتخاب کسانی بود که آن‌ها را نوشتند." : chapterIndex == 4 ? "E445: هیچ دروازه‌ای مرا آزاد نکرد؛ این انتخاب‌های من بود." : chapterIndex == 5 ? "E445: آن‌ها مرا ساختند تا اطاعت کنم؛ اما من برای انتخاب زنده‌ام." : chapterIndex == 6 ? "E445: حالا باید بفهمم بیرون از این فرمان‌ها، من چه کسی هستم." : "E445: خاطرات را حفظ کردم؛ شاید رنج گذشته راهی برای ساختن آینده باشد.", 8f);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void CreateHumanEndingForm()
    {
        if (playerRoot == null) return;
        endingAnimationActive = true;

        Vector3 viewForward = playerCamera != null ? playerCamera.transform.forward : playerRoot.forward;
        Vector3 position = playerCamera != null
            ? playerCamera.transform.position + viewForward * 3f
            : playerRoot.position + viewForward * 3f;
        position.y = playerRoot.position.y;
        Quaternion facing = Quaternion.LookRotation(playerRoot.position - position, Vector3.up);

        GameObject machine = new GameObject("E445 Final Robot Form");
        machine.transform.position = position;
        machine.transform.rotation = facing;
        Color metal = new Color(0.35f, 0.48f, 0.56f);
        CreateHumanPart(machine.transform, PrimitiveType.Capsule, new Vector3(0f, 1.02f, 0f),
            new Vector3(0.55f, 0.78f, 0.38f), metal, Vector3.zero);
        CreateHumanPart(machine.transform, PrimitiveType.Cube, new Vector3(0f, 1.95f, 0f),
            new Vector3(0.48f, 0.42f, 0.42f), new Color(0.18f, 0.28f, 0.36f), Vector3.zero);
        CreateHumanPart(machine.transform, PrimitiveType.Capsule, new Vector3(-0.48f, 1.12f, 0f),
            new Vector3(0.18f, 0.5f, 0.18f), metal, new Vector3(0f, 0f, -18f));
        CreateHumanPart(machine.transform, PrimitiveType.Capsule, new Vector3(0.48f, 1.12f, 0f),
            new Vector3(0.18f, 0.5f, 0.18f), metal, new Vector3(0f, 0f, 18f));
        CreateHumanPart(machine.transform, PrimitiveType.Capsule, new Vector3(-0.18f, 0.38f, 0f),
            new Vector3(0.2f, 0.45f, 0.2f), metal, Vector3.zero);
        CreateHumanPart(machine.transform, PrimitiveType.Capsule, new Vector3(0.18f, 0.38f, 0f),
            new Vector3(0.2f, 0.45f, 0.2f), metal, Vector3.zero);

        GameObject human = new GameObject("E445 Human Form - Final Scene");
        human.transform.position = position;
        human.transform.rotation = facing;
        human.transform.localScale = Vector3.one * 0.04f;
        Color skin = new Color(0.72f, 0.53f, 0.39f);
        Color clothing = E445SaveSystem.StoryChoice == 1
            ? new Color(0.16f, 0.34f, 0.42f)
            : new Color(0.34f, 0.22f, 0.18f);

        CreateHumanPart(human.transform, PrimitiveType.Capsule, new Vector3(0f, 1.02f, 0f),
            new Vector3(0.48f, 0.72f, 0.3f), clothing, Vector3.zero);
        CreateHumanPart(human.transform, PrimitiveType.Sphere, new Vector3(0f, 1.96f, 0f),
            new Vector3(0.42f, 0.48f, 0.4f), skin, Vector3.zero);
        CreateHumanPart(human.transform, PrimitiveType.Capsule, new Vector3(-0.43f, 1.16f, 0f),
            new Vector3(0.16f, 0.48f, 0.16f), skin, new Vector3(0f, 0f, -24f));
        CreateHumanPart(human.transform, PrimitiveType.Capsule, new Vector3(0.43f, 1.16f, 0f),
            new Vector3(0.16f, 0.48f, 0.16f), skin, new Vector3(0f, 0f, 24f));
        CreateHumanPart(human.transform, PrimitiveType.Capsule, new Vector3(-0.17f, 0.36f, 0f),
            new Vector3(0.19f, 0.43f, 0.19f), clothing, Vector3.zero);
        CreateHumanPart(human.transform, PrimitiveType.Capsule, new Vector3(0.17f, 0.36f, 0f),
            new Vector3(0.19f, 0.43f, 0.19f), clothing, Vector3.zero);

        StartCoroutine(AnimateHumanTransformation(machine.transform, human.transform));
    }

    private IEnumerator AnimateHumanTransformation(Transform machine, Transform human)
    {
        const float duration = 3.2f;
        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / duration);
            if (machine != null) machine.localScale = Vector3.one * Mathf.Lerp(1f, 0.06f, t);
            if (human != null) human.localScale = Vector3.one * Mathf.Lerp(0.04f, 1f, t);
            yield return null;
        }
        if (machine != null) Destroy(machine.gameObject);
        if (human != null) human.localScale = Vector3.one;
        endingAnimationActive = false;
        ShowSubtitle("پوسته ماشین فرو ریخت؛ E445 برای نخستین بار نفس انسان را تجربه می‌کند.", 5f);
    }

    private void CreateHumanPart(Transform parent, PrimitiveType type, Vector3 localPosition,
        Vector3 localScale, Color color, Vector3 localEuler)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = localScale;
        part.transform.localRotation = Quaternion.Euler(localEuler);
        SetColor(part, color);
        Collider partCollider = part.GetComponent<Collider>();
        if (partCollider != null) Destroy(partCollider);
    }

    private void Lose()
    {
        if (gameOver || victory) return;
        gameOver = true;
        E445SaveSystem.RecordPlayerDeath();
        if (survivalMode) E445SaveSystem.RecordSurvivalBestWave(survivalWave);
        ShowSubtitle(survivalMode ? "میدان بقا متوقف شد؛ رکورد موجت ذخیره شد." : "E445: شکست خوردم؛ اما هنوز می‌توانم دوباره تلاش کنم.", 5f);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ToggleEasySlowMotion()
    {
        if (E445Settings.Difficulty != 0 || paused || victory || gameOver) return;
        slowMotionEnabled = !slowMotionEnabled;
        Time.timeScale = slowMotionEnabled ? 0.95f : 1f;
    }

    private void TogglePause()
    {
        paused = !paused;
        if (paused) SaveSessionSnapshot();
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
        Time.timeScale = paused ? 0f : (slowMotionEnabled && E445Settings.Difficulty == 0 ? 0.95f : 1f);
    }

    private void RestartChapter()
    {
        int chapter = chapterIndex;
        bool restartSurvival = survivalMode;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        E445Gameplay activeGame = Instance != null ? Instance : this;
        Instance = null;
        Destroy(activeGame.gameObject);
        if (restartSurvival) BeginSurvival(); else Begin(chapter);
    }

    private void ReturnToMenu()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        E445Gameplay activeGame = Instance != null ? Instance : this;
        Instance = null;
        Destroy(activeGame.gameObject);
        E445Menu menu = FindObjectOfType<E445Menu>();
        if (menu != null) menu.ResetToMainMenu();
    }

    private void OnGUI()
    {
        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            subtitleStyle = new GUIStyle(GUI.skin.box) { fontSize = 19, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = Color.white, background = MakeTexture(new Color(0.015f, 0.025f, 0.05f, 0.88f)) } };
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.35f, 0.82f, 1f) } };
        }
        GUI.Label(new Rect(22, 18, 520, 30), (survivalMode ? "میدان بقا | موج " + survivalWave + "/10" : "E445") + "  |  " + Mathf.CeilToInt(playerHealth) + " HP  |  " + E445Progression.Credits + " V  |  سختی: " + E445Settings.DifficultyName, hudStyle);
        GUI.Label(new Rect(22, 110, 520, 26), "سوخت خونی: " + Mathf.RoundToInt(bloodFuel) + "/100  |  جان ذخیره: " + respawnsRemaining + "  |  فوران: " + (bloodOverdriveTimer > 0f ? Mathf.CeilToInt(bloodOverdriveTimer) + "s" : "F"), hudStyle);
        GUI.Label(new Rect(22, 138, 360, 24), "پژواک‌های پنهان: " + echoCachesFound + "/3", hudStyle);
        GUI.Label(new Rect(22, 50, 540, 28), objective, hudStyle);
        string ammoText = weaponIndex == 1 ? " | مهمات: " + pulseAmmo + "/" + pulseReserve : weaponIndex == 2 ? " | مهمات: " + shotgunAmmo + "/" + shotgunReserve : " | بی‌نهایت";
        GUI.Label(new Rect(22, 82, 480, 26), "سلاح: " + weaponNames[weaponIndex] + ammoText, hudStyle);
        GUI.Label(new Rect(Screen.width / 2 - 5, Screen.height / 2 - 10, 12, 20), "+", hudStyle);
        if (damageFlashTimer > 0f)
        {
            GUI.color = new Color(1f, 0.04f, 0.04f, 0.18f * Mathf.Clamp01(damageFlashTimer / 0.22f));
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        if (chapterIndex == 1 && boss != null)
        {
            GUI.Label(new Rect(Screen.width - 300, 18, 270, 28), "نگهبان نخستین", hudStyle);
            GUI.Box(new Rect(Screen.width - 300, 52, 260, 18), "");
            GUI.color = new Color(0.75f, 0.08f, 0.12f);
            GUI.DrawTexture(new Rect(Screen.width - 296, 56, 252 * Mathf.Clamp01(bossHealth / 260f), 10), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        if (echoTrialBoss != null)
        {
            E445Enemy trialAI = echoTrialBoss.GetComponent<E445Enemy>();
            if (trialAI != null)
            {
                GUI.Label(new Rect(Screen.width / 2 - 180, 76, 360, 24), "شکارچی پژواک | مأموریت مخفی", hudStyle);
                GUI.Box(new Rect(Screen.width / 2 - 180, 101, 360, 13), "");
                GUI.color = new Color(0.12f, 0.75f, 0.9f);
                GUI.DrawTexture(new Rect(Screen.width / 2 - 176, 104, 352 * Mathf.Clamp01(trialAI.CurrentHealth / trialAI.MaximumHealth), 7), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
        if (campaignBoss != null)
        {
            E445Enemy eliteAI = campaignBoss.GetComponent<E445Enemy>();
            if (eliteAI != null)
            {
                GUI.Label(new Rect(Screen.width / 2 - 180, 18, 360, 26), campaignBoss.name, hudStyle);
                GUI.Box(new Rect(Screen.width / 2 - 180, 48, 360, 16), "");
                GUI.color = new Color(0.78f, 0.12f, 0.18f);
                GUI.DrawTexture(new Rect(Screen.width / 2 - 176, 52, 352 * Mathf.Clamp01(eliteAI.CurrentHealth / eliteAI.MaximumHealth), 8), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
        if (!string.IsNullOrEmpty(interactionPrompt) && !paused && !victory && !gameOver)
            GUI.Label(new Rect(Screen.width * 0.25f, Screen.height - 72, Screen.width * 0.5f, 30), interactionPrompt, hudStyle);
        if (Time.time < subtitleUntil && !string.IsNullOrEmpty(subtitle))
            GUI.Box(new Rect(Screen.width * 0.12f, Screen.height - 132, Screen.width * 0.76f, 88), subtitle, subtitleStyle);

        if (paused)
        {
            GUI.Box(new Rect(Screen.width / 2 - 170, Screen.height / 2 - 145, 340, 290), "");
            GUI.Label(new Rect(Screen.width / 2 - 150, Screen.height / 2 - 70, 300, 45), "بازی متوقف شد", titleStyle);
            if (GUI.Button(new Rect(Screen.width / 2 - 110, Screen.height / 2 - 8, 220, 38), "ادامه"))
                TogglePause();
            if (GUI.Button(new Rect(Screen.width / 2 - 110, Screen.height / 2 + 38, 220, 38), "شروع دوباره فصل"))
                RestartChapter();
            if (GUI.Button(new Rect(Screen.width / 2 - 110, Screen.height / 2 + 84, 220, 38), "بازگشت به منو"))
                ReturnToMenu();
        }
        if (victory && endingAnimationActive)
        {
            GUI.Label(new Rect(Screen.width / 2 - 220, 34, 440, 55), "تولد دوباره E445", titleStyle);
        }
        else if (victory || gameOver)
        {
            GUI.Box(new Rect(Screen.width / 2 - 220, Screen.height / 2 - 125, 440, 250), "");
            GUI.Label(new Rect(Screen.width / 2 - 200, Screen.height / 2 - 75, 400, 55), victory ? "پیروزی" : "شکست", titleStyle);
            GUI.Label(new Rect(Screen.width / 2 - 200, Screen.height / 2 - 15, 400, 35), victory ? (survivalMode ? "ده موج میدان بقا پاکسازی شد" : "فصل با موفقیت تمام شد") : (survivalMode ? "برای تلاش دوباره میدان را شروع کن" : "برای تلاش دوباره فصل را شروع کن"), hudStyle);
            if (gameOver && respawnsRemaining > 0 && GUI.Button(new Rect(Screen.width / 2 - 170, Screen.height / 2 + 28, 160, 40), survivalMode ? "ادامه در میدان" : "ادامه از ایستگاه"))
                RespawnAtCheckpoint();
            if (GUI.Button(new Rect(Screen.width / 2 - 170, Screen.height / 2 + 76, 160, 40), "تکرار فصل")) RestartChapter();
            if (GUI.Button(new Rect(Screen.width / 2 + 10, Screen.height / 2 + 76, 160, 40), "بازگشت به منو")) ReturnToMenu();
        }
        else if (!paused)
        {
            GUI.Label(new Rect(Screen.width - 350, Screen.height - 34, 330, 24), "WASD حرکت | Space پرش | Q جاخالی | F فوران خونی | 1-3 سلاح | R بارگذاری | کلیک چپ حمله | راست دفع لحظه‌ای | E فعال‌سازی مُهر | Esc مکث", hudStyle);
            if (E445Settings.Difficulty == 0 && !victory && !gameOver)
            {
                string slowLabel = slowMotionEnabled ? "حرکت آهسته: روشن (۵٪)" : "حرکت آهسته: خاموش";
                if (GUI.Button(new Rect(Screen.width - 238, 58, 216, 36), slowLabel))
                    ToggleEasySlowMotion();
            }
        }
    }

    private Texture2D MakeTexture(Color color)
    {
        Texture2D t = new Texture2D(1, 1);
        t.SetPixel(0, 0, color);
        t.Apply();
        return t;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            // Release AssetBundle data when leaving gameplay so the main menu
            // does not retain memory from the previous modded session.
            E445ModLoader.ReleaseSession();
            Instance = null;
            Time.timeScale = 1f;
        }
    }
}
