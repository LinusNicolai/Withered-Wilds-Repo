using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Ställer upp alla djur, vapen, eldar och bossen i en egen scen, så att du ser att allt fungerar.
// Välj i menyn: Withered Wilds > 2. Build Test Scene
public static class TestSceneBuilder
{
    [MenuItem("Withered Wilds/2. Build Test Scene", false, 2)]
    public static void BuildTestScene()
    {
        // Fråga om den öppna scenen ska sparas först
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        if (!PrefabBuilder.CreatePrefabs())
        {
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        CreateGround();
        PlaceAnimals();
        PlaceWeapons();
        PlaceFire();
        PlaceBoss();
        PlaceBiomeBosses();
        PlaceCamera();

        string scenePath = AssetDatabase.GenerateUniqueAssetPath(PackageFiles.FindRootFolder() + "Test/Withered_Wilds_Test.unity");
        EditorSceneManager.SaveScene(scene, scenePath);

        Debug.Log("Withered Wilds: testscenen är klar. Tryck på Play! Scenen ligger här: " + scenePath);
    }

    private static void CreateGround()
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(20f, 1f, 20f);
    }

    // ============================================================ Djuren

    private static void PlaceAnimals()
    {
        string[] animalNames =
        {
            "Normal_Sheep", "Normal_Chicken", "Normal_Bear", "Fire_Fox", "Fire_Lion", "Water_Turtle", "Water_Turtle_Pearl",
            "Ice_Mammoth", "Electric_StormGoat", "Earth_Moose", "Earth_Hedgehog", "Poison_Hyena", "Poison_Snake",
            "Ice_Penguin", "Water_Otter", "Electric_Hare", "Electric_Wolf", "Electric_Wolf_Alpha"
        };

        for (int i = 0; i < animalNames.Length; i++)
        {
            Vector3 position = new Vector3((i - 8.5f) * 4f, 0f, 0f);
            GameObject animal = PlacePrefab("Animals/Prefabs/" + animalNames[i] + ".prefab", position, 180f);

            if (animal == null)
            {
                continue;
            }

            AnimationShowcase showcase = animal.AddComponent<AnimationShowcase>();
            showcase.animalAnimation = animal.GetComponent<AnimalAnimation>();
            showcase.nameText = CreateText(animalNames[i], position + new Vector3(0f, 3.4f, 0f));
        }

        // De här två går av sig själva, så att man ser att fötterna inte glider
        PlaceWalkingAnimal("Normal_Sheep", new Vector3(-26f, 0f, 11f), 0.6f);
        PlaceWalkingAnimal("Fire_Lion", new Vector3(26f, 0f, 11f), 4.75f);
    }

    private static void PlaceWalkingAnimal(string animalName, Vector3 circleCenter, float speed)
    {
        GameObject animal = PlacePrefab("Animals/Prefabs/" + animalName + ".prefab", circleCenter, 0f);

        if (animal == null)
        {
            return;
        }

        WalkInCircle walkInCircle = animal.AddComponent<WalkInCircle>();
        walkInCircle.circleCenter = circleCenter;
        walkInCircle.circleRadius = 5f;
        walkInCircle.speed = speed;
    }

    // ============================================================ Vapen och eld

    private static void PlaceWeapons()
    {
        string[] elementNames = { "Ground", "Water", "Fire", "Ice", "Electric", "Poison" };
        string[] weaponNames = { "Sword", "Spear", "Hammer", "Bow", "Bow_Animated", "Arrow" };

        for (int elementNumber = 0; elementNumber < elementNames.Length; elementNumber++)
        {
            for (int weaponNumber = 0; weaponNumber < weaponNames.Length; weaponNumber++)
            {
                string fullName = weaponNames[weaponNumber] + "_" + elementNames[elementNumber];
                Vector3 position = new Vector3((elementNumber - 2.5f) * 8f + (weaponNumber - 2.5f) * 1.1f, 1.2f, -8f);

                PlacePrefab("Weapons/Prefabs/" + fullName + ".prefab", position, 180f);
            }

            CreateText(elementNames[elementNumber], new Vector3((elementNumber - 2.5f) * 8f, 4.2f, -8f));
        }
    }

    private static void PlaceFire()
    {
        PlacePrefab("Fire/Prefabs/Campfire.prefab", new Vector3(-3f, 0f, -14f), 0f);
        PlacePrefab("Fire/Prefabs/Torch.prefab", new Vector3(3f, 0.6f, -14f), 0f);
    }

    // ============================================================ Bossen

    private static void PlaceBoss()
    {
        Vector3 bossPosition = new Vector3(0f, 0f, 60f);

        GameObject boss = PlacePrefab("Boss/Prefabs/Poison_Lindworm.prefab", bossPosition, 180f);
        GameObject warningCircle = PlacePrefab("Boss/Prefabs/Warning_Circle.prefab", bossPosition, 0f);

        GameObject arenaCenter = new GameObject("Arena_Center");
        arenaCenter.transform.position = bossPosition;

        // En låtsasspelare som springer runt bossen
        GameObject testPlayer = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        testPlayer.name = "Test_Player";
        testPlayer.tag = "Player";

        WalkInCircle walkInCircle = testPlayer.AddComponent<WalkInCircle>();
        walkInCircle.circleCenter = bossPosition + Vector3.up;
        walkInCircle.circleRadius = 15f;
        walkInCircle.speed = 5f;

        if (boss == null || warningCircle == null)
        {
            return;
        }

        warningCircle.SetActive(false);

        BossAttackTester attackTester = boss.GetComponent<BossAttackTester>();
        attackTester.player = testPlayer.transform;
        attackTester.arenaCenter = arenaCenter.transform;
        attackTester.warningCircle = warningCircle;
    }

    // De fem biom-bossarna står på rad och visar alla sina rörelser
    private static void PlaceBiomeBosses()
    {
        for (int i = 0; i < BiomeBossBuilder.BossNames.Length; i++)
        {
            string bossName = BiomeBossBuilder.BossNames[i];
            Vector3 position = new Vector3((i - 2) * 14f, 0f, 24f);
            GameObject boss = PlacePrefab("Biome_Bosses/Prefabs/" + bossName + ".prefab", position, 180f);

            if (boss == null)
            {
                continue;
            }

            BossShowcase showcase = boss.AddComponent<BossShowcase>();
            showcase.animator = boss.GetComponentInChildren<Animator>();
            showcase.nameText = CreateText(bossName, position + new Vector3(0f, 6.5f, 0f));
        }
    }

    // ============================================================ Hjälpmetoder

    private static void PlaceCamera()
    {
        Camera camera = Camera.main;

        if (camera == null)
        {
            return;
        }

        camera.transform.position = new Vector3(0f, 9f, -26f);
        camera.transform.rotation = Quaternion.Euler(14f, 0f, 0f);
        camera.farClipPlane = 500f;
    }

    private static GameObject PlacePrefab(string pathInPackage, Vector3 position, float rotation)
    {
        GameObject prefab = PackageFiles.LoadPrefab(pathInPackage);

        if (prefab == null)
        {
            Debug.LogWarning("Hittar inte " + pathInPackage);
            return null;
        }

        GameObject placedObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        placedObject.transform.position = position;
        placedObject.transform.rotation = Quaternion.Euler(0f, rotation, 0f);
        return placedObject;
    }

    private static TextMesh CreateText(string text, Vector3 position)
    {
        GameObject textObject = new GameObject("Text_" + text);
        textObject.transform.position = position;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        TextMesh textMesh = textObject.AddComponent<TextMesh>();
        textMesh.text = text;
        textMesh.font = font;
        textMesh.fontSize = 48;
        textMesh.characterSize = 0.08f;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;

        textObject.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        return textMesh;
    }
}
