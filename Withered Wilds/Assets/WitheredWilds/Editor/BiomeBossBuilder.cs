using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Gör färdiga prefabs av de fem biom-bossarna. Startas av PrefabBuilder.
// Alla siffror går att ändra på prefaben i Inspector efteråt.
public static class BiomeBossBuilder
{
    private static string rootFolder;

    // Namnen på alla fem, i samma ordning som i SealElement
    public static readonly string[] BossNames = { "Boss_Forest_Boar", "Boss_Coast_Angler", "Boss_Volcano_Gorilla", "Boss_Ice_Bear", "Boss_Storm_Eagle" };

    private static bool rebuildEverything = false;

    // rebuildOldBosses = true gör om alla bossar, till exempel efter en uppdatering
    public static void CreateBosses(bool rebuildOldBosses)
    {
        rebuildEverything = rebuildOldBosses;
        rootFolder = PackageFiles.FindRootFolder();
        PackageFiles.CreateFolder("Biome_Bosses/Prefabs");
        PackageFiles.CreateFolder("Biome_Bosses/Animators");

        CreateForestBoar();
        CreateCoastAngler();
        CreateVolcanoGorilla();
        CreateIceBear();
        CreateStormEagle();
    }

    // ============================================================ Skogen: vildsvinet

    private static void CreateForestBoar()
    {
        GameObject boss = StartBoss("Boss_Forest_Boar", "Boar", SealElement.Ground, 1.1f, 11.5f, "Run", 5.0f);

        if (boss == null)
        {
            return;
        }

        // Betarna: kort räckvidd, slår nerifrån och upp
        BiomeBossAttack tusks = CreateAttack("Attack_Tusks", 0f, 7f, 1.3f, 20f);
        SetMelee(tusks, boss, "Jaw", 2.1f, new float[] { 0.80f }, 0.30f);
        SetSounds(tusks, "Boar_Tusks", 0.55f, "Boar_Hit");

        // Stampet: tre rader av rötter far fram längs marken. Ställ dig mellan dem!
        BiomeBossAttack stomp = CreateAttack("Attack_Stomp", 3f, 16f, 1.6f, 18f);
        SetEffects(stomp, "Line_Roots", 1.25f, 3, 48f, 2.5f, 0f);
        SetSounds(stomp, "Boar_Stomp", 0.9f, "");

        // Rusningen: skrapar med klöven först. Kasta dig åt sidan!
        BiomeBossAttack charge = CreateAttack("Attack_Charge_Start", 9f, 60f, 1.6f, 28f);
        SetMelee(charge, boss, "Jaw", 2.4f, new float[0], 0f);
        charge.isCharge = true;
        charge.chargeSeconds = 2.8f;
        SetSounds(charge, "Boar_Charge", 0.2f, "Boar_Hit");

        // Sparken: bara om du står bakom
        BiomeBossAttack kick = CreateAttack("Attack_Kick", 0f, 7f, 0.9f, 18f);
        SetMelee(kick, boss, "BackFootL", 2.3f, new float[] { 0.68f }, 0.30f);
        kick.onlyBehind = true;
        SetSounds(kick, "Boar_Kick", 0.5f, "Boar_Hit");

        SaveBoss(boss, new BiomeBossAttack[] { tusks, stomp, charge, kick });
    }

    // ============================================================ Kusten: marulken

    private static void CreateCoastAngler()
    {
        GameObject boss = StartBoss("Boss_Coast_Angler", "Angler", SealElement.Water, 0.9f, 4.4f, "Run", 4.5f);

        if (boss == null)
        {
            return;
        }

        BiomeBossAttack bite = CreateAttack("Attack_Bite", 0f, 7f, 1.2f, 22f);
        SetMelee(bite, boss, "Jaw", 2.4f, new float[] { 0.78f }, 0.28f);
        SetSounds(bite, "Angler_Bite", 0.45f, "Angler_Hit");

        // Hoppar upp och landar på magen så att en hög våg rullar fram. Spring åt sidan!
        BiomeBossAttack bellyFlop = CreateAttack("Attack_Belly_Flop", 2f, 15f, 1.8f, 20f);
        SetMelee(bellyFlop, boss, "Chest", 2.8f, new float[] { 1.33f }, 0.20f);
        SetEffects(bellyFlop, "Water_Wall", 1.43f, 1, 0f, 3.5f, 0f);
        SetSounds(bellyFlop, "Angler_Flop", 0.65f, "");

        // Tre vattenklot efter varandra
        BiomeBossAttack waterSpit = CreateAttack("Attack_Water_Spit", 7f, 60f, 1.2f, 12f);
        SetProjectiles(waterSpit, boss, "Water_Ball", "Jaw", new float[] { 0.70f, 1.30f, 1.90f }, 1, 0f, 0f);
        SetSounds(waterSpit, "Angler_Spit", 0.55f, "");

        BiomeBossAttack tailSpin = CreateAttack("Attack_Tail_Spin", 0f, 7.5f, 1.4f, 18f);
        SetMelee(tailSpin, boss, "Tail3", 2.9f, new float[] { 0.62f }, 0.65f);
        SetSounds(tailSpin, "Angler_Tail", 0.45f, "Angler_Hit");

        SaveBoss(boss, new BiomeBossAttack[] { bite, bellyFlop, waterSpit, tailSpin });
    }

    // ============================================================ Vulkanen: gorillan

    private static void CreateVolcanoGorilla()
    {
        GameObject boss = StartBoss("Boss_Volcano_Gorilla", "Gorilla", SealElement.Fire, 1.1f, 9.9f, "Run", 4.2f);

        if (boss == null)
        {
            return;
        }

        BiomeBossAttack punch = CreateAttack("Attack_Punch", 0f, 7f, 1.1f, 22f);
        SetMelee(punch, boss, "FrontFootR", 1.9f, new float[] { 0.82f }, 0.26f);
        SetSounds(punch, "Gorilla_Punch", 0.55f, "Gorilla_Hit");

        // Båda nävarna i marken: en eldvåg som växer utåt. Det är den enda attacken i spelet som man hoppar över så här
        BiomeBossAttack groundSlam = CreateAttack("Attack_Ground_Slam", 2f, 14f, 1.7f, 22f);
        SetMelee(groundSlam, boss, "FrontFootL", 2.2f, new float[] { 1.52f }, 0.20f);
        SetWave(groundSlam, "Wave_Fire", 1.60f, 13f, 3f);
        SetSounds(groundSlam, "Gorilla_Slam", 0.9f, "");

        // Gräver upp en glödande sten och kastar den i en båge
        BiomeBossAttack rockThrow = CreateAttack("Attack_Rock_Throw", 10f, 60f, 1.3f, 20f);
        SetProjectiles(rockThrow, boss, "Lava_Rock", "FrontFootR", new float[] { 1.98f }, 1, 0f, 6f);
        SetSounds(rockThrow, "Gorilla_Throw", 0.35f, "");

        // Hoppar till platsen där du står. Lava stänker ut och ligger kvar i pölar
        BiomeBossAttack leap = CreateAttack("Attack_Leap", 8f, 24f, 1.7f, 24f);
        SetLeap(leap, 0.68f, 1.43f, 16f);
        SetMelee(leap, boss, "FrontFootL", 2.6f, new float[] { 1.34f }, 0.25f);
        SetEffects(leap, "Lava_Pool", 1.43f, 5, 360f, 4.6f, 0f);
        SetSounds(leap, "Gorilla_Leap", 0.5f, "");

        SaveBoss(boss, new BiomeBossAttack[] { punch, groundSlam, rockThrow, leap });
    }

    // ============================================================ Isen: isbjörnen

    private static void CreateIceBear()
    {
        GameObject boss = StartBoss("Boss_Ice_Bear", "IceBear", SealElement.Ice, 1.5f, 12f, "Run", 4.6f);

        if (boss == null)
        {
            return;
        }

        // Två tunga slag med tassarna
        BiomeBossAttack claws = CreateAttack("Attack_Claws", 0f, 7.5f, 1.2f, 15f);
        SetMelee(claws, boss, "Head", 3.1f, new float[] { 0.55f, 1.24f }, 0.24f);
        SetSounds(claws, "IceBear_Claws", 0.1f, "IceBear_Hit");

        // Reser sig och slår ner båda ramarna: en lång rad istaggar skjuter fram mot dig
        BiomeBossAttack iceLine = CreateAttack("Attack_Ice_Line", 4f, 45f, 1.5f, 20f);
        SetEffects(iceLine, "Line_Ice", 1.47f, 1, 0f, 3.5f, 0f);
        SetSounds(iceLine, "IceBear_Slam", 0.06f, "");

        // Vrålar så att istappar lossnar från taket. Titta efter skuggorna på golvet!
        BiomeBossAttack icicles = CreateAttack("Attack_Icicles", 5f, 60f, 1.4f, 16f);
        SetStrikes(icicles, "Icicle_Strike", 1.40f, 11, 0.20f);
        SetSounds(icicles, "IceBear_Icicles", 0.05f, "");

        // Skakar sig som en blöt hund så att istaggar flyger åt alla håll
        BiomeBossAttack shake = CreateAttack("Attack_Shake", 0f, 22f, 1.3f, 10f);
        SetProjectiles(shake, boss, "Ice_Shard", "Chest", new float[] { 1.05f, 1.40f, 1.75f }, 10, 324f, 0f);
        SetSounds(shake, "IceBear_Shake", 0.1f, "");

        // Kastar sig på magen och glider över isen. Kasta dig åt sidan!
        BiomeBossAttack slide = CreateAttack("Attack_Slide_Start", 11f, 60f, 1.6f, 26f);
        SetMelee(slide, boss, "Chest", 2.7f, new float[0], 0f);
        slide.isCharge = true;
        slide.chargeSeconds = 2.0f;
        slide.chargeClipName = "Slide";
        slide.chargeEndClipName = "Slide_End";
        SetSounds(slide, "IceBear_Slide", 0.05f, "IceBear_Hit");

        SaveBoss(boss, new BiomeBossAttack[] { claws, iceLine, icicles, shake, slide });
    }

    // ============================================================ Stormen: åskörnen

    private static void CreateStormEagle()
    {
        GameObject boss = StartBoss("Boss_Storm_Eagle", "Eagle", SealElement.Electric, 1.9f, 9f, "Fly", 4.2f);

        if (boss == null)
        {
            return;
        }

        BiomeBossAttack talons = CreateAttack("Attack_Talons", 0f, 9f, 1.2f, 20f);
        SetLeap(talons, 0.53f, 1.15f, 5f);
        SetMelee(talons, boss, "BackFootL", 2.2f, new float[] { 0.78f }, 0.35f);
        SetSounds(talons, "Eagle_Talons", 0.1f, "Eagle_Hit");

        // Två vingslag som skickar iväg blixtrande fjädrar
        BiomeBossAttack wingGust = CreateAttack("Attack_Wing_Gust", 5f, 60f, 1.4f, 10f);
        SetProjectiles(wingGust, boss, "Feather_Bolt", "Chest", new float[] { 1.03f, 1.70f }, 5, 60f, 0f);
        SetSounds(wingGust, "Eagle_Gust", 0.05f, "");

        // Flyger upp högt och dyker ner där du står. Gnistor far ut som en stjärna, så ställ dig mellan dem
        BiomeBossAttack dive = CreateAttack("Attack_Dive", 7f, 34f, 1.8f, 24f);
        SetLeap(dive, 1.55f, 2.30f, 26f);
        SetMelee(dive, boss, "BackFootL", 2.8f, new float[] { 2.12f }, 0.30f);
        SetEffects(dive, "Line_Electric", 2.30f, 6, 360f, 2.2f, 0f);
        SetSounds(dive, "Eagle_Dive", 0.04f, "");

        // Tre åskklot som följer efter dig. De går att slå sönder
        BiomeBossAttack thunderOrbs = CreateAttack("Attack_Thunder_Orbs", 4f, 60f, 1.8f, 12f);
        SetEffects(thunderOrbs, "Thunder_Orb", 1.40f, 3, 130f, 3.5f, 1.8f);
        SetSounds(thunderOrbs, "Eagle_Orbs", 0.05f, "");

        // Hänger i luften och skriker ner blixtar. Stå inte still!
        BiomeBossAttack stormCall = CreateAttack("Attack_Storm_Call", 5f, 60f, 1.6f, 18f);
        SetStrikes(stormCall, "Lightning_Strike", 1.50f, 8, 0.26f);
        SetSounds(stormCall, "Eagle_Storm", 0.05f, "");

        SaveBoss(boss, new BiomeBossAttack[] { talons, wingGust, dive, thunderOrbs, stormCall });
    }

    // ============================================================ Små metoder som fyller i en attack

    private static BiomeBossAttack CreateAttack(string clipName, float shortestRange, float longestRange, float restSeconds, float damage)
    {
        BiomeBossAttack attack = new BiomeBossAttack();
        attack.clipName = clipName;
        attack.shortestRange = shortestRange;
        attack.longestRange = longestRange;
        attack.restSeconds = restSeconds;
        attack.damage = damage;
        attack.hitTimes = new float[0];
        attack.projectileTimes = new float[0];
        return attack;
    }

    private static void SetMelee(BiomeBossAttack attack, GameObject boss, string partName, float radius, float[] times, float length)
    {
        attack.hitPart = PackageFiles.FindChild(boss.transform, partName);
        attack.hitRadius = radius;
        attack.hitTimes = times;
        attack.hitLength = length;

        if (attack.hitPart == null)
        {
            Debug.LogWarning("Hittar inte delen " + partName + " på " + boss.name);
        }
    }

    private static void SetWave(BiomeBossAttack attack, string effectName, float time, float radius, float distanceInFront)
    {
        attack.wavePrefab = EffectBuilder.LoadEffect(effectName);
        attack.waveTime = time;
        attack.waveRadius = radius;
        attack.waveDistanceInFront = distanceInFront;
    }

    // Rader i marken, vattenvägg, lavapölar eller åskklot. spreadAngle 360 = hela vägen runt
    private static void SetEffects(BiomeBossAttack attack, string effectName, float time, int amount, float spreadAngle, float distance, float height)
    {
        attack.effectPrefab = EffectBuilder.LoadEffect(effectName);
        attack.effectTime = time;
        attack.effectAmount = amount;
        attack.effectSpreadAngle = spreadAngle;
        attack.effectDistance = distance;
        attack.effectHeight = height;
    }

    private static void SetProjectiles(BiomeBossAttack attack, GameObject boss, string effectName, string partName, float[] times, int amount, float spreadAngle, float upwardSpeed)
    {
        attack.projectilePrefab = EffectBuilder.LoadEffect(effectName);
        attack.projectileStart = PackageFiles.FindChild(boss.transform, partName);
        attack.projectileTimes = times;
        attack.projectilesEachTime = amount;
        attack.spreadAngle = spreadAngle;
        attack.upwardSpeed = upwardSpeed;
    }

    private static void SetStrikes(BiomeBossAttack attack, string effectName, float time, int amount, float secondsBetween)
    {
        attack.strikePrefab = EffectBuilder.LoadEffect(effectName);
        attack.strikeTime = time;
        attack.strikeAmount = amount;
        attack.secondsBetweenStrikes = secondsBetween;
    }

    private static void SetLeap(BiomeBossAttack attack, float start, float end, float longestLeap)
    {
        attack.leapStart = start;
        attack.leapEnd = end;
        attack.longestLeap = longestLeap;
    }

    private static void SetSounds(BiomeBossAttack attack, string startSoundName, float startSoundTime, string hitSoundName)
    {
        attack.startSound = PackageFiles.FindSound(startSoundName);
        attack.startSoundTime = startSoundTime;

        if (hitSoundName != "")
        {
            attack.hitSound = PackageFiles.FindSound(hitSoundName);
        }
    }

    // ============================================================ Bygga själva bossen

    // Svarar null om bossen redan finns eller om modellen saknas
    private static GameObject StartBoss(string bossName, string soundName, SealElement element, float walkSpeed, float runSpeed, string runClipName, float comfortDistance)
    {
        string modelPath = rootFolder + "Biome_Bosses/Models/" + bossName + ".fbx";
        string prefabPath = rootFolder + "Biome_Bosses/Prefabs/" + bossName + ".prefab";

        bool isAlreadyDone = File.Exists(prefabPath) && !rebuildEverything;

        if (isAlreadyDone || !File.Exists(modelPath))
        {
            return null;
        }

        ImportRules.FixAnimatedModel(modelPath);

        GameObject boss = new GameObject(bossName);
        GameObject modelFile = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelFile, boss.transform);
        model.name = "Model";

        EffectBuilder.UseCreatureMaterial(model);

        foreach (SkinnedMeshRenderer bossRenderer in boss.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            // Annars kan bossen försvinna ur bild när den hoppar
            bossRenderer.updateWhenOffscreen = true;
        }

        Animator animator = model.GetComponent<Animator>();

        if (animator == null)
        {
            animator = model.AddComponent<Animator>();
        }

        animator.runtimeAnimatorController = CreateController(bossName, modelPath);
        animator.applyRootMotion = false;

        AddBodyCollider(boss);

        // Gör att bossen räknas som levande och inte som mark. Skriptet flyttar den, inte fysiken
        Rigidbody body = boss.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        AudioSource audioSource = boss.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 12f;
        audioSource.maxDistance = 130f;

        BiomeBoss biomeBoss = boss.AddComponent<BiomeBoss>();
        biomeBoss.animator = animator;
        biomeBoss.audioSource = audioSource;
        biomeBoss.element = element;
        biomeBoss.walkSpeed = walkSpeed;
        biomeBoss.runSpeed = runSpeed;
        biomeBoss.runClipName = runClipName;
        biomeBoss.comfortDistance = comfortDistance;
        biomeBoss.roarSounds = PackageFiles.FindSounds(soundName + "_Roar");
        biomeBoss.hurtSounds = PackageFiles.FindSounds(soundName + "_Pain");
        biomeBoss.deathSounds = PackageFiles.FindSounds(soundName + "_Defeat");

        return boss;
    }

    private static void SaveBoss(GameObject boss, BiomeBossAttack[] attacks)
    {
        boss.GetComponent<BiomeBoss>().attacks = attacks;

        PrefabUtility.SaveAsPrefabAsset(boss, rootFolder + "Biome_Bosses/Prefabs/" + boss.name + ".prefab");
        Object.DestroyImmediate(boss);
    }

    // Alla animationer i modellen blir varsin ruta. Skriptet byter mellan dem med namnet
    private static AnimatorController CreateController(string bossName, string modelPath)
    {
        string controllerPath = rootFolder + "Biome_Bosses/Animators/" + bossName + ".controller";
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
        {
            AnimationClip clip = asset as AnimationClip;

            // Unity gör egna klipp för förhandsvisning. De ska inte vara med
            if (clip == null || clip.name.StartsWith("__preview__"))
            {
                continue;
            }

            AnimatorState state = stateMachine.AddState(clip.name);
            state.motion = clip;

            if (clip.name == "Idle")
            {
                stateMachine.defaultState = state;
            }
        }

        return controller;
    }

    // En osynlig låda som spelarens vapen kan träffa
    private static void AddBodyCollider(GameObject boss)
    {
        Renderer[] renderers = boss.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }

        BoxCollider box = boss.AddComponent<BoxCollider>();
        box.center = bounds.center;

        // Åskörnens vingar är utfällda i modellen, så lådan får inte bli för bred
        float width = Mathf.Min(bounds.size.x * 0.7f, 2.6f);
        box.size = new Vector3(width, bounds.size.y * 0.85f, bounds.size.z * 0.70f);
    }
}
