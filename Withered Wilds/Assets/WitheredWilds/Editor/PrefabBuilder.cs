using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

// Gör färdiga prefabs av djuren, vapnen, elden, bossen och arenan.
// Välj i menyn: Withered Wilds > 1. Create Prefabs
// En prefab som redan finns ändras inte, så att dina egna ändringar är kvar.
// Undantaget är djur från en äldre version, som får de nya modellerna och den andra attacken.
public static class PrefabBuilder
{
    private static string rootFolder;

    // Är prefabs gjorda med en äldre version av paketet? Då uppdateras de
    private static bool prefabsAreOld = false;

    [MenuItem("Withered Wilds/1. Create Prefabs", false, 1)]
    public static void CreatePrefabsFromMenu()
    {
        if (CreatePrefabs())
        {
            EditorUtility.DisplayDialog("Withered Wilds", "Klart! Dina prefabs ligger i mapparna som heter Prefabs, till exempel Animals/Prefabs.", "OK");
        }
    }

    // Svarar false om mappen inte hittas
    public static bool CreatePrefabs()
    {
        rootFolder = PackageFiles.FindRootFolder();

        if (rootFolder == "")
        {
            EditorUtility.DisplayDialog("Withered Wilds", "Hittar inte mappen WitheredWilds. Lägg hela mappen i Assets och byt inte namn på den.", "OK");
            return false;
        }

        prefabsAreOld = PackageFiles.PrefabsAreOld();

        try
        {
            ShowProgress("Bilderna", 0.02f);
            ImportRules.FixSprites(rootFolder);

            ShowProgress("Elden", 0.05f);
            CreateFirePrefabs();

            ShowProgress("Effekterna", 0.12f);
            EffectBuilder.CreateEffects(prefabsAreOld);

            ShowProgress("Djuren", 0.2f);
            CreateAnimalPrefabs();

            ShowProgress("Biom-bossarna", 0.42f);
            BiomeBossBuilder.CreateBosses(prefabsAreOld);

            ShowProgress("Vapnen", 0.5f);
            CreateWeaponPrefabs();

            ShowProgress("Bossen och arenan", 0.8f);
            CreateBossPrefabs();
            CreateArenaPrefab();
            CreateAuroraPrefab();

            PackageFiles.SavePrefabVersion();
            AssetDatabase.SaveAssets();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        return true;
    }

    private static void ShowProgress(string text, float progress)
    {
        EditorUtility.DisplayProgressBar("Withered Wilds", text, progress);
    }

    // ============================================================ Djuren

    private static void CreateAnimalPrefabs()
    {
        PackageFiles.CreateFolder("Animals/Prefabs");
        PackageFiles.CreateFolder("Animals/Animators");

        // Modellens namn, ljudens namn, fart när djuret går och fart när det springer
        CreateAnimal("Normal_Sheep", "Sheep", 0.60f, 4.10f);
        CreateAnimal("Normal_Chicken", "Chicken", 0.55f, 2.20f);
        CreateAnimal("Normal_Bear", "Bear", 0.70f, 4.80f);
        CreateAnimal("Fire_Fox", "Fox", 0.50f, 4.10f);
        CreateAnimal("Fire_Lion", "Lion", 0.60f, 4.75f);
        CreateAnimal("Water_Turtle", "Turtle", 0.39f, 1.70f);
        CreateAnimal("Water_Turtle_Pearl", "Turtle", 0.39f, 1.70f);
        CreateAnimal("Ice_Mammoth", "Mammoth", 0.85f, 3.10f);
        CreateAnimal("Electric_StormGoat", "Goat", 0.75f, 5.30f);
        CreateAnimal("Earth_Moose", "Moose", 1.05f, 4.50f);
        CreateAnimal("Earth_Hedgehog", "Hedgehog", 0.40f, 1.25f);
        CreateAnimal("Poison_Hyena", "Hyena", 0.71f, 6.70f);
        CreateAnimal("Poison_Snake", "Snake", 0.82f, 2.40f);

        // Prototyper
        CreateAnimal("Ice_Penguin", "Penguin", 0.66f, 3.40f);
        CreateAnimal("Water_Otter", "Otter", 0.61f, 3.80f);
        CreateAnimal("Electric_Hare", "Hare", 0.97f, 4.10f);

        // Åskvargarna: flocken och den större alfan som leder dem
        CreateAnimal("Electric_Wolf", "Pack_Wolf", 0.72f, 4.74f);
        CreateAnimal("Electric_Wolf_Alpha", "Alpha_Wolf", 1.10f, 7.19f);
        CreateWolfPack();
    }

    // En färdig flock att dra ut i scenen: en alfa och fyra vargar som följer efter
    private static void CreateWolfPack()
    {
        string prefabPath = rootFolder + "Animals/Prefabs/Wolf_Pack.prefab";
        GameObject alphaPrefab = PackageFiles.LoadPrefab("Animals/Prefabs/Electric_Wolf_Alpha.prefab");
        GameObject wolfPrefab = PackageFiles.LoadPrefab("Animals/Prefabs/Electric_Wolf.prefab");

        if (File.Exists(prefabPath) || alphaPrefab == null || wolfPrefab == null)
        {
            return;
        }

        GameObject pack = new GameObject("Wolf_Pack");

        GameObject alpha = (GameObject)PrefabUtility.InstantiatePrefab(alphaPrefab, pack.transform);
        alpha.AddComponent<AnimalWander>().homeRadius = 22f;

        // Var de fyra vargarna går, räknat från alfan
        Vector3[] places =
        {
            new Vector3(-2.5f, 0f, -2.5f),
            new Vector3(2.5f, 0f, -3f),
            new Vector3(-4.5f, 0f, -5.5f),
            new Vector3(4.2f, 0f, -6f)
        };

        WolfPackMember[] members = new WolfPackMember[places.Length];

        for (int wolfNumber = 0; wolfNumber < places.Length; wolfNumber++)
        {
            GameObject wolf = (GameObject)PrefabUtility.InstantiatePrefab(wolfPrefab, pack.transform);
            wolf.name = "Electric_Wolf_" + (wolfNumber + 1);
            wolf.transform.localPosition = places[wolfNumber];

            // Används bara om alfan dör
            AnimalWander animalWander = wolf.AddComponent<AnimalWander>();
            animalWander.enabled = false;

            WolfPackMember member = wolf.AddComponent<WolfPackMember>();
            member.alpha = alpha.GetComponent<AnimalAnimation>();
            member.placeInPack = places[wolfNumber];
            members[wolfNumber] = member;
        }

        alpha.AddComponent<WolfPackAlpha>().packMembers = members;

        SavePrefab(pack, prefabPath);
    }

    // Har djuret redan den nya modellen och den andra attacken?
    private static bool IsNewestVersion(string prefabPath)
    {
        GameObject oldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        if (oldPrefab == null)
        {
            return false;
        }

        Animator animator = oldPrefab.GetComponentInChildren<Animator>();

        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return false;
        }

        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip != null && clip.name == "Attack_2")
            {
                return true;
            }
        }

        return false;
    }

    // Är prefaben gjord med den gemensamma färgkartan? Annars är den från en äldre version och görs om
    private static bool UsesNewColors(string prefabPath)
    {
        GameObject oldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        if (oldPrefab == null)
        {
            return false;
        }

        Renderer firstRenderer = oldPrefab.GetComponentInChildren<Renderer>(true);

        if (firstRenderer == null || firstRenderer.sharedMaterial == null)
        {
            return false;
        }

        return firstRenderer.sharedMaterial.name == "Creature";
    }

    // Byter bara ut effekten till den andra attacken. Resten av prefaben lämnas som du har gjort den
    private static void UpdateAttackTwoEffect(string prefabPath)
    {
        GameObject animal = PrefabUtility.LoadPrefabContents(prefabPath);
        AnimalAnimation animalAnimation = animal.GetComponent<AnimalAnimation>();
        AnimalAttackEffect oldEffect = animal.GetComponent<AnimalAttackEffect>();

        if (oldEffect != null)
        {
            Object.DestroyImmediate(oldEffect);
        }

        if (animalAnimation != null)
        {
            animalAnimation.attackTwoEffect = null;
            AddAttackTwoEffect(animal, animalAnimation);
        }

        PrefabUtility.SaveAsPrefabAsset(animal, prefabPath);
        PrefabUtility.UnloadPrefabContents(animal);
    }

    // Det som skapas vid den andra attacken. Alla djur har inte något sådant.
    // Fåret, kycklingen, björnen och hyenan använder bara kroppen
    private static void AddAttackTwoEffect(GameObject animal, AnimalAnimation animalAnimation)
    {
        // Effektens namn, sekunder in i animationen, kroppsdel (tom = ur marken), meter framför, antal, spridning, storlek
        switch (animal.name)
        {
            case "Fire_Fox":
                AddEffect(animal, animalAnimation, "Fire_Trail", 0.45f, "", 0.8f, 1, 0f, 1f);
                break;

            case "Fire_Lion":
                AddEffect(animal, animalAnimation, "Fire_Ball", 0.90f, "Head", 0.9f, 3, 24f, 0.8f);
                break;

            case "Water_Turtle":
            case "Water_Turtle_Pearl":
                AddEffect(animal, animalAnimation, "Water_Ball", 0.87f, "Head", 0.6f, 3, 18f, 0.7f);
                break;

            case "Electric_StormGoat":
                AddEffect(animal, animalAnimation, "Lightning_Strike", 0.05f, "", 5f, 1, 0f, 1f);
                break;

            case "Earth_Moose":
                AddEffect(animal, animalAnimation, "Small_Line_Roots", 0.95f, "", 1.5f, 1, 0f, 1f);
                break;

            case "Earth_Hedgehog":
                AddEffect(animal, animalAnimation, "Quill", 0.75f, "Chest", 0.3f, 7, 130f, 1f);
                break;

            case "Poison_Snake":
                AddEffect(animal, animalAnimation, "Poison_Ball", 0.75f, "Head", 0.4f, 1, 0f, 0.6f);
                break;

            case "Ice_Mammoth":
                AddEffect(animal, animalAnimation, "Small_Line_Ice", 1.15f, "", 2.2f, 3, 56f, 1f);
                break;

            case "Ice_Penguin":
                AddEffect(animal, animalAnimation, "Snow_Ball", 0.45f, "Head", 0.4f, 3, 26f, 0.7f);
                break;

            case "Water_Otter":
                AddEffect(animal, animalAnimation, "Water_Ball", 0.87f, "Head", 0.4f, 2, 10f, 0.5f);
                break;

            case "Electric_Wolf":
                AddEffect(animal, animalAnimation, "Small_Line_Electric", 0.77f, "", 1.4f, 1, 0f, 1f);
                break;

            case "Electric_Wolf_Alpha":
                AddEffect(animal, animalAnimation, "Small_Line_Electric", 0.87f, "", 2.0f, 3, 60f, 1f);
                break;

            case "Electric_Hare":
                AddEffect(animal, animalAnimation, "Small_Line_Electric", 0.95f, "", 0.7f, 1, 0f, 1f);
                break;
        }
    }

    private static void AddEffect(GameObject animal, AnimalAnimation animalAnimation, string effectName, float delay, string partName, float distanceInFront, int amount, float spreadAngle, float effectSize)
    {
        AnimalAttackEffect attackEffect = animal.AddComponent<AnimalAttackEffect>();
        attackEffect.effectPrefab = EffectBuilder.LoadEffect(effectName);
        attackEffect.delay = delay;
        attackEffect.distanceInFront = distanceInFront;
        attackEffect.amount = amount;
        attackEffect.spreadAngle = spreadAngle;
        attackEffect.effectSize = effectSize;

        if (partName != "")
        {
            attackEffect.startPart = PackageFiles.FindChild(animal.transform, partName);
        }

        animalAnimation.attackTwoEffect = attackEffect;
    }

    private static void CreateAnimal(string animalName, string soundName, float walkSpeed, float runSpeed)
    {
        string modelPath = rootFolder + "Animals/Models/" + animalName + ".fbx";
        string prefabPath = rootFolder + "Animals/Prefabs/" + animalName + ".prefab";

        if (!File.Exists(modelPath))
        {
            return;
        }

        if (IsNewestVersion(prefabPath))
        {
            if (prefabsAreOld)
            {
                UpdateAttackTwoEffect(prefabPath);
            }

            return;
        }

        ImportRules.FixAnimatedModel(modelPath);

        AnimatorController controller = CreateAnimalController(animalName, modelPath, walkSpeed, runSpeed);

        // Skripten ligger ytterst och modellen är ett barn, så att framåt alltid är blå pil
        GameObject animal = new GameObject(animalName);
        GameObject model = AddModel(modelPath, animal.transform);
        Animator animator = SetUpAnimator(model, controller);

        // Alla djur delar på ett enda material. Det gör spelet snabbare
        EffectBuilder.UseCreatureMaterial(model);

        AddBoxAroundModel(animal);

        // Koden flyttar djuret, inte fysiken. Behövs också för att vapnen ska märka att de träffar
        Rigidbody body = animal.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        AudioSource audioSource = AddAudioSource(animal, 3f, 45f);
        audioSource.volume = 0.9f;

        AnimalSounds animalSounds = animal.AddComponent<AnimalSounds>();
        animalSounds.callSounds = PackageFiles.FindSounds(soundName + "_Call");
        animalSounds.attackSounds = PackageFiles.FindSounds(soundName + "_Attack");
        animalSounds.attackTwoSounds = PackageFiles.FindSounds(soundName + "_Second_Attack");
        animalSounds.hurtSounds = PackageFiles.FindSounds(soundName + "_Hurt");
        animalSounds.deathSounds = PackageFiles.FindSounds(soundName + "_Death");
        animalSounds.howlSounds = PackageFiles.FindSounds(soundName + "_Howl");

        AnimalAnimation animalAnimation = animal.AddComponent<AnimalAnimation>();
        animalAnimation.animator = animator;
        animalAnimation.animalSounds = animalSounds;
        animalAnimation.walkSpeed = walkSpeed;
        animalAnimation.runSpeed = runSpeed;

        AddAttackTwoEffect(animal, animalAnimation);

        SavePrefab(animal, prefabPath);
    }

    private static AnimatorController CreateAnimalController(string animalName, string modelPath, float walkSpeed, float runSpeed)
    {
        string controllerPath = rootFolder + "Animals/Animators/" + animalName + ".controller";
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("AttackTwo", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("DeathNumber", AnimatorControllerParameterType.Int);

        // StepRate måste börja på 1, annars står stegen stilla
        AnimatorControllerParameter stepRate = new AnimatorControllerParameter();
        stepRate.name = "StepRate";
        stepRate.type = AnimatorControllerParameterType.Float;
        stepRate.defaultFloat = 1f;
        controller.AddParameter(stepRate);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

        AnimatorState idle = AddState(stateMachine, modelPath, "Idle");
        AnimatorState walk = AddState(stateMachine, modelPath, "Walk");
        AnimatorState run = AddState(stateMachine, modelPath, "Run");
        AnimatorState attack = AddState(stateMachine, modelPath, "Attack");
        AnimatorState attackTwo = AddState(stateMachine, modelPath, "Attack_2");
        AnimatorState hit = AddState(stateMachine, modelPath, "Hit");

        stateMachine.defaultState = idle;

        walk.speedParameterActive = true;
        walk.speedParameter = "StepRate";
        run.speedParameterActive = true;
        run.speedParameter = "StepRate";

        float walkLimit = walkSpeed * 0.25f;
        float runLimit = (walkSpeed + runSpeed) / 2f;

        AddSpeedTransition(idle, walk, AnimatorConditionMode.Greater, walkLimit);
        AddSpeedTransition(walk, idle, AnimatorConditionMode.Less, walkLimit * 0.8f);
        AddSpeedTransition(walk, run, AnimatorConditionMode.Greater, runLimit);
        AddSpeedTransition(run, walk, AnimatorConditionMode.Less, runLimit * 0.9f);

        AddTriggerTransition(stateMachine, attack, "Attack");
        AddTriggerTransition(stateMachine, attackTwo, "AttackTwo");
        AddTriggerTransition(stateMachine, hit, "Hit");

        AddReturnTransition(attack, idle);
        AddReturnTransition(attackTwo, idle);
        AddReturnTransition(hit, idle);

        // Samma ordning som i AnimalDeath
        string[] deathNames = { "Die_Hammer", "Die_Sword", "Die_Spear", "Die_Arrow", "Die_Effect" };

        for (int deathNumber = 0; deathNumber < deathNames.Length; deathNumber++)
        {
            AnimatorState death = AddState(stateMachine, modelPath, deathNames[deathNumber]);
            AnimatorStateTransition transition = AddTriggerTransition(stateMachine, death, "Die");

            transition.AddCondition(AnimatorConditionMode.Equals, deathNumber, "DeathNumber");
        }

        // Bara vargarna kan yla
        if (PackageFiles.FindClip(modelPath, "Howl") != null)
        {
            controller.AddParameter("Howl", AnimatorControllerParameterType.Trigger);

            AnimatorState howl = AddState(stateMachine, modelPath, "Howl");
            AddTriggerTransition(stateMachine, howl, "Howl");
            AddReturnTransition(howl, idle);
        }

        // Bara igelkotten kan rulla. Starta med animator.SetBool("IsRolling", true)
        AnimationClip rollClip = PackageFiles.FindClip(modelPath, "Roll");

        if (rollClip != null)
        {
            AddRolling(controller, stateMachine, modelPath, new AnimatorState[] { idle, walk, run });
        }

        return controller;
    }

    private static void AddRolling(AnimatorController controller, AnimatorStateMachine stateMachine, string modelPath, AnimatorState[] startStates)
    {
        controller.AddParameter("IsRolling", AnimatorControllerParameterType.Bool);

        AnimatorState roll = AddState(stateMachine, modelPath, "Roll");

        foreach (AnimatorState startState in startStates)
        {
            AnimatorStateTransition startRolling = startState.AddTransition(roll);
            startRolling.hasExitTime = false;
            startRolling.duration = 0.15f;
            startRolling.AddCondition(AnimatorConditionMode.If, 0f, "IsRolling");
        }

        AnimatorStateTransition stopRolling = roll.AddTransition(startStates[0]);
        stopRolling.hasExitTime = false;
        stopRolling.duration = 0.2f;
        stopRolling.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRolling");
    }

    // ============================================================ Hjälpmetoder för animationer

    private static AnimatorState AddState(AnimatorStateMachine stateMachine, string modelPath, string clipName)
    {
        AnimatorState state = stateMachine.AddState(clipName);
        state.motion = PackageFiles.FindClip(modelPath, clipName);

        if (state.motion == null)
        {
            Debug.LogWarning("Hittar inte animationen " + clipName + " i " + modelPath);
        }

        return state;
    }

    private static void AddSpeedTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float speedLimit)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0.2f;
        transition.AddCondition(mode, speedLimit, "Speed");
    }

    // En pil från Any State som följs när en trigger anropas
    private static AnimatorStateTransition AddTriggerTransition(AnimatorStateMachine stateMachine, AnimatorState to, string triggerName)
    {
        AnimatorStateTransition transition = stateMachine.AddAnyStateTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0.12f;
        transition.canTransitionToSelf = false;
        transition.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
        return transition;
    }

    // Går tillbaka av sig själv när klippet nästan är slut
    private static void AddReturnTransition(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = true;
        transition.exitTime = 0.92f;
        transition.duration = 0.15f;
    }

    private static Animator SetUpAnimator(GameObject model, AnimatorController controller)
    {
        Animator animator = model.GetComponent<Animator>();

        if (animator == null)
        {
            animator = model.AddComponent<Animator>();
        }

        animator.runtimeAnimatorController = controller;

        // Koden flyttar djuret, inte animationen
        animator.applyRootMotion = false;
        return animator;
    }

    // ============================================================ Hjälpmetoder för prefabs

    private static GameObject AddModel(string modelPath, Transform parent)
    {
        GameObject modelFile = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelFile, parent);
        model.name = "Model";
        return model;
    }

    // Lägger en osynlig låda runt modellen, så att den går att träffa
    private static void AddBoxAroundModel(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            return;
        }

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer renderer in renderers)
        {
            bounds.Encapsulate(renderer.bounds);
        }

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = bounds.center;

        // Lite smalare än modellen, eftersom horn och svans sticker ut
        box.size = new Vector3(bounds.size.x * 0.75f, bounds.size.y * 0.92f, bounds.size.z * 0.80f);
    }

    private static AudioSource AddAudioSource(GameObject target, float closestDistance, float farthestDistance)
    {
        AudioSource audioSource = target.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        // 1 betyder att ljudet kommer från platsen där djuret står
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = closestDistance;
        audioSource.maxDistance = farthestDistance;
        return audioSource;
    }

    private static void SavePrefab(GameObject finishedObject, string prefabPath)
    {
        PrefabUtility.SaveAsPrefabAsset(finishedObject, prefabPath);
        Object.DestroyImmediate(finishedObject);
    }

    // ============================================================ Elden

    private static void CreateFirePrefabs()
    {
        PackageFiles.CreateFolder("Fire/Prefabs");
        PackageFiles.CreateFolder("Fire/Materials");

        Material fireMaterial = CreateTextureMaterial("Fire/Materials/Fire.mat", "WitheredWilds/Fire", "Fire/Fire_Flipbook.png");
        CreateTextureMaterial("Fire/Materials/Fire_Line.mat", "WitheredWilds/Fire", "Fire/Fire_Line.png");

        string firePath = rootFolder + "Fire/Prefabs/Fire.prefab";

        if (!File.Exists(firePath))
        {
            GameObject fire = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fire.name = "Fire";
            Object.DestroyImmediate(fire.GetComponent<Collider>());

            MeshRenderer fireRenderer = fire.GetComponent<MeshRenderer>();
            fireRenderer.sharedMaterial = fireMaterial;
            fireRenderer.shadowCastingMode = ShadowCastingMode.Off;

            fire.AddComponent<FireAnimation>();

            SavePrefab(fire, firePath);
        }

        // Modell, eldens storlek, de små eldarnas storlek, djup, hur mycket den främre elden syns
        CreateBurningPrefab("Campfire", 1.75f, 0.33f, 0.17f, 0.42f, 1.0f, 9f);
        CreateBurningPrefab("Torch", 0.68f, 0.62f, 0.075f, 0.75f, 0.75f, 6f);
    }

    private static void CreateBurningPrefab(string modelName, float fireSize, float smallFireSize, float fireDepth, float frontOpacity, float lightHeight, float lightRange)
    {
        string prefabPath = rootFolder + "Fire/Prefabs/" + modelName + ".prefab";

        if (UsesNewColors(prefabPath))
        {
            return;
        }

        GameObject burningObject = new GameObject(modelName);
        GameObject model = AddModel(rootFolder + "Fire/Models/" + modelName + ".fbx", burningObject.transform);
        EffectBuilder.UseCreatureMaterial(model);

        AddFireSpawner(burningObject, fireSize, smallFireSize, fireDepth, frontOpacity);

        GameObject lightObject = new GameObject("Fire_Light");
        lightObject.transform.SetParent(burningObject.transform, false);
        lightObject.transform.localPosition = new Vector3(0f, lightHeight, 0f);

        Light fireLight = lightObject.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1f, 0.62f, 0.28f);
        fireLight.range = lightRange;
        fireLight.intensity = ProjectUsesUrp() ? 12f : 1.6f;

        SavePrefab(burningObject, prefabPath);
    }

    public static void AddFireSpawner(GameObject target, float fireSize, float smallFireSize, float fireDepth, float frontOpacity)
    {
        FireSpawner fireSpawner = target.AddComponent<FireSpawner>();
        fireSpawner.firePrefab = PackageFiles.LoadPrefab("Fire/Prefabs/Fire.prefab");
        fireSpawner.fireSize = fireSize;
        fireSpawner.smallFireSize = smallFireSize;
        fireSpawner.fireDepth = fireDepth;
        fireSpawner.frontFireOpacity = frontOpacity;
    }

    private static bool ProjectUsesUrp()
    {
        return GraphicsSettings.currentRenderPipeline != null;
    }

    private static Material CreateTextureMaterial(string materialFile, string shaderName, string textureFile)
    {
        string path = rootFolder + materialFile;
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material != null)
        {
            return material;
        }

        material = new Material(Shader.Find(shaderName));
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + textureFile);

        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // ============================================================ Vapnen

    private static void CreateWeaponPrefabs()
    {
        PackageFiles.CreateFolder("Weapons/Prefabs");
        PackageFiles.CreateFolder("Weapons/Animators");

        string[] elementNames = { "Ground", "Water", "Fire", "Ice", "Electric", "Poison" };
        string[] weaponNames = { "Sword", "Spear", "Hammer", "Bow", "Bow_Animated", "Arrow" };

        foreach (string elementName in elementNames)
        {
            foreach (string weaponName in weaponNames)
            {
                CreateWeapon(weaponName, elementName);
            }
        }
    }

    private static void CreateWeapon(string weaponName, string elementName)
    {
        string fullName = weaponName + "_" + elementName;
        string modelPath = rootFolder + "Weapons/" + elementName + "/" + fullName + ".fbx";
        string prefabPath = rootFolder + "Weapons/Prefabs/" + fullName + ".prefab";

        if (UsesNewColors(prefabPath) || !File.Exists(modelPath))
        {
            return;
        }

        ImportRules.FixAnimatedModel(modelPath);

        GameObject weapon = new GameObject(fullName);
        GameObject model = AddModel(modelPath, weapon.transform);
        EffectBuilder.UseCreatureMaterial(model);

        if (weaponName == "Bow_Animated")
        {
            SetUpAnimator(model, CreateBowController(fullName, modelPath));
        }
        else if (PackageFiles.FindClip(modelPath, "Enchant") != null)
        {
            SetUpAnimator(model, CreateEnchantController(fullName, modelPath));
        }

        if (elementName == "Fire")
        {
            AddWeaponFire(weapon, weaponName);
        }

        SavePrefab(weapon, prefabPath);
    }

    // Effekten runt vapnet snurrar hela tiden
    private static AnimatorController CreateEnchantController(string fullName, string modelPath)
    {
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(rootFolder + "Weapons/Animators/" + fullName + ".controller");
        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

        stateMachine.defaultState = AddState(stateMachine, modelPath, "Enchant");
        return controller;
    }

    // Pilbågen: animator.SetTrigger("Draw") spänner bågen, animator.SetTrigger("Shoot") skjuter
    private static AnimatorController CreateBowController(string fullName, string modelPath)
    {
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(rootFolder + "Weapons/Animators/" + fullName + ".controller");

        controller.AddParameter("Draw", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Shoot", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

        AnimatorState rest = AddState(stateMachine, modelPath, "Rest");
        AnimatorState draw = AddState(stateMachine, modelPath, "Draw");
        AnimatorState hold = AddState(stateMachine, modelPath, "Hold");
        AnimatorState shoot = AddState(stateMachine, modelPath, "Shoot");

        stateMachine.defaultState = rest;

        AddTriggerBetweenStates(rest, draw, "Draw");
        AddReturnTransition(draw, hold);
        AddTriggerBetweenStates(hold, shoot, "Shoot");
        AddReturnTransition(shoot, rest);

        return controller;
    }

    private static void AddTriggerBetweenStates(AnimatorState from, AnimatorState to, string triggerName)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0.05f;
        transition.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
    }

    private static void AddWeaponFire(GameObject weapon, string weaponName)
    {
        if (weaponName == "Hammer")
        {
            AddFireSpawner(weapon, 1.2f, 0.5f, 0.18f, 0.62f);
        }
        else if (weaponName == "Sword")
        {
            AddFireLine(weapon, "FireLineA_", 0.45f, 0.045f);
        }
        else if (weaponName == "Spear")
        {
            AddFireLine(weapon, "FireLineA_", 0.38f, 0.045f);
        }
        else if (weaponName == "Arrow")
        {
            AddFireLine(weapon, "FireLineA_", 0.15f, 0.02f);
        }
        else
        {
            // Pilbågen har två bågarmar
            AddFireLine(weapon, "FireLineA_", 0.23f, 0.035f);
            AddFireLine(weapon, "FireLineB_", 0.23f, 0.035f);
        }
    }

    private static void AddFireLine(GameObject weapon, string pointName, float fireWidth, float fireDepth)
    {
        FireLine fireLine = weapon.AddComponent<FireLine>();
        fireLine.fireLineMaterial = AssetDatabase.LoadAssetAtPath<Material>(rootFolder + "Fire/Materials/Fire_Line.mat");
        fireLine.pointName = pointName;
        fireLine.fireWidth = fireWidth;
        fireLine.fireDepth = fireDepth;
        fireLine.frontFireOpacity = 0.55f;
    }

    // ============================================================ Bossen

    private static void CreateBossPrefabs()
    {
        PackageFiles.CreateFolder("Boss/Prefabs");
        PackageFiles.CreateFolder("Boss/Animators");

        string[] phaseOneClips = { "Idle", "Walk", "Charge", "Roar", "Hit", "Stunned", "Transform", "Attack_Bite", "Attack_Bite_Combo", "Attack_Tail_Sweep", "Attack_Tail_Slam", "Attack_Breath", "Attack_Dive", "Attack_Erupt" };
        string[] phaseTwoClips = { "Idle", "Walk", "Roar", "Hit", "Stunned", "Emerge", "Die", "Attack_Bite_Dive", "Attack_Wing_Slam", "Attack_Gust", "Attack_Body_Slam", "Attack_Breath_Line" };

        CreateBoss("Poison_Lindworm", phaseOneClips, false);
        CreateBoss("Poison_Dragon", phaseTwoClips, true);
        CreateEffectPrefab("Warning_Circle");
        CreateEffectPrefab("Ground_Hole");
    }

    private static void CreateBoss(string bossName, string[] clipNames, bool isPhaseTwo)
    {
        string modelPath = rootFolder + "Boss/Models/" + bossName + ".fbx";
        string prefabPath = rootFolder + "Boss/Prefabs/" + bossName + ".prefab";

        if (UsesNewColors(prefabPath) || !File.Exists(modelPath))
        {
            return;
        }

        ImportRules.FixAnimatedModel(modelPath);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(rootFolder + "Boss/Animators/" + bossName + ".controller");
        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

        foreach (string clipName in clipNames)
        {
            AnimatorState state = AddState(stateMachine, modelPath, clipName);

            if (clipName == "Idle")
            {
                stateMachine.defaultState = state;
            }
        }

        GameObject boss = new GameObject(bossName);
        GameObject model = AddModel(modelPath, boss.transform);
        EffectBuilder.UseCreatureMaterial(model);

        Animator animator = SetUpAnimator(model, controller);

        // Annars kan bossen försvinna ur bild när den dyker
        foreach (SkinnedMeshRenderer bossRenderer in boss.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            bossRenderer.updateWhenOffscreen = true;
        }

        AddAudioSource(boss, 15f, 160f);
        BossSounds bossSounds = AddBossSounds(boss);

        BossAttackTester attackTester = boss.AddComponent<BossAttackTester>();
        attackTester.bossAnimator = animator;
        attackTester.bossSounds = bossSounds;
        attackTester.isPhaseTwo = isPhaseTwo;

        AddBossHitboxes(model.transform, attackTester, isPhaseTwo);

        SavePrefab(boss, prefabPath);
    }

    private static BossSounds AddBossSounds(GameObject boss)
    {
        BossSounds bossSounds = boss.AddComponent<BossSounds>();
        bossSounds.biteSounds = PackageFiles.FindSounds("Boss_Bite");
        bossSounds.tailSwingSounds = PackageFiles.FindSounds("Boss_Tail_Swing");
        bossSounds.slamSounds = PackageFiles.FindSounds("Boss_Tail_Slam");
        bossSounds.breathSounds = PackageFiles.FindSounds("Boss_Poison_Breath");
        bossSounds.digSounds = PackageFiles.FindSounds("Boss_Dig");
        bossSounds.wingSounds = PackageFiles.FindSounds("Boss_Wing_Flap");
        bossSounds.roarSounds = PackageFiles.FindSounds("Boss_Roar");
        return bossSounds;
    }

    // Osynliga kapslar som följer med kroppen och gör skada när bossen attackerar
    private static void AddBossHitboxes(Transform model, BossAttackTester boss, bool isPhaseTwo)
    {
        // Delens namn, längd och tjocklek i meter
        AddHitbox(model, boss, "Head", 2.4f, 1.6f);

        float[] tailThickness = { 1.5f, 1.45f, 1.4f, 1.3f, 1.2f, 1.05f, 0.9f, 0.75f, 0.6f, 0.45f };

        for (int i = 0; i < tailThickness.Length; i++)
        {
            int tailNumber = i + 3;
            AddHitbox(model, boss, "Tail" + tailNumber, 1.33f, tailThickness[i]);
        }

        if (!isPhaseTwo)
        {
            return;
        }

        for (int neckNumber = 1; neckNumber <= 6; neckNumber++)
        {
            AddHitbox(model, boss, "Neck" + neckNumber, 1.3f, 1.2f);
        }

        for (int fingerNumber = 1; fingerNumber <= 4; fingerNumber++)
        {
            AddHitbox(model, boss, "Finger" + fingerNumber + "L", 3.9f, 0.9f);
            AddHitbox(model, boss, "Finger" + fingerNumber + "R", 3.9f, 0.9f);
        }
    }

    private static void AddHitbox(Transform model, BossAttackTester boss, string partName, float length, float radius)
    {
        Transform part = PackageFiles.FindChild(model, partName);

        if (part == null)
        {
            Debug.LogWarning("Hittar inte delen " + partName + " på bossen");
            return;
        }

        // Skelettets delar pekar längs sin egen Y-axel, och det är siffran 1
        float scale = Mathf.Abs(part.lossyScale.x);

        CapsuleCollider capsule = part.gameObject.AddComponent<CapsuleCollider>();
        capsule.isTrigger = true;
        capsule.direction = 1;
        capsule.radius = radius / scale;
        capsule.height = (length + radius * 2f) / scale;
        capsule.center = new Vector3(0f, length * 0.5f / scale, 0f);

        Rigidbody body = part.gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        part.gameObject.AddComponent<BossHitbox>().boss = boss;
    }

    private static void CreateEffectPrefab(string effectName)
    {
        string prefabPath = rootFolder + "Boss/Prefabs/" + effectName + ".prefab";

        if (File.Exists(prefabPath))
        {
            return;
        }

        GameObject effect = new GameObject(effectName);
        AddModel(rootFolder + "Boss/Effects/" + effectName + ".fbx", effect.transform);
        SavePrefab(effect, prefabPath);
    }

    // ============================================================ Arenan

    private static void CreateArenaPrefab()
    {
        PackageFiles.CreateFolder("Arena/Prefabs");

        string prefabPath = rootFolder + "Arena/Prefabs/Boss_Arena.prefab";

        if (UsesNewColors(prefabPath))
        {
            return;
        }

        GameObject arena = new GameObject("Boss_Arena");
        GameObject model = AddModel(rootFolder + "Arena/Boss_Arena.fbx", arena.transform);
        EffectBuilder.UseCreatureMaterial(model);

        foreach (MeshFilter meshFilter in model.GetComponentsInChildren<MeshFilter>())
        {
            string partName = meshFilter.gameObject.name;

            // Bara de här delarna går att gå på eller stöta emot
            bool isSolid = partName.EndsWith("Floor") || partName.EndsWith("Walls") || partName.EndsWith("Standing_Stones") || partName.EndsWith("Cover");

            if (isSolid)
            {
                meshFilter.gameObject.AddComponent<MeshCollider>().sharedMesh = meshFilter.sharedMesh;
            }

            if (partName.EndsWith("Walls"))
            {
                meshFilter.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            }

            // Ögonen i väggen tänds när fas 2 börjar
            if (partName.EndsWith("Eyes"))
            {
                meshFilter.gameObject.SetActive(false);
            }
        }

        AddArenaLight(arena.transform, "Heart_Light", new Vector3(0f, 27f, 0f), new Color(0.62f, 1f, 0.35f), 95f, 900f, 2.2f);
        AddArenaLight(arena.transform, "Purple_Light", new Vector3(-28f, 16f, -24f), new Color(0.66f, 0.38f, 1f), 70f, 420f, 1.6f);

        GameObject startPoint = new GameObject("Arena_Start");
        startPoint.transform.SetParent(arena.transform, false);
        startPoint.transform.localPosition = new Vector3(0f, 1.5f, 66f);
        startPoint.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

        SavePrefab(arena, prefabPath);
    }

    private static void AddArenaLight(Transform arena, string lightName, Vector3 position, Color color, float range, float urpIntensity, float normalIntensity)
    {
        GameObject lightObject = new GameObject(lightName);
        lightObject.transform.SetParent(arena, false);
        lightObject.transform.localPosition = position;

        Light arenaLight = lightObject.AddComponent<Light>();
        arenaLight.type = LightType.Point;
        arenaLight.color = color;
        arenaLight.range = range;
        arenaLight.intensity = ProjectUsesUrp() ? urpIntensity : normalIntensity;
    }

    // ============================================================ Norrskenet

    private static void CreateAuroraPrefab()
    {
        PackageFiles.CreateFolder("Aurora/Prefabs");

        string prefabPath = rootFolder + "Aurora/Prefabs/Poison_Aurora.prefab";

        if (File.Exists(prefabPath))
        {
            return;
        }

        Material auroraMaterial = CreateTextureMaterial("Aurora/Poison_Aurora.mat", "WitheredWilds/PoisonAurora", "Aurora/Aurora.png");

        GameObject aurora = new GameObject("Poison_Aurora");
        AddModel(rootFolder + "Aurora/Poison_Aurora.fbx", aurora.transform);

        foreach (MeshRenderer auroraRenderer in aurora.GetComponentsInChildren<MeshRenderer>())
        {
            auroraRenderer.sharedMaterial = auroraMaterial;
            auroraRenderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        SavePrefab(aurora, prefabPath);
    }
}
