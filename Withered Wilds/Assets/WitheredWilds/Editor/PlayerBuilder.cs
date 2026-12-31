using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Gör spelfiguren färdig och sätter den på din egen spelare.
// Klicka på spelaren i Hierarchy och välj: Withered Wilds > 5. Put Model On Player
public static class PlayerBuilder
{
    private const string ModelObjectName = "Player_Model";

    // Farten som varje animation är gjord för (meter per sekund)
    private const float WalkSpeed = 2f;
    private const float JogSpeed = 4f;
    private const float RunSpeed = 5.5f;

    private static string rootFolder;
    private static string modelPath;

    [MenuItem("Withered Wilds/5. Put Model On Player", false, 5)]
    public static void PutModelOnPlayer()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Withered Wilds", "Stoppa spelet först och försök sedan igen.", "OK");
            return;
        }

        GameObject player = FindPlayer();

        if (player == null)
        {
            EditorUtility.DisplayDialog("Withered Wilds", "Hittar ingen spelare. Klicka på din spelare i Hierarchy och försök igen.", "OK");
            return;
        }

        GameObject playerPrefab = CreatePlayerPrefab();

        if (playerPrefab == null)
        {
            EditorUtility.DisplayDialog("Withered Wilds", "Hittar inte filen Player.fbx i mappen WitheredWilds/Player/Models.", "OK");
            return;
        }

        // Finns det redan en figur på spelaren byts den ut
        Transform oldModel = player.transform.Find(ModelObjectName);

        if (oldModel != null)
        {
            Undo.DestroyObjectImmediate(oldModel.gameObject);
        }

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, player.transform);
        model.name = ModelObjectName;
        Undo.RegisterCreatedObjectUndo(model, "Put Model On Player");

        PlaceAtFeet(model.transform, player);
        HideOldShapes(player, model.transform);
        OfferSlowerWalk(player);

        EditorSceneManager.MarkSceneDirty(player.scene);
        Selection.activeGameObject = player;

        string message = "Klart! Figuren sitter på " + player.name + ".\n\nDin gamla kapsel är gömd, inte borttagen.\nRulla med C, åt det håll du trycker på.\n\nTryck Ctrl+S för att spara scenen.";

        EditorUtility.DisplayDialog("Withered Wilds", message, "OK");
    }

    // ============================================================ Hitta spelaren

    private static GameObject FindPlayer()
    {
        // Först det som är markerat i scenen
        GameObject selectedObject = Selection.activeGameObject;

        if (selectedObject != null && selectedObject.scene.IsValid())
        {
            CharacterController selectedController = selectedObject.GetComponentInParent<CharacterController>();

            if (selectedController != null)
            {
                return selectedController.gameObject;
            }
        }

        // Sedan den som har taggen Player
        GameObject taggedPlayer = GameObject.FindWithTag("Player");

        if (taggedPlayer != null)
        {
            return taggedPlayer;
        }

        // Till sist den första som har en CharacterController
        CharacterController foundController = Object.FindFirstObjectByType<CharacterController>();

        if (foundController != null)
        {
            return foundController.gameObject;
        }

        return null;
    }

    // ============================================================ Sätta figuren på spelaren

    private static void PlaceAtFeet(Transform model, GameObject player)
    {
        Vector3 feetPosition = player.transform.position;
        CharacterController controller = player.GetComponent<CharacterController>();

        if (controller != null)
        {
            // Mitten av kapseln minus halva höjden är längst ner. En CharacterController svävar lite, så skinWidth dras också bort
            float halfHeight = controller.height * player.transform.lossyScale.y / 2f;

            feetPosition = player.transform.TransformPoint(controller.center);
            feetPosition.y -= halfHeight + controller.skinWidth;
        }

        model.position = feetPosition;
        model.localRotation = Quaternion.identity;

        // Är din spelare förstorad eller förminskad ska figuren ändå vara 1,8 meter lång
        Vector3 playerScale = player.transform.lossyScale;
        model.localScale = new Vector3(1f / playerScale.x, 1f / playerScale.y, 1f / playerScale.z);
    }

    // Gömmer kapseln och andra enkla former som visade spelaren förut
    private static void HideOldShapes(GameObject player, Transform model)
    {
        List<string> simpleShapes = new List<string> { "Capsule", "Cube", "Sphere", "Cylinder" };

        foreach (MeshRenderer meshRenderer in player.GetComponentsInChildren<MeshRenderer>())
        {
            if (meshRenderer.transform.IsChildOf(model))
            {
                continue;
            }

            MeshFilter meshFilter = meshRenderer.GetComponent<MeshFilter>();

            if (meshFilter == null || meshFilter.sharedMesh == null)
            {
                continue;
            }

            if (simpleShapes.Contains(meshFilter.sharedMesh.name))
            {
                Undo.RecordObject(meshRenderer, "Hide Old Player");
                meshRenderer.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(meshRenderer);
            }
        }
    }

    // 4 m/s är springfart för en människa. Fråga om gången ska bli långsammare, så att gång-animationen syns
    private static void OfferSlowerWalk(GameObject player)
    {
        foreach (MonoBehaviour script in player.GetComponents<MonoBehaviour>())
        {
            if (script == null)
            {
                continue;
            }

            SerializedObject serializedScript = new SerializedObject(script);
            SerializedProperty walkingSpeed = serializedScript.FindProperty("walkingSpeed");

            if (walkingSpeed == null || walkingSpeed.floatValue <= 3f)
            {
                continue;
            }

            string question = "Din spelare går i " + walkingSpeed.floatValue + " m/s. Det är springfart, så han kommer att jogga när han ska gå.\n\nVill du ändra Walking Speed till 2? Du kan ändra tillbaka i Inspector när du vill.";

            if (EditorUtility.DisplayDialog("Withered Wilds", question, "Ja, ändra till 2", "Nej, behåll"))
            {
                walkingSpeed.floatValue = 2f;
                serializedScript.ApplyModifiedProperties();
            }
        }
    }

    // ============================================================ Göra figuren till en prefab

    public static GameObject CreatePlayerPrefab()
    {
        rootFolder = PackageFiles.FindRootFolder();
        modelPath = rootFolder + "Player/Models/Player.fbx";

        GameObject modelFile = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);

        if (modelFile == null)
        {
            return null;
        }

        PrepareModel();
        modelFile = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);

        PackageFiles.CreateFolder("Player/Materials");
        PackageFiles.CreateFolder("Player/Animators");
        PackageFiles.CreateFolder("Player/Prefabs");

        // Skripten ligger ytterst och modellen är ett barn, så att framåt alltid är blå pil
        GameObject player = new GameObject(ModelObjectName);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(modelFile, player.transform);
        model.name = "Model";

        UsePlayerMaterial(model);

        Animator animator = model.GetComponent<Animator>();

        if (animator == null)
        {
            animator = model.AddComponent<Animator>();
        }

        animator.runtimeAnimatorController = CreateController();

        // Ditt skript flyttar spelaren, inte animationen
        animator.applyRootMotion = false;

        AddScripts(player, animator);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(player, rootFolder + "Player/Prefabs/" + ModelObjectName + ".prefab");
        Object.DestroyImmediate(player);

        return prefab;
    }

    // Ser till att alla animationer i filen är inlästa och har rätt namn
    private static void PrepareModel()
    {
        if (PackageFiles.FindClip(modelPath, "Jump_Right_Foot") != null)
        {
            return;
        }

        ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.SaveAndReimport();

        importer.clipAnimations = ImportRules.CreateClips(importer);
        importer.SaveAndReimport();
    }

    private static void AddScripts(GameObject player, Animator animator)
    {
        AudioSource audioSource = player.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        PlayerModelAnimation playerModelAnimation = player.AddComponent<PlayerModelAnimation>();
        PlayerDodgeRoll playerDodgeRoll = player.AddComponent<PlayerDodgeRoll>();
        PlayerModelSounds playerModelSounds = player.AddComponent<PlayerModelSounds>();
        PlayerElementMarks playerElementMarks = player.AddComponent<PlayerElementMarks>();

        playerModelAnimation.animator = animator;
        playerModelAnimation.playerDodgeRoll = playerDodgeRoll;
        playerModelAnimation.playerModelSounds = playerModelSounds;
        playerModelAnimation.walkSpeed = WalkSpeed;
        playerModelAnimation.runSpeed = RunSpeed;

        playerDodgeRoll.animator = animator;
        playerDodgeRoll.playerModelAnimation = playerModelAnimation;
        playerDodgeRoll.playerModelSounds = playerModelSounds;

        playerModelSounds.audioSource = audioSource;
        playerModelSounds.animator = animator;
        playerModelSounds.footstepSounds = PackageFiles.FindSounds("Footstep_Grass");
        playerModelSounds.jumpSounds = PackageFiles.FindSounds("Player_Jump");
        playerModelSounds.landSounds = PackageFiles.FindSounds("Player_Land");
        playerModelSounds.dodgeSounds = PackageFiles.FindSounds("Player_Dodge");

        playerElementMarks.groundMark = FindMark(player, "Ground");
        playerElementMarks.waterMark = FindMark(player, "Water");
        playerElementMarks.fireMark = FindMark(player, "Fire");
        playerElementMarks.iceMark = FindMark(player, "Ice");
        playerElementMarks.electricMark = FindMark(player, "Electric");

        // Alla märken är släckta från början
        playerElementMarks.TurnOffAllMarks();
    }

    private static GameObject FindMark(GameObject player, string elementName)
    {
        return PackageFiles.FindChild(player.transform, "Mark_" + elementName + "_Lit").gameObject;
    }

    // ============================================================ Material

    private static void UsePlayerMaterial(GameObject model)
    {
        bool usesUrp = GraphicsSettings.currentRenderPipeline != null;
        string materialPath = rootFolder + "Player/Materials/Player.mat";

        SetUpColorTexture("Player_Colors.png");
        SetUpColorTexture("Player_Glow.png");

        Texture2D colors = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "Player/Textures/Player_Colors.png");
        Texture2D glow = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "Player/Textures/Player_Glow.png");

        Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);

        if (material == null)
        {
            material = new Material(Shader.Find(usesUrp ? "Universal Render Pipeline/Lit" : "Standard"));
            AssetDatabase.CreateAsset(material, materialPath);
        }

        // URP och vanliga Unity har olika namn på samma sak
        material.SetTexture(usesUrp ? "_BaseMap" : "_MainTex", colors);
        material.SetColor(usesUrp ? "_BaseColor" : "_Color", Color.white);
        material.SetFloat(usesUrp ? "_Smoothness" : "_Glossiness", 0.05f);
        material.SetFloat("_Metallic", 0f);

        // Märkena lyser
        material.EnableKeyword("_EMISSION");
        material.SetTexture("_EmissionMap", glow);
        material.SetColor("_EmissionColor", Color.white * 4f);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;

        EditorUtility.SetDirty(material);

        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
        {
            renderer.sharedMaterial = material;
        }
    }

    private static void SetUpColorTexture(string fileName)
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(rootFolder + "Player/Textures/" + fileName);

        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        importer.SaveAndReimport();
    }

    // ============================================================ Animationerna

    private static AnimatorController CreateController()
    {
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(rootFolder + "Player/Animators/Player.controller");

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsCrouching", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsInAir", AnimatorControllerParameterType.Bool);

        // StepRate måste börja på 1, annars står stegen stilla
        AnimatorControllerParameter stepRate = new AnimatorControllerParameter();
        stepRate.name = "StepRate";
        stepRate.type = AnimatorControllerParameterType.Float;
        stepRate.defaultFloat = 1f;
        controller.AddParameter(stepRate);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

        AnimatorState idle = AddState(stateMachine, "Idle");
        AnimatorState move = AddMoveState(controller);
        AnimatorState crouchIdle = AddState(stateMachine, "Crouch_Idle");
        AnimatorState crouchWalk = AddState(stateMachine, "Crouch_Walk");
        AnimatorState jump = AddState(stateMachine, "Jump");
        AnimatorState jumpRightFoot = AddState(stateMachine, "Jump_Right_Foot");
        AnimatorState jumpLeftFoot = AddState(stateMachine, "Jump_Left_Foot");
        AnimatorState fall = AddState(stateMachine, "Fall");
        AnimatorState land = AddState(stateMachine, "Land");

        stateMachine.defaultState = idle;
        UseStepRate(move);
        UseStepRate(crouchWalk);

        // Stå och gå
        AddArrow(idle, move, "IsMoving", true, 0.18f);
        AddArrow(move, idle, "IsMoving", false, 0.22f);
        AddArrow(crouchIdle, crouchWalk, "IsMoving", true, 0.2f);
        AddArrow(crouchWalk, crouchIdle, "IsMoving", false, 0.25f);

        // Huka och resa sig
        AddArrow(idle, crouchIdle, "IsCrouching", true, 0.25f);
        AddArrow(crouchIdle, idle, "IsCrouching", false, 0.25f);
        AddArrow(move, crouchWalk, "IsCrouching", true, 0.25f);
        AddArrow(crouchWalk, move, "IsCrouching", false, 0.25f);

        // Går spelaren över en kant börjar den falla
        AddArrow(idle, fall, "IsInAir", true, 0.25f);
        AddArrow(move, fall, "IsInAir", true, 0.25f);
        AddArrow(crouchIdle, fall, "IsInAir", true, 0.25f);
        AddArrow(crouchWalk, fall, "IsInAir", true, 0.25f);

        // Hoppen startas av skriptet PlayerModelAnimation. Här väljs vad som händer när spelaren landar
        // Hoppar han med höger fot landar han på vänster, som är början av steget. Annars börjar det i mitten
        AddLandingArrows(jump, move, land, 0f);
        AddLandingArrows(jumpRightFoot, move, land, 0f);
        AddLandingArrows(jumpLeftFoot, move, land, 0.5f);
        AddLandingArrows(fall, move, land, 0f);

        // Är spelaren kvar i luften när hoppet är slut börjar den falla
        AddEndArrow(jump, fall, 0.95f, 0.2f);
        AddEndArrow(jumpRightFoot, fall, 0.95f, 0.2f);
        AddEndArrow(jumpLeftFoot, fall, 0.95f, 0.2f);

        // Rör sig spelaren när den landat hoppas resten av landningen över
        AddArrow(land, move, "IsMoving", true, 0.15f);
        AddEndArrow(land, idle, 0.75f, 0.2f);

        // Rullningarna startas av skriptet PlayerDodgeRoll
        AddRollState(stateMachine, "Roll", idle, move, 0.73f);
        AddRollState(stateMachine, "Roll_Back", idle, move, 0f);
        AddRollState(stateMachine, "Roll_Left", idle, move, 0.73f);
        AddRollState(stateMachine, "Roll_Right", idle, move, 0.24f);

        return controller;
    }

    private static AnimatorState AddState(AnimatorStateMachine stateMachine, string clipName)
    {
        AnimatorState state = stateMachine.AddState(clipName);
        state.motion = FindPlayerClip(clipName);
        return state;
    }

    // Gå, jogga och springa tonas ihop efter farten, så att det aldrig blir ett hopp mellan dem
    private static AnimatorState AddMoveState(AnimatorController controller)
    {
        BlendTree blendTree;
        AnimatorState state = controller.CreateBlendTreeInController("Move", out blendTree);

        blendTree.blendType = BlendTreeType.Simple1D;
        blendTree.blendParameter = "Speed";
        blendTree.useAutomaticThresholds = false;

        blendTree.AddChild(FindPlayerClip("Walk"), WalkSpeed);
        blendTree.AddChild(FindPlayerClip("Jog"), JogSpeed);
        blendTree.AddChild(FindPlayerClip("Run"), RunSpeed);

        return state;
    }

    private static AnimationClip FindPlayerClip(string clipName)
    {
        AnimationClip clip = PackageFiles.FindClip(modelPath, clipName);

        if (clip == null)
        {
            Debug.LogWarning("Hittar inte animationen " + clipName + " i " + modelPath);
        }

        return clip;
    }

    private static void UseStepRate(AnimatorState state)
    {
        state.speedParameterActive = true;
        state.speedParameter = "StepRate";
    }

    private static void AddRollState(AnimatorStateMachine stateMachine, string clipName, AnimatorState idle, AnimatorState move, float moveOffset)
    {
        AnimatorState roll = AddState(stateMachine, clipName);

        // Håller man in en riktning springer spelaren vidare direkt ur rullningen
        AnimatorStateTransition arrowToMove = AddEndArrow(roll, move, 0.88f, 0.18f);
        arrowToMove.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

        // Börjar mitt i steget som liknar slutet av rullningen
        arrowToMove.offset = moveOffset;

        AddEndArrow(roll, idle, 0.92f, 0.25f);
    }

    private static void AddLandingArrows(AnimatorState airState, AnimatorState move, AnimatorState land, float moveOffset)
    {
        AnimatorStateTransition arrowToMove = AddArrow(airState, move, "IsInAir", false, 0.12f);
        arrowToMove.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
        arrowToMove.offset = moveOffset;

        AnimatorStateTransition arrowToLand = AddArrow(airState, land, "IsInAir", false, 0.06f);
        arrowToLand.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
    }

    // En pil som följs när ett värde är sant eller falskt
    private static AnimatorStateTransition AddArrow(AnimatorState from, AnimatorState to, string parameterName, bool shouldBeTrue, float duration)
    {
        AnimatorConditionMode mode = AnimatorConditionMode.IfNot;

        if (shouldBeTrue)
        {
            mode = AnimatorConditionMode.If;
        }

        AnimatorStateTransition arrow = from.AddTransition(to);
        arrow.hasExitTime = false;
        arrow.hasFixedDuration = true;
        arrow.duration = duration;
        arrow.AddCondition(mode, 0f, parameterName);
        return arrow;
    }

    // En pil som följs av sig själv när klippet nästan är slut
    private static AnimatorStateTransition AddEndArrow(AnimatorState from, AnimatorState to, float exitTime, float duration)
    {
        AnimatorStateTransition arrow = from.AddTransition(to);
        arrow.hasExitTime = true;
        arrow.exitTime = exitTime;
        arrow.hasFixedDuration = true;
        arrow.duration = duration;
        return arrow;
    }
}
