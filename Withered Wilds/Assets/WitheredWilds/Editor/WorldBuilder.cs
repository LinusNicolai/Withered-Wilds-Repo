using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Bygger hela ön i en NY scen. Välj i menyn: Withered Wilds > 3. Build World
// Inget av det du redan har i projektet ändras.
// Har du redan byggt ön och vill ha det nyaste i den? Välj 4. Update Open World i stället.
public static class WorldBuilder
{
    // ------------------------------------------------------------ Mått på världen (meter)
    private const float WorldSize = 2600f;
    private const float LowestHeight = -40f;
    private const float HighestHeight = 240f;
    private const int HeightMapSize = 2049;
    private const int DetailMapSize = 1024;
    private const float ChunkSize = 130f;

    // ------------------------------------------------------------ Saker som skapas och används på flera ställen
    private static string rootFolder;
    private static bool projectUsesUrp;
    private static Material paletteMaterial;
    private static Dictionary<string, GameObject> prefabs;

    // En rad i filen World_Models.csv
    private class ModelInfo
    {
        public string name;
        public string fileName;
        public int lodCount;
        public string colliderType;
        public float trunkRadius;
        public float height;
        public string harvestMaterial;
        public int harvestHits;
        public float hideSize;
    }

    [MenuItem("Withered Wilds/3. Build World", false, 3)]
    public static void BuildWorld()
    {
        if (!FindRootFolder())
        {
            EditorUtility.DisplayDialog("Withered Wilds", "Hittar inte filen World_Placement.csv. Lägg hela mappen WitheredWilds i Assets.", "OK");
            return;
        }

        // Fråga om den öppna scenen ska sparas först
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        // Elden, bossen och arenan måste finnas som prefabs innan de kan ställas ut
        if (!PrefabBuilder.CreatePrefabs())
        {
            return;
        }

        try
        {
            projectUsesUrp = GraphicsSettings.currentRenderPipeline != null;

            CreateFolder("Materials");
            CreateFolder("Prefabs");
            CreateFolder("Generated");

            ShowProgress("Förbereder bilder", 0.02f);
            PrepareTextures();

            ShowProgress("Förbereder modeller", 0.08f);
            PrepareModels();

            ShowProgress("Skapar material", 0.15f);
            paletteMaterial = CreatePaletteMaterial();

            ShowProgress("Skapar prefabs", 0.18f);
            CreateAllPrefabs();
            CreateMeadowPrefabs();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject world = new GameObject("World");

            ShowProgress("Bygger marken", 0.35f);
            CreateTerrain(world.transform);

            ShowProgress("Ställer ut träd, stenar och byggnader", 0.5f);
            PlaceEverything(world.transform);

            ShowProgress("Bygger muren runt världsträdet", 0.87f);
            CreateTreeWall(world.transform);

            ShowProgress("Lägger ut vatten och lava", 0.88f);
            CreateWaterAndLava(world.transform);

            ShowProgress("Lägger ut moln och storm", 0.92f);
            CreateSky(world.transform);
            CreateWeather(world.transform);

            ShowProgress("Ljus, kamera, sparplatser och boss-ytor", 0.95f);
            // Fysiken måste känna till marken innan bossar och djur ställs på den
            Physics.SyncTransforms();

            CreateBossAreas(world.transform);
            CreateBiomeBosses(world.transform);
            CreateSavePoints(world.transform);
            CreateLightAndCamera(world.transform);

            ShowProgress("Djur, fåglar, fjärilar och fiskar", 0.96f);
            CreateAnimalGroups(world.transform);
            CreateSmallLife(world.transform);

            ShowProgress("Norrskenet, sista arenan och musiken", 0.97f);
            CreateAurora(world.transform);
            CreateFinalArena(world.transform);
            SoundBuilder.AddMusicToScene();

            ShowProgress("Sparar scenen", 0.98f);

            // Finns scenen redan får den nya ett nytt namn, så att inget gammalt skrivs över
            string scenePath = AssetDatabase.GenerateUniqueAssetPath(rootFolder + "Withered_Wilds_World.unity");
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("Withered Wilds: världen är klar! Scenen ligger här: " + scenePath);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    // ============================================================ Uppdatera en värld som redan är byggd

    // Lägger in det nyaste i den värld som är öppen, utan att bygga om allt.
    // Din spelare, dina egna saker och allt du har flyttat ligger kvar.
    [MenuItem("Withered Wilds/4. Update Open World", false, 4)]
    public static void UpdateOpenWorld()
    {
        if (!FindRootFolder())
        {
            EditorUtility.DisplayDialog("Withered Wilds", "Hittar inte filen World_Placement.csv. Lägg hela mappen WitheredWilds i Assets.", "OK");
            return;
        }

        GameObject world = GameObject.Find("World");

        if (world == null || world.transform.Find("Landmarks") == null)
        {
            EditorUtility.DisplayDialog("Withered Wilds", "Öppna scenen med ön först. Den heter Withered_Wilds_World från början.", "OK");
            return;
        }

        try
        {
            projectUsesUrp = GraphicsSettings.currentRenderPipeline != null;

            ShowProgress("Förbereder modeller", 0.1f);
            PrepareModels();

            ShowProgress("Skapar prefabs", 0.3f);
            paletteMaterial = CreatePaletteMaterial();
            CreateAllPrefabs();
            CreateMeadowPrefabs();

            ShowProgress("Bygger muren runt världsträdet", 0.6f);
            CreateTreeWall(world.transform);

            ShowProgress("Lägger ut gräs och blommor", 0.8f);
            UpdateGrass(world.transform);

            EditorSceneManager.MarkSceneDirty(world.scene);
            AssetDatabase.SaveAssets();
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        EditorUtility.DisplayDialog("Withered Wilds", "Klart! Tryck Ctrl+S för att spara scenen.", "OK");
    }

    // ============================================================ Hjälpmetoder

    private static void ShowProgress(string text, float progress)
    {
        EditorUtility.DisplayProgressBar("Withered Wilds", text, progress);
    }

    // Letar upp mappen, så att den får ligga var som helst i projektet
    private static bool FindRootFolder()
    {
        foreach (string guid in AssetDatabase.FindAssets("World_Placement"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (path.EndsWith("Data/World_Placement.csv"))
            {
                rootFolder = path.Substring(0, path.Length - "Data/World_Placement.csv".Length);
                return true;
            }
        }

        return false;
    }

    private static void CreateFolder(string folderName)
    {
        if (!AssetDatabase.IsValidFolder(rootFolder + folderName))
        {
            AssetDatabase.CreateFolder(rootFolder.TrimEnd('/'), folderName);
        }
    }

    // Läser ett tal med punkt, även om datorn är inställd på svenska
    private static float ReadNumber(string text)
    {
        return float.Parse(text, CultureInfo.InvariantCulture);
    }

    // Läser alla rader i en lista utom rubriken
    private static List<string[]> ReadTable(string fileName)
    {
        List<string[]> rows = new List<string[]>();
        string[] lines = File.ReadAllLines(rootFolder + "Data/" + fileName);

        for (int lineNumber = 1; lineNumber < lines.Length; lineNumber++)
        {
            if (lines[lineNumber].Length > 0)
            {
                rows.Add(lines[lineNumber].Split(';'));
            }
        }

        return rows;
    }

    // ============================================================ Bilder och modeller

    private static void PrepareTextures()
    {
        PrepareTexture("World_Palette.png", 512, true, TextureWrapMode.Clamp, false);
        PrepareTexture("World_Palette_Glow.png", 512, true, TextureWrapMode.Clamp, false);
        PrepareTexture("World_Ground.jpg", 8192, false, TextureWrapMode.Clamp, false);
        PrepareTexture("Lava.png", 512, false, TextureWrapMode.Repeat, false);
        PrepareTexture("Water_Normal.png", 512, false, TextureWrapMode.Repeat, true);
    }

    private static void PrepareTexture(string fileName, int maxSize, bool isPalette, TextureWrapMode wrapMode, bool isNormalMap)
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(rootFolder + "Textures/" + fileName);

        importer.textureType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.maxTextureSize = maxSize;
        importer.wrapMode = wrapMode;
        importer.mipmapEnabled = !isPalette;
        importer.filterMode = isPalette ? FilterMode.Point : FilterMode.Trilinear;
        importer.anisoLevel = isPalette ? 1 : 8;
        importer.textureCompression = isPalette ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;

        importer.SaveAndReimport();
    }

    private static void PrepareModels()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new string[] { rootFolder + "Models" }))
        {
            string modelPath = AssetDatabase.GUIDToAssetPath(guid);
            ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;

            if (importer == null || importer.materialImportMode == ModelImporterMaterialImportMode.None)
            {
                continue;
            }

            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;

            // Marken måste kunna läsa gräsets och blommornas modeller
            importer.isReadable = modelPath.Contains("Ground_Plants");

            importer.animationType = ModelImporterAnimationType.None;

            importer.SaveAndReimport();
        }
    }

    private static Texture2D LoadTexture(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "Textures/" + fileName);
    }

    // ============================================================ Material

    private static Material CreateMaterial(string materialName)
    {
        string path = rootFolder + "Materials/" + materialName + ".mat";
        Shader shader = Shader.Find(projectUsesUrp ? "Universal Render Pipeline/Lit" : "Standard");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = shader;
        material.enableInstancing = true;
        return material;
    }

    private static void SetColorTexture(Material material, Texture2D texture, Color color, float smoothness)
    {
        // URP och vanliga Unity har olika namn på samma sak
        material.SetTexture(projectUsesUrp ? "_BaseMap" : "_MainTex", texture);
        material.SetColor(projectUsesUrp ? "_BaseColor" : "_Color", color);
        material.SetFloat(projectUsesUrp ? "_Smoothness" : "_Glossiness", smoothness);
        material.SetFloat("_Metallic", 0f);
    }

    private static void SetGlow(Material material, Texture2D glowTexture, Color glowColor)
    {
        material.EnableKeyword("_EMISSION");
        material.SetTexture("_EmissionMap", glowTexture);
        material.SetColor("_EmissionColor", glowColor);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
    }

    private static Material CreatePaletteMaterial()
    {
        Material material = CreateMaterial("World_Palette");

        SetColorTexture(material, LoadTexture("World_Palette.png"), Color.white, 0.05f);
        SetGlow(material, LoadTexture("World_Palette_Glow.png"), Color.white * 2.6f);

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material CreateWaterMaterial(string materialName, float repeatCount)
    {
        Material material = CreateMaterial(materialName);

        SetColorTexture(material, null, new Color(0.07f, 0.44f, 0.55f, 0.62f), 0.88f);

        material.SetTexture("_BumpMap", LoadTexture("Water_Normal.png"));
        material.SetFloat("_BumpScale", 0.35f);
        material.EnableKeyword("_NORMALMAP");
        material.mainTextureScale = new Vector2(repeatCount, repeatCount);

        // Gör materialet genomskinligt
        if (projectUsesUrp)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        else
        {
            material.SetFloat("_Mode", 2f);
            material.EnableKeyword("_ALPHABLEND_ON");
        }

        material.SetOverrideTag("RenderType", "Transparent");
        material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.renderQueue = (int)RenderQueue.Transparent;

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material CreateLavaMaterial()
    {
        Material material = CreateMaterial("World_Lava");
        Texture2D lavaTexture = LoadTexture("Lava.png");

        SetColorTexture(material, lavaTexture, Color.white, 0.1f);
        SetGlow(material, lavaTexture, Color.white * 1.8f);

        EditorUtility.SetDirty(material);
        return material;
    }

    private static Material CreateSeaFloorMaterial()
    {
        Material material = CreateMaterial("Sea_Floor");

        SetColorTexture(material, null, new Color(0.21f, 0.39f, 0.47f), 0f);

        EditorUtility.SetDirty(material);
        return material;
    }

    // ============================================================ Prefabs

    private static void CreateAllPrefabs()
    {
        prefabs = new Dictionary<string, GameObject>();

        List<ModelInfo> models = new List<ModelInfo>();

        foreach (string[] row in ReadTable("World_Models.csv"))
        {
            ModelInfo model = new ModelInfo();

            model.name = row[0];
            model.fileName = row[1];
            model.lodCount = int.Parse(row[2]);
            model.colliderType = row[3];
            model.trunkRadius = ReadNumber(row[4]);
            model.height = ReadNumber(row[5]);
            model.harvestMaterial = row[6];
            model.harvestHits = int.Parse(row[7]);
            model.hideSize = ReadNumber(row[8]);

            models.Add(model);
        }

        // Pinnar och stenar måste finnas först, eftersom träd och klippblock släpper dem
        foreach (ModelInfo model in models)
        {
            if (model.name.StartsWith("Pickup_"))
            {
                CreatePrefab(model);
            }
        }

        foreach (ModelInfo model in models)
        {
            if (!model.name.StartsWith("Pickup_"))
            {
                CreatePrefab(model);
            }
        }
    }

    private static Transform FindModelPart(ModelInfo model, int lodNumber)
    {
        string path = rootFolder + "Models/" + model.fileName + ".fbx";
        GameObject modelFile = AssetDatabase.LoadAssetAtPath<GameObject>(path);

        if (modelFile == null)
        {
            return null;
        }

        return modelFile.transform.Find(model.name + "_L" + lodNumber);
    }

    private static void CreatePrefab(ModelInfo model)
    {
        string folderName = model.fileName.Replace("Kit_", "");
        string folder = "Prefabs/" + folderName;

        if (!AssetDatabase.IsValidFolder(rootFolder + folder))
        {
            AssetDatabase.CreateFolder(rootFolder + "Prefabs", folderName);
        }

        // Finns prefaben redan används den som den är, så att dina egna ändringar är kvar
        string prefabPath = rootFolder + folder + "/" + model.name + ".prefab";
        GameObject oldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        if (oldPrefab != null)
        {
            prefabs[model.name] = oldPrefab;
            return;
        }

        GameObject root = new GameObject(model.name);
        bool isGroundPlant = model.fileName == "Kit_Ground_Plants";
        // Stormens delar rör sig hela tiden, så de ska inte kasta skuggor
        bool isCloud = model.name.StartsWith("Cloud_") || model.name.StartsWith("Storm_Wall") || model.name.StartsWith("Storm_Band") || model.name.StartsWith("Storm_Funnel") || model.name.StartsWith("Storm_Twister") || model.name.StartsWith("Storm_Gate");

        Mesh[] meshes = new Mesh[model.lodCount];
        LOD[] lods = new LOD[model.lodCount];

        for (int lodNumber = 0; lodNumber < model.lodCount; lodNumber++)
        {
            Transform part = FindModelPart(model, lodNumber);

            if (part == null)
            {
                Debug.LogWarning("Hittar inte modellen " + model.name + "_L" + lodNumber);
                Object.DestroyImmediate(root);
                return;
            }

            meshes[lodNumber] = part.GetComponent<MeshFilter>().sharedMesh;

            // Gräs och blommor ska ha modellen direkt på prefaben, annars kan marken inte använda dem
            GameObject target = root;

            if (!isGroundPlant)
            {
                target = new GameObject("LOD" + lodNumber);
                target.transform.SetParent(root.transform, false);
                target.transform.localPosition = part.localPosition;
                target.transform.localRotation = part.localRotation;
                target.transform.localScale = part.localScale;
            }
            else if (lodNumber > 0)
            {
                continue;
            }

            target.AddComponent<MeshFilter>().sharedMesh = meshes[lodNumber];

            MeshRenderer meshRenderer = target.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = paletteMaterial;

            if (isCloud || isGroundPlant)
            {
                meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            lods[lodNumber] = new LOD(GetLodSize(model, lodNumber), new Renderer[] { meshRenderer });
        }

        if (!isGroundPlant)
        {
            LODGroup lodGroup = root.AddComponent<LODGroup>();
            lodGroup.SetLODs(lods);
            lodGroup.RecalculateBounds();

            AddCollider(root, model, meshes);
            AddHarvestable(root, model);
            AddFireLight(root, model);
        }

        prefabs[model.name] = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

        Object.DestroyImmediate(root);
    }

    // Hur stor modellen måste vara på skärmen för att en viss detaljnivå ska visas (1 = hela skärmen)
    private static float GetLodSize(ModelInfo model, int lodNumber)
    {
        bool isLastLod = lodNumber == model.lodCount - 1;

        if (isLastLod)
        {
            return model.hideSize;
        }

        if (model.name == "World_Tree")
        {
            return lodNumber == 0 ? 0.9f : 0.35f;
        }

        return lodNumber == 0 ? 0.25f : 0.08f;
    }

    private static void AddCollider(GameObject root, ModelInfo model, Mesh[] meshes)
    {
        if (model.colliderType == "Trunk")
        {
            // Bara stammen är hård, så att man kan gå under kronan
            CapsuleCollider trunk = root.AddComponent<CapsuleCollider>();
            float trunkHeight = Mathf.Min(model.height, 6f);

            trunk.radius = model.trunkRadius;
            trunk.height = trunkHeight;
            trunk.center = new Vector3(0f, trunkHeight / 2f, 0f);
        }
        else if (model.colliderType.StartsWith("Mesh"))
        {
            // Siffran sist säger vilken detaljnivå som används som kollision
            int wantedLod = int.Parse(model.colliderType.Substring(4));
            int lodNumber = Mathf.Min(wantedLod, meshes.Length - 1);

            MeshCollider meshCollider = root.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = meshes[lodNumber];
        }
    }

    private static void AddHarvestable(GameObject root, ModelInfo model)
    {
        if (model.harvestMaterial == "")
        {
            return;
        }

        Harvestable harvestable = root.AddComponent<Harvestable>();
        harvestable.materialName = model.harvestMaterial;
        harvestable.hitsLeft = model.harvestHits;

        string pickupName = model.harvestMaterial == "Wood" ? "Pickup_Sticks" : "Pickup_Stones";

        if (prefabs.ContainsKey(pickupName))
        {
            harvestable.pickupPrefab = prefabs[pickupName];
        }
    }

    // Brasor, facklor och eldfat lyser upp lite runt sig
    private static void AddFireLight(GameObject root, ModelInfo model)
    {
        bool isFire = model.name == "Camp_Fire" || model.name == "Camp_Torch" || model.name == "Fire_Brazier";

        if (!isFire)
        {
            return;
        }

        GameObject lightObject = new GameObject("Fire_Light");
        lightObject.transform.SetParent(root.transform, false);
        lightObject.transform.localPosition = new Vector3(0f, model.height + 0.3f, 0f);

        Light fireLight = lightObject.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1f, 0.62f, 0.28f);
        fireLight.range = 9f;
        fireLight.intensity = projectUsesUrp ? 12f : 1.6f;

        AddFlames(root, model.name);
    }

    // Riktiga lågor. FireSpawner letar upp FirePoint när spelet startar
    private static void AddFlames(GameObject root, string modelName)
    {
        float fireHeight = 0.12f;
        float fireSize = 1.75f;

        if (modelName == "Camp_Torch")
        {
            fireHeight = 2.05f;
            fireSize = 0.8f;
        }
        else if (modelName == "Fire_Brazier")
        {
            fireHeight = 2.7f;
            fireSize = 2.6f;
        }

        GameObject firePoint = new GameObject("FirePoint_Big_1");
        firePoint.transform.SetParent(root.transform, false);
        firePoint.transform.localPosition = new Vector3(0f, fireHeight, 0f);

        PrefabBuilder.AddFireSpawner(root, fireSize, 0.4f, fireSize * 0.1f, 0.5f);
    }

    // ============================================================ Marken

    private static void CreateTerrain(Transform world)
    {
        // Varje bygge får en egen mark, så att en äldre scen inte går sönder
        string terrainPath = AssetDatabase.GenerateUniqueAssetPath(rootFolder + "Generated/World_Terrain.asset");
        string layerPath = AssetDatabase.GenerateUniqueAssetPath(rootFolder + "Generated/World_Ground.terrainlayer");
        string materialPath = AssetDatabase.GenerateUniqueAssetPath(rootFolder + "Generated/World_Terrain.mat");

        TerrainData terrainData = new TerrainData();
        terrainData.heightmapResolution = HeightMapSize;
        terrainData.size = new Vector3(WorldSize, HighestHeight - LowestHeight, WorldSize);
        terrainData.baseMapResolution = 2048;
        terrainData.alphamapResolution = 16;
        terrainData.SetDetailResolution(DetailMapSize, 32);
        AssetDatabase.CreateAsset(terrainData, terrainPath);

        terrainData.SetHeights(0, 0, ReadHeights());

        // En enda stor bild täcker hela ön
        TerrainLayer groundLayer = new TerrainLayer();
        groundLayer.diffuseTexture = LoadTexture("World_Ground.jpg");
        groundLayer.tileSize = new Vector2(WorldSize, WorldSize);
        groundLayer.smoothness = 0f;
        groundLayer.metallic = 0f;
        AssetDatabase.CreateAsset(groundLayer, layerPath);
        terrainData.terrainLayers = new TerrainLayer[] { groundLayer };

        AddGrassAndFlowers(terrainData);

        GameObject terrainObject = Terrain.CreateTerrainGameObject(terrainData);
        terrainObject.name = "Ground";
        terrainObject.transform.SetParent(world, false);
        terrainObject.transform.position = new Vector3(0f, LowestHeight, 0f);

        Shader terrainShader = Shader.Find(projectUsesUrp ? "Universal Render Pipeline/Terrain/Lit" : "Nature/Terrain/Standard");
        Material terrainMaterial = new Material(terrainShader);
        AssetDatabase.CreateAsset(terrainMaterial, materialPath);

        Terrain terrain = terrainObject.GetComponent<Terrain>();
        terrain.materialTemplate = terrainMaterial;
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 6f;
        terrain.basemapDistance = 3000f;

        SetGrassSettings(terrain);

        EditorUtility.SetDirty(terrainData);
    }

    private static float[,] ReadHeights()
    {
        byte[] bytes = File.ReadAllBytes(rootFolder + "Data/World_Height.bytes");
        float[,] heights = new float[HeightMapSize, HeightMapSize];
        int byteNumber = 0;

        for (int z = 0; z < HeightMapSize; z++)
        {
            for (int x = 0; x < HeightMapSize; x++)
            {
                // Varje höjd är två byte, alltså ett tal mellan 0 och 65535
                int value = bytes[byteNumber] + bytes[byteNumber + 1] * 256;

                heights[z, x] = value / 65535f;
                byteNumber += 2;
            }
        }

        return heights;
    }

    // Lägger ut allt gräs och alla blommor. Det gamla gräset på marken byts ut
    private static void AddGrassAndFlowers(TerrainData terrainData)
    {
        string[] plantNames =
        {
            "Meadow_Grass_1",
            "Meadow_Grass_2",
            "Forest_Grass_1",
            "Forest_Grass_2",
            "Meadow_Wheat",
            "Meadow_Daisies",
            "Meadow_Leaves",
            "Meadow_Lupin",
            "Flowers_Blue",
            "Flowers_Red"
        };

        List<DetailPrototype> plants = new List<DetailPrototype>();
        List<int[,]> plantMaps = new List<int[,]>();

        foreach (string plantName in plantNames)
        {
            if (!prefabs.ContainsKey(plantName))
            {
                continue;
            }

            DetailPrototype plant = new DetailPrototype();
            plant.prototype = prefabs[plantName];
            plant.usePrototypeMesh = true;
            plant.renderMode = DetailRenderMode.VertexLit;
            plant.useInstancing = true;
            plant.useDensityScaling = true;
            plant.minWidth = 0.8f;
            plant.maxWidth = 1.25f;
            plant.minHeight = 0.8f;
            plant.maxHeight = 1.2f;
            plant.healthyColor = Color.white;
            plant.dryColor = Color.white;

            // Gräset lutar med marken, så att det inte svävar i backar
            plant.alignToGround = 1f;

            plants.Add(plant);
            plantMaps.Add(ReadPlantMap(plantName));
        }

        // Små rutor (20 meter) gör att bara det gräs som syns behöver ritas
        terrainData.SetDetailResolution(DetailMapSize, 8);
        terrainData.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
        terrainData.detailPrototypes = plants.ToArray();

        for (int plantNumber = 0; plantNumber < plantMaps.Count; plantNumber++)
        {
            terrainData.SetDetailLayer(0, 0, plantNumber, plantMaps[plantNumber]);
        }
    }

    // Går spelet långsamt? Sänk de här två på marken i scenen (Ground > Terrain > Settings)
    private static void SetGrassSettings(Terrain terrain)
    {
        terrain.detailObjectDistance = 72f;
        terrain.detailObjectDensity = 1f;
    }

    // Gräset har ett eget material, eftersom stråna tonar från mörkt till ljust och vajar i vinden
    private static void CreateMeadowPrefabs()
    {
        string[] plantNames =
        {
            "Meadow_Grass_1",
            "Meadow_Grass_2",
            "Forest_Grass_1",
            "Forest_Grass_2",
            "Meadow_Wheat",
            "Meadow_Daisies",
            "Meadow_Leaves",
            "Meadow_Lupin"
        };

        GameObject modelFile = AssetDatabase.LoadAssetAtPath<GameObject>(rootFolder + "Models/Kit_Ground_Plants_2.fbx");

        if (modelFile == null)
        {
            Debug.LogWarning("Hittar inte Kit_Ground_Plants_2.fbx, så det nya gräset kan inte läggas ut.");
            return;
        }

        Material meadowMaterial = CreateMeadowMaterial();

        if (!AssetDatabase.IsValidFolder(rootFolder + "Prefabs/Ground_Plants"))
        {
            AssetDatabase.CreateFolder(rootFolder + "Prefabs", "Ground_Plants");
        }

        foreach (string plantName in plantNames)
        {
            Transform plantModel = modelFile.transform.Find(plantName);

            if (plantModel == null)
            {
                Debug.LogWarning("Hittar inte modellen " + plantName);
                continue;
            }

            GameObject plant = new GameObject(plantName);
            plant.AddComponent<MeshFilter>().sharedMesh = plantModel.GetComponent<MeshFilter>().sharedMesh;

            MeshRenderer meshRenderer = plant.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = meadowMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;

            string prefabPath = rootFolder + "Prefabs/Ground_Plants/" + plantName + ".prefab";
            prefabs[plantName] = PrefabUtility.SaveAsPrefabAsset(plant, prefabPath);

            Object.DestroyImmediate(plant);
        }
    }

    private static Material CreateMeadowMaterial()
    {
        PrepareMeadowTexture();

        Texture2D colors = LoadTexture("Meadow_Colors.png");
        Material material = CreateMaterial("World_Meadow");

        SetColorTexture(material, colors, Color.white, 0f);

        // Stråna ska synas från båda håll
        material.SetFloat("_Cull", 0f);
        material.doubleSidedGI = true;

        Shader windShader = AssetDatabase.LoadAssetAtPath<Shader>(rootFolder + "Shaders/Meadow_Grass.shader");

        if (projectUsesUrp && windShader != null)
        {
            Shader standardShader = material.shader;

            material.shader = windShader;
            material.SetTexture("_BaseMap", colors);

            // Fungerar inte vinden på den här datorn används det vanliga materialet i stället
            for (int passNumber = 0; passNumber < material.passCount; passNumber++)
            {
                ShaderUtil.CompilePass(material, passNumber, true);
            }

            if (ShaderUtil.ShaderHasError(windShader))
            {
                Debug.LogWarning("Withered Wilds: vinden i gräset fungerar inte här, så gräset står stilla.");
                material.shader = standardShader;
            }
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static void PrepareMeadowTexture()
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(rootFolder + "Textures/Meadow_Colors.png");

        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        importer.SaveAndReimport();
    }

    private static int[,] ReadPlantMap(string plantName)
    {
        byte[] bytes = File.ReadAllBytes(rootFolder + "Data/Detail_" + plantName + ".bytes");
        int[,] plantMap = new int[DetailMapSize, DetailMapSize];

        for (int z = 0; z < DetailMapSize; z++)
        {
            for (int x = 0; x < DetailMapSize; x++)
            {
                plantMap[z, x] = bytes[z * DetailMapSize + x];
            }
        }

        return plantMap;
    }

    // ============================================================ Träd, stenar och byggnader

    private static void PlaceEverything(Transform world)
    {
        Transform landmarks = CreateGroup("Landmarks", world);
        Transform trees = CreateGroup("Trees", world);
        Transform smallThings = CreateGroup("Rocks_And_Bushes", world);
        Transform gate = CreateGroup("World_Tree_Gate", world);

        Dictionary<string, Transform> chunks = new Dictionary<string, Transform>();
        List<string[]> rows = ReadTable("World_Placement.csv");

        for (int rowNumber = 0; rowNumber < rows.Count; rowNumber++)
        {
            string[] row = rows[rowNumber];

            if (rowNumber % 500 == 0)
            {
                ShowProgress("Ställer ut sak " + rowNumber + " av " + rows.Count, 0.5f + 0.38f * rowNumber / rows.Count);
            }

            string modelName = row[0];
            string groupName = row[1];
            string biomeName = row[2];
            Vector3 position = new Vector3(ReadNumber(row[3]), ReadNumber(row[4]), ReadNumber(row[5]));
            float rotation = ReadNumber(row[6]);
            float scale = ReadNumber(row[7]);

            Transform parent;

            if (modelName == "Tree_Gate" || modelName.StartsWith("Gate_"))
            {
                // Portens delar samlas på ett eget ställe
                parent = gate;
            }
            else if (groupName == "Landmarks")
            {
                // Byggnader, broar, statyer och boss-stenar sorteras efter område
                parent = GetChunk(chunks, landmarks, biomeName, Vector3.zero);
            }
            else
            {
                // Resten delas upp i rutor, så att det som är långt bort kan gömmas
                bool isTree = modelName.Contains("Pine") || groupName == "Trees";
                int chunkX = Mathf.FloorToInt(position.x / ChunkSize);
                int chunkZ = Mathf.FloorToInt(position.z / ChunkSize);
                string chunkName = "Chunk_" + chunkX + "_" + chunkZ;
                Vector3 chunkCenter = new Vector3((chunkX + 0.5f) * ChunkSize, position.y, (chunkZ + 0.5f) * ChunkSize);

                parent = GetChunk(chunks, isTree ? trees : smallThings, chunkName, chunkCenter);
            }

            if (modelName == "Treasure_Chest")
            {
                PlaceTreasureChest(parent, position, rotation, scale);
                continue;
            }

            GameObject placedObject = PlacePrefab(modelName, parent, position, rotation, scale);

            if (modelName == "Storm_Pylon" && placedObject != null)
            {
                AddPylonSpark(placedObject);
            }

            if (modelName == "Coast_Lighthouse")
            {
                AddLighthouseLight(placedObject.transform);
            }
        }

        trees.gameObject.AddComponent<HideFarChunks>().viewDistance = 950f;
        smallThings.gameObject.AddComponent<HideFarChunks>().viewDistance = 320f;

        SetUpTreeGate(gate);
    }

    // Byter gräset på marken i en värld som redan är byggd
    private static void UpdateGrass(Transform world)
    {
        Transform ground = world.Find("Ground");

        if (ground == null)
        {
            Debug.LogWarning("Withered Wilds: hittar inte marken (Ground), så gräset byttes inte.");
            return;
        }

        Terrain terrain = ground.GetComponent<Terrain>();

        AddGrassAndFlowers(terrain.terrainData);
        SetGrassSettings(terrain);

        terrain.Flush();

        EditorUtility.SetDirty(terrain);
        EditorUtility.SetDirty(terrain.terrainData);
    }

    // ============================================================ Muren runt världsträdet

    // Höga stenar runt hela kratern, så att porten är enda vägen in till trädet
    private static void CreateTreeWall(Transform world)
    {
        // Finns det redan en mur tas den bort först, så att det inte blir två
        Transform oldWall = world.Find("Tree_Wall");

        if (oldWall != null)
        {
            Object.DestroyImmediate(oldWall.gameObject);
        }

        Transform treeWall = CreateGroup("Tree_Wall", world);

        foreach (string[] row in ReadTable("World_Tree_Wall.csv"))
        {
            string modelName = row[0];
            Vector3 position = new Vector3(ReadNumber(row[1]), ReadNumber(row[2]), ReadNumber(row[3]));
            float rotation = ReadNumber(row[4]);
            float scale = ReadNumber(row[5]);

            PlacePrefab(modelName, treeWall, position, rotation, scale);
        }

        List<Vector3> wallLine = ReadWallLine();

        AddInvisibleWall(treeWall, wallLine);
        HideThingsInsideWall(world, wallLine);
    }

    // Punkterna som muren följer, från portens ena sida till den andra
    private static List<Vector3> ReadWallLine()
    {
        List<Vector3> wallLine = new List<Vector3>();

        foreach (string[] row in ReadTable("World_Tree_Wall_Line.csv"))
        {
            wallLine.Add(new Vector3(ReadNumber(row[0]), ReadNumber(row[1]), ReadNumber(row[2])));
        }

        return wallLine;
    }

    // Osynliga väggar inne i stenarna, så att det inte går att hoppa sig över någonstans
    private static void AddInvisibleWall(Transform treeWall, List<Vector3> wallLine)
    {
        Transform invisibleWall = CreateGroup("Invisible_Wall", treeWall);

        float wallHeight = 240f;
        float wallThickness = 4f;

        for (int pointNumber = 0; pointNumber < wallLine.Count - 1; pointNumber++)
        {
            Vector3 startPoint = wallLine[pointNumber];
            Vector3 endPoint = wallLine[pointNumber + 1];

            Vector3 direction = endPoint - startPoint;
            direction.y = 0f;

            Transform wallPart = CreateGroup("Wall_Part_" + pointNumber, invisibleWall);
            wallPart.position = (startPoint + endPoint) / 2f;
            wallPart.rotation = Quaternion.LookRotation(direction);

            BoxCollider wallCollider = wallPart.gameObject.AddComponent<BoxCollider>();
            wallCollider.size = new Vector3(wallThickness, wallHeight, direction.magnitude + wallThickness);
            wallCollider.center = new Vector3(0f, wallHeight / 2f - 40f, 0f);
        }
    }

    // Träd och stenar som skulle stå mitt inne i muren göms. De tas inte bort
    private static void HideThingsInsideWall(Transform world, List<Vector3> wallLine)
    {
        string[] groupNames = { "Landmarks", "Trees", "Rocks_And_Bushes" };

        foreach (string groupName in groupNames)
        {
            Transform group = world.Find(groupName);

            if (group == null)
            {
                continue;
            }

            foreach (Transform chunk in group)
            {
                foreach (Transform thing in chunk)
                {
                    if (DistanceToWall(thing.position, wallLine) < 9f)
                    {
                        thing.gameObject.SetActive(false);
                    }
                }
            }
        }
    }

    // Kortaste avståndet på marken mellan en punkt och muren
    private static float DistanceToWall(Vector3 position, List<Vector3> wallLine)
    {
        float shortestDistance = float.MaxValue;
        Vector2 point = new Vector2(position.x, position.z);

        for (int pointNumber = 0; pointNumber < wallLine.Count - 1; pointNumber++)
        {
            Vector2 startPoint = new Vector2(wallLine[pointNumber].x, wallLine[pointNumber].z);
            Vector2 endPoint = new Vector2(wallLine[pointNumber + 1].x, wallLine[pointNumber + 1].z);
            Vector2 direction = endPoint - startPoint;

            // Hur långt längs väggbiten den närmaste punkten ligger (0 = början, 1 = slutet)
            float amount = Mathf.Clamp01(Vector2.Dot(point - startPoint, direction) / direction.sqrMagnitude);
            Vector2 closestPoint = startPoint + direction * amount;

            float distance = Vector2.Distance(point, closestPoint);

            if (distance < shortestDistance)
            {
                shortestDistance = distance;
            }
        }

        return shortestDistance;
    }

    // Kistan har en stängd och en öppen modell. Skriptet TreasureChest byter mellan dem
    private static void PlaceTreasureChest(Transform parent, Vector3 position, float rotation, float scale)
    {
        Transform chest = CreateGroup("Treasure_Chest", parent);

        GameObject closedModel = PlacePrefab("Treasure_Chest", chest, position, rotation, scale);
        GameObject openModel = PlacePrefab("Treasure_Chest_Open", chest, position, rotation, scale);

        chest.position = position;
        closedModel.transform.position = position;
        openModel.transform.position = position;
        openModel.SetActive(false);

        SphereCollider trigger = chest.gameObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 2f;

        TreasureChest treasureChest = chest.gameObject.AddComponent<TreasureChest>();
        treasureChest.closedModel = closedModel;
        treasureChest.openModel = openModel;
        treasureChest.openSound = FindSound("Chest_Open");
    }

    // Två ljuskäglor som sveper runt över havet
    private static void AddLighthouseLight(Transform lighthouse)
    {
        Transform lamp = CreateGroup("Lamp", lighthouse);
        lamp.localPosition = new Vector3(0f, 20.8f, 0f);
        lamp.gameObject.AddComponent<SlowSpin>().degreesPerSecond = 22f;

        for (int beamNumber = 0; beamNumber < 2; beamNumber++)
        {
            Transform beam = CreateGroup("Beam_" + (beamNumber + 1), lamp);
            beam.localRotation = Quaternion.Euler(8f, beamNumber * 180f, 0f);

            Light spotLight = beam.gameObject.AddComponent<Light>();
            spotLight.type = LightType.Spot;
            spotLight.color = new Color(1f, 0.88f, 0.60f);
            spotLight.spotAngle = 24f;
            spotLight.range = 130f;
            spotLight.intensity = projectUsesUrp ? 900f : 3f;
        }
    }

    // ============================================================ Porten till världsträdet

    private static void SetUpTreeGate(Transform gate)
    {
        string[] elementNames = { "Ground", "Water", "Fire", "Ice", "Electric" };

        TreeGate treeGate = gate.gameObject.AddComponent<TreeGate>();

        treeGate.litSeals = new GameObject[elementNames.Length];
        treeGate.darkSeals = new GameObject[elementNames.Length];
        treeGate.poisonRoots = new GameObject[elementNames.Length];

        for (int elementNumber = 0; elementNumber < elementNames.Length; elementNumber++)
        {
            string elementName = elementNames[elementNumber];

            treeGate.litSeals[elementNumber] = FindGatePart(gate, "Gate_Seal_" + elementName + "_On");
            treeGate.darkSeals[elementNumber] = FindGatePart(gate, "Gate_Seal_" + elementName + "_Off");
            treeGate.poisonRoots[elementNumber] = FindGatePart(gate, "Gate_Root_" + elementName);

            // De slocknade sigillen är gömda från början
            treeGate.darkSeals[elementNumber].SetActive(false);
        }

        treeGate.poisonHeart = FindGatePart(gate, "Gate_Heart");
        treeGate.leftDoor = FindGatePart(gate, "Gate_Door_Left").transform;
        treeGate.rightDoor = FindGatePart(gate, "Gate_Door_Right").transform;

        treeGate.sealBrokenSound = FindSound("Seal_Broken");
        treeGate.gateOpenSound = FindSound("Gate_Open");
    }

    private static GameObject FindGatePart(Transform gate, string partName)
    {
        return gate.Find(partName).gameObject;
    }

    // Letar upp ett ljud i projektet. Finns det inte blir rutan bara tom
    private static AudioClip FindSound(string soundName)
    {
        foreach (string guid in AssetDatabase.FindAssets(soundName + " t:AudioClip"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (Path.GetFileNameWithoutExtension(path) == soundName)
            {
                return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
        }

        return null;
    }

    private static AudioClip[] FindSounds(string soundName, int amount)
    {
        List<AudioClip> sounds = new List<AudioClip>();

        for (int soundNumber = 1; soundNumber <= amount; soundNumber++)
        {
            AudioClip sound = FindSound(soundName + "_" + soundNumber);

            if (sound != null)
            {
                sounds.Add(sound);
            }
        }

        return sounds.ToArray();
    }

    private static Transform CreateGroup(string groupName, Transform parent)
    {
        GameObject group = new GameObject(groupName);
        group.transform.SetParent(parent, false);
        return group.transform;
    }

    private static Transform GetChunk(Dictionary<string, Transform> chunks, Transform parent, string chunkName, Vector3 center)
    {
        string key = parent.name + "/" + chunkName;

        if (!chunks.ContainsKey(key))
        {
            Transform chunk = CreateGroup(chunkName, parent);
            chunk.position = center;
            chunks[key] = chunk;
        }

        return chunks[key];
    }

    private static GameObject PlacePrefab(string modelName, Transform parent, Vector3 position, float rotation, float scale)
    {
        if (!prefabs.ContainsKey(modelName))
        {
            return null;
        }

        GameObject placedObject = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[modelName], parent);
        placedObject.transform.position = position;
        placedObject.transform.rotation = Quaternion.Euler(0f, rotation, 0f);
        placedObject.transform.localScale = Vector3.one * scale;
        return placedObject;
    }

    // ============================================================ Vatten och lava

    private static void CreateWaterAndLava(Transform world)
    {
        Transform liquids = CreateGroup("Water_And_Lava", world);
        Vector3 worldCenter = new Vector3(WorldSize / 2f, 0f, WorldSize / 2f);

        // Havet är en stor platta
        GameObject sea = CreatePlane("Sea", liquids, worldCenter, CreateWaterMaterial("Water_Sea", 375f));
        sea.AddComponent<FlowingTexture>().flowSpeed = new Vector2(0.02f, 0.012f);

        // Botten i samma färg som havet runt ön, så att man inte ser himlen genom vattnet
        CreatePlane("Sea_Floor", liquids, worldCenter + Vector3.up * (LowestHeight + 0.5f), CreateSeaFloorMaterial());

        // Sjöar, floder och lava kommer från en egen modell
        GameObject liquidFile = AssetDatabase.LoadAssetAtPath<GameObject>(rootFolder + "Models/World_Liquids.fbx");

        CreateLiquid(liquidFile, "World_Water", liquids, worldCenter, CreateWaterMaterial("Water_Lakes", 1f), new Vector2(0.02f, 0.012f));
        CreateLiquid(liquidFile, "World_Lava", liquids, worldCenter, CreateLavaMaterial(), new Vector2(0.008f, 0.014f));
    }

    private static GameObject CreatePlane(string planeName, Transform parent, Vector3 position, Material material)
    {
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = planeName;
        plane.transform.SetParent(parent, false);
        plane.transform.position = position;
        plane.transform.localScale = new Vector3(900f, 1f, 900f);

        // Spelaren ska inte kunna gå på vattnet
        Object.DestroyImmediate(plane.GetComponent<Collider>());

        MeshRenderer meshRenderer = plane.GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        return plane;
    }

    private static void CreateLiquid(GameObject liquidFile, string partName, Transform parent, Vector3 position, Material material, Vector2 flowSpeed)
    {
        Transform part = liquidFile.transform.Find(partName);

        GameObject liquid = new GameObject(partName);
        liquid.transform.SetParent(parent, false);
        liquid.transform.position = position;

        // Modellerna är vända 180 grader jämfört med Unity
        liquid.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * part.localRotation;
        liquid.transform.localScale = part.localScale;

        liquid.AddComponent<MeshFilter>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;

        MeshRenderer meshRenderer = liquid.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;

        liquid.AddComponent<FlowingTexture>().flowSpeed = flowSpeed;
    }

    // ============================================================ Moln och storm

    private static void CreateSky(Transform world)
    {
        Transform sky = CreateGroup("Sky", world);
        Transform whiteClouds = CreateGroup("White_Clouds", sky);
        Transform ashClouds = CreateGroup("Volcano_Ash", sky);
        Transform storm = CreateGroup("Storm", sky);
        Transform stormClouds = CreateGroup("Storm_Clouds", storm);
        Transform stillStormClouds = CreateGroup("Storm_Still_Clouds", storm);
        Transform warningClouds = CreateGroup("Storm_Warning_Clouds", sky);

        storm.position = new Vector3(575f, 112f, 1635f);

        // Molnen snurrar runt orkanens öga. De når aldrig så långt att de skymmer världsträdet från utsikten
        stormClouds.position = new Vector3(575f, 112f, 1635f);

        foreach (string[] row in ReadTable("World_Clouds.csv"))
        {
            Vector3 position = new Vector3(ReadNumber(row[2]), ReadNumber(row[3]), ReadNumber(row[4]));
            Transform parent = whiteClouds;

            if (row[1] == "Storm")
            {
                parent = stormClouds;
            }
            else if (row[1] == "Storm_Still")
            {
                // Det stora platta molntäcket på andra sidan från trädet. Det ligger still
                parent = stillStormClouds;
            }
            else if (row[1] == "Warning")
            {
                // De mörka molnen över vägen mot stormen
                parent = warningClouds;
            }
            else if (row[1] == "Ash")
            {
                parent = ashClouds;
            }

            PlacePrefab(row[0], parent, position, ReadNumber(row[5]), ReadNumber(row[6]));
        }

        whiteClouds.gameObject.AddComponent<CloudDrift>();
        stormClouds.gameObject.AddComponent<SlowSpin>();

        AddLightning(storm.gameObject, 160f, 420f, 1.5f, 5f, 900f);
        CreateTwisters(storm);

        // Blixtar tidigt på vägen mot stormen, så att spelaren förstår att det är farligt
        Transform stormWarning = CreateGroup("Storm_Warning", sky);
        stormWarning.position = new Vector3(790f, 26f, 1090f);

        AddLightning(stormWarning.gameObject, 55f, 260f, 2.5f, 7f, 330f);
    }

    private static void AddLightning(GameObject stormObject, float stormRadius, float lightRange, float shortestWait, float longestWait, float activeDistance)
    {
        // Ljuset som blinkar när blixten slår ner
        GameObject flashObject = new GameObject("Lightning_Flash");
        flashObject.transform.SetParent(stormObject.transform, false);
        flashObject.transform.localPosition = new Vector3(0f, 90f, 0f);

        Light flashLight = flashObject.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.range = lightRange;
        flashLight.intensity = 0f;
        flashLight.color = new Color(1f, 0.95f, 0.75f);

        LightningStorm lightningStorm = stormObject.AddComponent<LightningStorm>();
        lightningStorm.flashLight = flashLight;
        lightningStorm.flashIntensity = projectUsesUrp ? 20000f : 6f;
        lightningStorm.boltPrefabs = new GameObject[] { prefabs["Storm_Bolt_1"], prefabs["Storm_Bolt_2"] };
        lightningStorm.stormRadius = stormRadius;
        lightningStorm.shortestWait = shortestWait;
        lightningStorm.longestWait = longestWait;
        lightningStorm.activeDistance = activeDistance;
        lightningStorm.thunderSounds = FindSounds("Thunder_Near", 3);
    }

    // ============================================================ Regn, snö, glöd och sporer

    private static void CreateWeather(Transform world)
    {
        Transform weather = CreateGroup("Weather", world);

        // namn, mitten, radie, höjd, fart, hur många per sekund, livslängd, storlek, hur utdragna, färg
        CreateWeatherParticles("Rain", weather, new Vector3(620f, 0f, 1620f), 330f, 14f, new Vector3(5f, -24f, -2f), 1100f, 0.9f, 0.03f, 22f, new Color(0.70f, 0.78f, 0.92f, 0.45f));
        // Mitt i orkanens öga regnar det inte
        BiomeWeather rain = weather.Find("Rain").GetComponent<BiomeWeather>();
        rain.calmCenter = new Vector3(575f, 112f, 1635f);
        rain.calmRadius = 90f;

        CreateWeatherParticles("Snow", weather, new Vector3(1460f, 0f, 2005f), 480f, 9f, new Vector3(1.2f, -1.8f, -0.6f), 260f, 7f, 0.08f, 1f, new Color(1f, 1f, 1f, 0.9f));
        CreateWeatherParticles("Embers", weather, new Vector3(2100f, 0f, 1560f), 390f, 0f, new Vector3(0.7f, 1.2f, 0.4f), 55f, 5f, 0.06f, 1f, new Color(1f, 0.45f, 0.12f, 1f));
        CreateWeatherParticles("Spores", weather, new Vector3(1300f, 0f, 1310f), 330f, 2f, new Vector3(0.2f, 0.15f, 0.1f), 45f, 7f, 0.07f, 1f, new Color(0.70f, 0.42f, 1f, 0.9f));
    }

    private static void CreateWeatherParticles(string weatherName, Transform parent, Vector3 center, float radius, float height, Vector3 speed, float amountPerSecond, float lifetime, float size, float stretch, Color color)
    {
        GameObject weatherObject = new GameObject(weatherName);
        weatherObject.transform.SetParent(parent, false);

        ParticleSystem particles = weatherObject.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = size;
        main.startColor = color;
        main.maxParticles = 3000;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = amountPerSecond;

        // Partiklarna börjar i en stor låda runt spelaren
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(44f, height > 5f ? 1f : 6f, 44f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = speed.x;
        velocity.y = speed.y;
        velocity.z = speed.z;

        ParticleSystemRenderer particleRenderer = weatherObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = CreateParticleMaterial();
        particleRenderer.shadowCastingMode = ShadowCastingMode.Off;

        if (stretch > 1f)
        {
            particleRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            particleRenderer.lengthScale = stretch;
            particleRenderer.velocityScale = 0f;
        }

        BiomeWeather biomeWeather = weatherObject.AddComponent<BiomeWeather>();
        biomeWeather.weatherParticles = particles;
        biomeWeather.biomeCenter = center;
        biomeWeather.biomeRadius = radius;
        biomeWeather.heightAbovePlayer = height;
    }

    private static Material CreateParticleMaterial()
    {
        string path = rootFolder + "Materials/Weather_Particles.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            // Den här shadern finns både i URP och i vanliga Unity
            material = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(material, path);
        }

        return material;
    }

    // ============================================================ Norrskenet och sista bossens arena

    private static void CreateAurora(Transform world)
    {
        GameObject auroraPrefab = PackageFiles.LoadPrefab("Aurora/Prefabs/Poison_Aurora.prefab");

        if (auroraPrefab == null)
        {
            return;
        }

        // Samma plats och storlek som världsträdet
        GameObject aurora = (GameObject)PrefabUtility.InstantiatePrefab(auroraPrefab, world);
        aurora.transform.position = new Vector3(1300f, 11.6f, 1310f);
        aurora.transform.localScale = Vector3.one * 1.7f;
    }

    // Arenan ligger långt under ön. Man kommer dit genom att gå in i världsträdet
    private static void CreateFinalArena(Transform world)
    {
        GameObject arenaPrefab = PackageFiles.LoadPrefab("Arena/Prefabs/Boss_Arena.prefab");
        GameObject bossPrefab = PackageFiles.LoadPrefab("Boss/Prefabs/Poison_Lindworm.prefab");
        GameObject warningPrefab = PackageFiles.LoadPrefab("Boss/Prefabs/Warning_Circle.prefab");

        if (arenaPrefab == null || bossPrefab == null || warningPrefab == null)
        {
            Debug.LogWarning("Hittar inte arenan eller bossen, så de är inte med i scenen");
            return;
        }

        Transform finalBoss = CreateGroup("Final_Boss", world);
        Vector3 arenaPosition = new Vector3(1300f, -400f, 1310f);

        GameObject arena = (GameObject)PrefabUtility.InstantiatePrefab(arenaPrefab, finalBoss);
        arena.transform.position = arenaPosition;

        GameObject boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, finalBoss);
        boss.transform.position = arenaPosition;

        GameObject warningCircle = (GameObject)PrefabUtility.InstantiatePrefab(warningPrefab, finalBoss);
        warningCircle.transform.position = arenaPosition;
        warningCircle.SetActive(false);

        BossAttackTester attackTester = boss.GetComponent<BossAttackTester>();
        attackTester.arenaCenter = arena.transform;
        attackTester.warningCircle = warningCircle;

        // Bossen sover tills spelaren kommer
        boss.SetActive(false);

        // Mitt i trädets hall finns en osynlig låda som flyttar ner spelaren
        Transform entrance = CreateGroup("Arena_Entrance", finalBoss);
        entrance.position = new Vector3(1300f, 16f, 1310f);

        BoxCollider trigger = entrance.gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = new Vector3(16f, 9f, 16f);

        ArenaEntrance arenaEntrance = entrance.gameObject.AddComponent<ArenaEntrance>();
        arenaEntrance.arenaStartPoint = arena.transform.Find("Arena_Start");
        arenaEntrance.boss = boss;

        // Den osynliga kulan runt arenan startar bossens musik
        CreateBossArea("Boss_6_World_Tree", finalBoss, arenaPosition, 78f);
    }

    // ============================================================ Boss-ytor, start, ljus och kamera

    private static void CreateBossAreas(Transform world)
    {
        Transform bossAreas = CreateGroup("Boss_Areas", world);

        CreateBossArea("Boss_1_Forest", bossAreas, new Vector3(770f, 14f, 880f), 78f);
        CreateBossArea("Boss_2_Coast", bossAreas, new Vector3(2220f, 4f, 740f), 80f);
        CreateBossArea("Boss_3_Volcano", bossAreas, new Vector3(2205f, 90f, 1575f), 62f);
        CreateBossArea("Boss_4_Ice_Palace", bossAreas, new Vector3(1495f, 34f, 2197f), 80f);
        CreateBossArea("Boss_5_Storm", bossAreas, new Vector3(575f, 112f, 1635f), 80f);

        // Här vaknar spelaren
        Transform playerStart = CreateGroup("Player_Start", world);
        playerStart.position = new Vector3(1276f, 4.5f, 140f);
        playerStart.rotation = Quaternion.Euler(0f, -73f, 0f);
    }

    // ============================================================ Biom-bossarna

    // Fem bossar, en på varje boss-yta. När en boss dör slocknar dess sigill på porten
    private static void CreateBiomeBosses(Transform world)
    {
        // Samma ordning som i BiomeBossBuilder.BossNames
        string[] areaNames = { "Boss_1_Forest", "Boss_2_Coast", "Boss_3_Volcano", "Boss_4_Ice_Palace", "Boss_5_Storm" };

        // Åt vilket håll bossen tittar när spelaren kommer (grader)
        float[] rotations = { 250f, 300f, 65f, 180f, 10f };

        TreeGate treeGate = world.GetComponentInChildren<TreeGate>(true);

        for (int bossNumber = 0; bossNumber < areaNames.Length; bossNumber++)
        {
            Transform area = world.Find("Boss_Areas/" + areaNames[bossNumber]);
            GameObject bossPrefab = PackageFiles.LoadPrefab("Biome_Bosses/Prefabs/" + BiomeBossBuilder.BossNames[bossNumber] + ".prefab");

            if (area == null || bossPrefab == null)
            {
                Debug.LogWarning("Kan inte ställa ut " + BiomeBossBuilder.BossNames[bossNumber]);
                continue;
            }

            GameObject bossObject = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, area);
            float groundHeight = GroundFinder.FindHeight(area.position, null);

            bossObject.transform.position = new Vector3(area.position.x, groundHeight, area.position.z);
            bossObject.transform.rotation = Quaternion.Euler(0f, rotations[bossNumber], 0f);

            BiomeBoss boss = bossObject.GetComponent<BiomeBoss>();
            boss.treeGate = treeGate;
            boss.arenaCenter = bossObject.transform.position;

            // Rusar bossen längre ut än så här slår den i kanten och blir yr
            boss.arenaRadius = area.GetComponent<SphereCollider>().radius * 0.74f;

            if (areaNames[bossNumber] == "Boss_5_Storm")
            {
                // Åskörnen väntar i sitt bo. StormEntrance startar striden
                CreateStormEntrance(world, area, boss);
            }
            else
            {
                area.gameObject.AddComponent<BiomeBossArea>().boss = boss;
            }
        }
    }

    // ============================================================ Orkanens öga

    // Alla mått här är i meter från mitten av boss-ytan
    private const float StormGateDegrees = 95f;

    private static Vector3 PointInStorm(float degrees, float radius, float height)
    {
        float radians = degrees * Mathf.Deg2Rad;

        return new Vector3(575f + Mathf.Cos(radians) * radius, 112f + height, 1635f + Mathf.Sin(radians) * radius);
    }

    // Orkanen, de svävande öarna, boet, porten och örnens entré
    private static void CreateStormEntrance(Transform world, Transform area, BiomeBoss eagle)
    {
        Transform eye = CreateGroup("Eye_Of_The_Storm", world);
        eye.position = new Vector3(575f, 112f, 1635f);

        StormWall stormWall = CreateStormWall(eye);
        CreateFloatingThings(eye);

        StormEntrance entrance = eye.gameObject.AddComponent<StormEntrance>();
        entrance.stormWall = stormWall;
        entrance.eagle = eagle;

        // Punkter som skriptet behöver
        entrance.gatePoint = CreatePoint("Gate_Point", eye, PointInStorm(StormGateDegrees, 97f, -2f));
        entrance.nestPoint = CreatePoint("Nest_Point", eye, PointInStorm(StormGateDegrees + 180f, 55f, 33.4f));
        entrance.landingPoint = CreatePoint("Landing_Point", eye, new Vector3(575f, 112.07f, 1635f));

        // Örnen sitter i boet och tittar mot porten
        Vector3 toMiddle = entrance.landingPoint.position - entrance.nestPoint.position;
        toMiddle.y = 0f;

        eagle.transform.position = entrance.nestPoint.position;
        eagle.transform.rotation = Quaternion.LookRotation(toMiddle);
        eagle.arenaCenter = entrance.landingPoint.position;
        eagle.arenaRadius = 46f;
        eagle.roarsWhenFightStarts = false;

        // Blixtar
        entrance.boltPrefabs = new GameObject[] { prefabs["Storm_Bolt_1"], prefabs["Storm_Bolt_2"] };
        entrance.landingSparkPrefab = EffectBuilder.LoadEffect("Line_Electric");
        entrance.statuePoints = FindStatuePoints(world, eye);
        entrance.gateArcs = CreateGateArcs(eye, entrance.statuePoints);
        entrance.flashLight = CreatePointLight("Flash_Light", eye, new Color(1f, 0.95f, 0.75f), 120f, 0f);
        entrance.flashIntensity = projectUsesUrp ? 4000f : 5f;

        // Ljuset som faller ner genom ögat
        Light eyeLight = CreatePointLight("Eye_Light", eye, new Color(0.80f, 0.88f, 1f), 260f, 0f);
        eyeLight.type = LightType.Spot;
        eyeLight.spotAngle = 80f;
        eyeLight.transform.localPosition = new Vector3(0f, 170f, 0f);
        eyeLight.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        eyeLight.intensity = projectUsesUrp ? 26000f : 2.2f;

        // Ljud
        AudioSource windSource = eye.gameObject.AddComponent<AudioSource>();
        windSource.clip = FindSound("Storm_Wind_Loop");
        windSource.loop = true;
        windSource.spatialBlend = 1f;
        windSource.minDistance = 95f;
        windSource.maxDistance = 260f;
        windSource.rolloffMode = AudioRolloffMode.Linear;
        windSource.volume = 0.55f;

        entrance.windSource = windSource;
        entrance.gateSound = FindSound("Storm_Gate_Open");
        entrance.thunderSound = FindSound("Thunder_Near_1");
        entrance.landingSound = FindSound("Eagle_Land");

        // Det som försvinner när örnen är besegrad
        Transform storm = world.Find("Sky/Storm");

        entrance.lightningStorm = storm.GetComponent<LightningStorm>();
        entrance.stormClouds = new Transform[] { storm.Find("Storm_Clouds"), storm.Find("Storm_Still_Clouds"), storm.Find("Twisters") };
        entrance.rain = world.Find("Weather/Rain").GetComponent<BiomeWeather>();

        // Atmosfären skapas lite senare, i CreateLightAndCamera

        // Musiken börjar när spelaren går in på ytan, men striden börjar först när örnen har landat
        BiomeBossArea bossArea = area.gameObject.AddComponent<BiomeBossArea>();
        bossArea.boss = eagle;
        bossArea.startsTheFight = false;
    }

    private static StormWall CreateStormWall(Transform eye)
    {
        Transform wallObject = CreateGroup("Storm_Wall", eye);
        StormWall stormWall = wallObject.gameObject.AddComponent<StormWall>();

        stormWall.windPiecePrefabs = FindPrefabs("Storm_Wall_", 5);
        stormWall.windBandPrefabs = FindPrefabs("Storm_Band_", 5);
        stormWall.lowFunnelPrefab = prefabs["Storm_Funnel_Low"];
        stormWall.highFunnelPrefab = prefabs["Storm_Funnel_High"];
        stormWall.gateDoorPrefab = prefabs["Storm_Funnel_Door"];
        stormWall.gateArchPrefab = prefabs["Storm_Gate_Rim"];
        stormWall.gateDegrees = StormGateDegrees;

        return stormWall;
    }

    private static GameObject[] FindPrefabs(string nameStart, int amount)
    {
        GameObject[] foundPrefabs = new GameObject[amount];

        for (int number = 0; number < amount; number++)
        {
            foundPrefabs[number] = prefabs[nameStart + (number + 1)];
        }

        return foundPrefabs;
    }

    // Öar som svävar sakta, och skräp som stormen har slitit loss
    private static void CreateFloatingThings(Transform eye)
    {
        Transform islands = CreateGroup("Floating_Islands", eye);

        // nummer på modellen, radie, höjd, storlek, grader per sekund
        float[,] islandList =
        {
            { 1f, 36f, 34f, 1.00f, 3.2f },
            { 2f, 58f, 42f, 0.90f, -2.6f },
            { 3f, 64f, 27f, 1.00f, 3.8f },
            { 1f, 49f, 66f, 0.80f, -2.2f },
            { 2f, 67f, 58f, 1.15f, 2.4f },
            { 3f, 44f, 86f, 1.20f, -1.9f },
            { 1f, 62f, 98f, 1.10f, 1.7f },
            { 2f, 33f, 118f, 1.00f, -1.5f }
        };

        for (int number = 0; number < islandList.GetLength(0); number++)
        {
            OrbitAround orbit = CreateOrbit("Storm_Island_" + (int)islandList[number, 0], islands, islandList[number, 3]);

            if (orbit == null)
            {
                continue;
            }

            orbit.radius = islandList[number, 1];
            orbit.height = islandList[number, 2];
            orbit.degreesPerSecond = islandList[number, 4];
            orbit.startDegrees = number * 137.5f;
            orbit.spinPerSecond = new Vector3(0f, islandList[number, 4], 0f);
        }

        Transform debris = CreateGroup("Flying_Debris", eye);
        string[] debrisNames = { "Forest_Log", "Storm_Shard", "Ruin_Pillar_Broken", "Wreck_Rowboat", "Field_Fence", "Storm_Tree_1", "Forest_Rock_2", "Coast_Driftwood" };

        for (int number = 0; number < 16; number++)
        {
            OrbitAround orbit = CreateOrbit(debrisNames[number % debrisNames.Length], debris, 1.1f + 0.1f * (number % 4));

            if (orbit == null)
            {
                continue;
            }

            orbit.radius = 80.5f + 2f * Mathf.Sin(number * 1.9f);
            orbit.height = 7f + number * 3.1f;
            orbit.degreesPerSecond = 17f + number % 5;
            orbit.startDegrees = number * 137.5f;
            orbit.bobHeight = 3f;
            orbit.spinPerSecond = new Vector3(40f + 8f * (number % 4), 25f, 30f);
        }
    }

    private static OrbitAround CreateOrbit(string modelName, Transform parent, float size)
    {
        GameObject thing = PlacePrefab(modelName, parent, parent.position, 0f, size);

        if (thing == null)
        {
            return null;
        }

        // Man ska inte kunna krocka med dem eller hugga på dem
        foreach (Collider thingCollider in thing.GetComponentsInChildren<Collider>())
        {
            thingCollider.enabled = false;
        }

        return thing.AddComponent<OrbitAround>();
    }

    // Smala tornador runt om stormen. De är bara till för att se på
    private static void CreateTwisters(Transform storm)
    {
        Transform twisters = CreateGroup("Twisters", storm);

        // x, höjd på marken, z, storlek, åt vilket håll den snurrar
        float[,] twisterList =
        {
            { 330f, -3.1f, 1500f, 0.95f, 1f },
            { 395f, -8.5f, 1885f, 1.05f, -1f },
            { 745f, 77.7f, 1850f, 0.90f, 1f }
        };

        for (int number = 0; number < twisterList.GetLength(0); number++)
        {
            Vector3 position = new Vector3(twisterList[number, 0], twisterList[number, 1], twisterList[number, 2]);
            GameObject twister = PlacePrefab("Storm_Twister", twisters, position, 0f, 1f);

            if (twister == null)
            {
                continue;
            }

            // Modellen är 150 meter hög. Den dras ut så att den når upp till molnen
            float size = twisterList[number, 3];
            float heightScale = (262f - position.y) / 150f;

            twister.transform.localScale = new Vector3(size, heightScale, size);
            twister.AddComponent<SlowSpin>().degreesPerSecond = 130f * twisterList[number, 4];
        }
    }

    private static Transform CreatePoint(string pointName, Transform parent, Vector3 position)
    {
        Transform point = CreateGroup(pointName, parent);
        point.position = position;
        return point;
    }

    private static Light CreatePointLight(string lightName, Transform parent, Color color, float range, float intensity)
    {
        GameObject lightObject = new GameObject(lightName);
        lightObject.transform.SetParent(parent, false);

        Light pointLight = lightObject.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = color;
        pointLight.range = range;
        pointLight.intensity = intensity;

        return pointLight;
    }

    // Blixten ska slå ner i huvudet på de två stenörnarna
    private static Transform[] FindStatuePoints(Transform world, Transform eye)
    {
        List<Transform> points = new List<Transform>();

        foreach (Transform child in world.GetComponentsInChildren<Transform>())
        {
            if (child.name.StartsWith("Storm_Eagle_Statue"))
            {
                points.Add(CreatePoint("Statue_Point_" + (points.Count + 1), eye, child.position + Vector3.up * 20f));
            }
        }

        return points.ToArray();
    }

    // Två blixtar mellan örnarna. Skriptet visar en i taget så att de ser ut att hoppa
    private static GameObject[] CreateGateArcs(Transform eye, Transform[] statuePoints)
    {
        Vector3 position = PointInStorm(StormGateDegrees, 97f, 14f);

        if (statuePoints.Length == 2)
        {
            position = (statuePoints[0].position + statuePoints[1].position) / 2f - Vector3.up * 2.5f;
        }

        GameObject[] arcs = new GameObject[2];

        for (int number = 0; number < arcs.Length; number++)
        {
            arcs[number] = PlacePrefab("Storm_Gate_Arc_" + (number + 1), eye, position, 270f - StormGateDegrees, 1f);
            arcs[number].transform.localScale = new Vector3(1.28f, 0.8f, 1f);

            // De tänds av StormEntrance
            arcs[number].SetActive(false);
        }

        return arcs;
    }

    // Kristallen och ljuset högst upp på en pylon. De tänds när spelaren kommer nära
    private static void AddPylonSpark(GameObject pylon)
    {
        GameObject spark = PlacePrefab("Storm_Pylon_Spark", pylon.transform, pylon.transform.position, 0f, 1f);

        if (spark == null)
        {
            return;
        }

        spark.transform.localRotation = Quaternion.identity;
        spark.transform.localScale = Vector3.one;

        Light sparkLight = CreatePointLight("Spark_Light", spark.transform, new Color(1f, 0.87f, 0.45f), 17f, projectUsesUrp ? 60f : 2f);
        sparkLight.transform.localPosition = new Vector3(0f, 9.6f, 0f);

        StormPylon stormPylon = pylon.AddComponent<StormPylon>();
        stormPylon.spark = spark;
        stormPylon.sparkSound = FindSound("Lightning_Zap");
    }

    // ============================================================ Djuren på ön

    // Varje rad i World_Animals.csv är en liten flock som strövar runt på sin plats
    private static void CreateAnimalGroups(Transform world)
    {
        Transform animals = CreateGroup("Animals", world);

        // De här springer iväg när spelaren kommer nära
        List<string> shyAnimals = new List<string> { "Normal_Sheep", "Normal_Chicken", "Earth_Moose", "Earth_Hedgehog", "Electric_Hare", "Ice_Penguin", "Water_Otter" };

        System.Random random = new System.Random(5);

        foreach (string[] row in ReadTable("World_Animals.csv"))
        {
            string animalName = row[0];
            Vector3 center = new Vector3(ReadNumber(row[1]), ReadNumber(row[2]), ReadNumber(row[3]));
            int count = int.Parse(row[4]);
            float radius = ReadNumber(row[5]);

            // Vargflocken är en färdig prefab med en alfa och fyra vargar
            if (animalName == "Wolf_Pack")
            {
                PlaceWolfPack(animals, center, radius);
                continue;
            }

            GameObject animalPrefab = PackageFiles.LoadPrefab("Animals/Prefabs/" + animalName + ".prefab");

            if (animalPrefab == null)
            {
                continue;
            }

            Transform group = CreateGroup(animalName + "_Group", animals);
            group.position = center;

            for (int animalNumber = 0; animalNumber < count; animalNumber++)
            {
                float angle = (animalNumber * 360f / count + (float)random.NextDouble() * 60f) * Mathf.Deg2Rad;
                float distance = count == 1 ? 0f : radius * (0.25f + 0.4f * (float)random.NextDouble());
                Vector3 position = center + new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);

                position.y = GroundFinder.FindHeight(position, null);

                GameObject animal = (GameObject)PrefabUtility.InstantiatePrefab(animalPrefab, group);
                animal.transform.position = position;
                animal.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);

                AnimalWander wander = animal.AddComponent<AnimalWander>();
                wander.homePosition = center;
                wander.homeRadius = radius;
                wander.runsFromPlayer = shyAnimals.Contains(animalName);
            }
        }

        // Flockar som är långt bort göms helt, så att spelet flyter
        animals.gameObject.AddComponent<HideFarChunks>().viewDistance = 170f;
    }

    private static void PlaceWolfPack(Transform animals, Vector3 center, float radius)
    {
        GameObject packPrefab = PackageFiles.LoadPrefab("Animals/Prefabs/Wolf_Pack.prefab");

        if (packPrefab == null)
        {
            return;
        }

        GameObject pack = (GameObject)PrefabUtility.InstantiatePrefab(packPrefab, animals);
        pack.transform.position = center;

        foreach (AnimalWander wolf in pack.GetComponentsInChildren<AnimalWander>(true))
        {
            wolf.homePosition = center;
            wolf.homeRadius = radius;

            // Ställ varje varg på marken
            Vector3 position = wolf.transform.position;
            position.y = GroundFinder.FindHeight(position, wolf.transform);
            wolf.transform.position = position;
        }
    }

    // ============================================================ Fåglar, fjärilar, krabbor, fiskar och små ljus

    private static void CreateSmallLife(Transform world)
    {
        Transform life = CreateGroup("Small_Life", world);
        int rowNumber = 0;

        foreach (string[] row in ReadTable("World_Life.csv"))
        {
            string kind = row[0];
            Vector3 position = new Vector3(ReadNumber(row[1]), ReadNumber(row[2]), ReadNumber(row[3]));
            int count = int.Parse(row[4]);
            float radius = ReadNumber(row[5]);

            Transform group = CreateGroup(kind, life);
            group.position = position;
            rowNumber = rowNumber + 1;

            switch (kind)
            {
                case "Robins":
                    CreateFlock(group, "Robin", count, radius, 6f, 4f);
                    break;

                case "Bluebirds":
                    CreateFlock(group, "Bluebird", count, radius, 6.5f, 4f);
                    break;

                case "Seagulls":
                    CreateFlock(group, "Seagull", count, radius, 8f, 1.6f);
                    break;

                case "Crows":
                    CreateFlock(group, "Crow", count, radius, 7f, 2.2f);
                    break;

                case "Butterflies":
                    CreateButterflies(group, rowNumber, count, radius);
                    break;

                case "Dragonflies":
                    CreateButterflies(group, 1, count, radius);
                    break;

                case "Crabs":
                    CreateCritters(group, "Life_Crab", count, radius, 0.9f, true, 0f);
                    break;

                case "Frogs":
                    CreateCritters(group, "Life_Frog", count, radius, 0.8f, false, 0.35f);
                    break;

                case "Jumping_Fish":
                    CreateFish(group, count, radius);
                    break;

                case "Fireflies":
                    CreateLocalParticles(group, count, radius, 3f, new Vector3(0f, 0.1f, 0f), 6f, 0.07f, new Color(0.80f, 1f, 0.40f, 1f));
                    break;

                case "Falling_Leaves":
                    CreateLocalParticles(group, count, radius, 1f, new Vector3(0.5f, -1.1f, 0.3f), 9f, 0.13f, new Color(0.64f, 0.78f, 0.30f, 1f));
                    break;

                case "Embers":
                    CreateLocalParticles(group, count, radius, 2f, new Vector3(0.3f, 1.3f, 0.2f), 4f, 0.07f, new Color(1f, 0.52f, 0.16f, 1f));
                    break;

                case "Snow_Sparkles":
                    CreateLocalParticles(group, count, radius, 4f, new Vector3(0.2f, -0.3f, 0.1f), 4f, 0.06f, new Color(0.86f, 0.97f, 1f, 1f));
                    break;

                case "Sparks":
                    CreateLocalParticles(group, count, radius, 3f, new Vector3(0f, 0.6f, 0f), 1.2f, 0.08f, new Color(1f, 0.92f, 0.40f, 1f));
                    break;

                case "Poison_Spores":
                    CreateLocalParticles(group, count, radius, 3f, new Vector3(0.1f, 0.35f, 0.1f), 6f, 0.09f, new Color(0.72f, 0.45f, 1f, 1f));
                    break;
            }
        }

        life.gameObject.AddComponent<HideFarChunks>().viewDistance = 120f;
    }

    // En kropp och två vingar som skriptet kan röra
    private static Transform CreateFlyer(Transform parent, string bodyName, string wingName)
    {
        Transform flyer = CreateGroup(bodyName, parent);

        PlacePart(bodyName, flyer);

        Transform leftWing = CreateGroup("Wing_Left", flyer);
        PlacePart(wingName, leftWing);

        // Högervingen är samma modell spegelvänd
        Transform rightWing = CreateGroup("Wing_Right", flyer);
        GameObject rightModel = PlacePart(wingName, rightWing);

        if (rightModel != null)
        {
            rightModel.transform.localScale = new Vector3(-1f, 1f, 1f);
        }

        return flyer;
    }

    private static GameObject PlacePart(string modelName, Transform parent)
    {
        if (!prefabs.ContainsKey(modelName))
        {
            return null;
        }

        return (GameObject)PrefabUtility.InstantiatePrefab(prefabs[modelName], parent);
    }

    private static void CreateFlock(Transform group, string birdName, int count, float radius, float speed, float flapsPerSecond)
    {
        for (int i = 0; i < count; i++)
        {
            CreateFlyer(group, "Life_" + birdName + "_Body", "Life_" + birdName + "_Wing");
        }

        FlyingFlock flock = group.gameObject.AddComponent<FlyingFlock>();
        flock.radius = radius;
        flock.speed = speed;
        flock.flapsPerSecond = flapsPerSecond;
    }

    private static void CreateButterflies(Transform group, int colorNumber, int count, float radius)
    {
        string[] colorNames = { "Orange", "Blue", "Pink", "Yellow" };

        for (int i = 0; i < count; i++)
        {
            string colorName = colorNames[(colorNumber + i) % colorNames.Length];
            Transform butterfly = CreateFlyer(group, "Life_Butterfly_Body", "Life_Butterfly_Wing_" + colorName);

            // Lite större än i verkligheten, så att de syns
            butterfly.localScale = Vector3.one * 1.3f;
        }

        group.gameObject.AddComponent<ButterflySwarm>().radius = radius;
    }

    private static void CreateCritters(Transform group, string modelName, int count, float radius, float speed, bool walksSideways, float hopHeight)
    {
        for (int i = 0; i < count; i++)
        {
            Transform critter = CreateGroup(modelName, group);
            critter.localPosition = new Vector3(i * 0.7f, 0f, i * 0.4f);

            PlacePart(modelName, critter);
        }

        SmallCritters critters = group.gameObject.AddComponent<SmallCritters>();
        critters.radius = radius;
        critters.speed = speed;
        critters.walksSideways = walksSideways;
        critters.hopHeight = hopHeight;
    }

    private static void CreateFish(Transform group, int count, float radius)
    {
        for (int i = 0; i < count; i++)
        {
            string modelName = i % 2 == 0 ? "Life_Fish_Orange" : "Life_Fish_Blue";
            Transform fish = CreateGroup(modelName, group);

            PlacePart(modelName, fish);
        }

        group.gameObject.AddComponent<JumpingFish>().radius = Mathf.Min(radius, 14f);
    }

    // Eldflugor, löv, glöd och gnistor som svävar på en plats
    private static void CreateLocalParticles(Transform group, int amount, float radius, float height, Vector3 speed, float lifetime, float size, Color color)
    {
        ParticleSystem particles = group.gameObject.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = particles.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = lifetime;
        main.startSpeed = 0f;
        main.startSize = size;
        main.startColor = color;
        main.maxParticles = 60;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = amount / lifetime;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(radius * 2f, height, radius * 2f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = speed.x;
        velocity.y = speed.y;
        velocity.z = speed.z;

        // Lite oregelbundna banor
        ParticleSystem.NoiseModule noise = particles.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.4f;

        ParticleSystemRenderer particleRenderer = group.gameObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = CreateParticleMaterial();
        particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ============================================================ Sparplatser

    // Varje lägereld får en osynlig kula. När spelaren går in i den sparas spelet
    private static void CreateSavePoints(Transform world)
    {
        Transform savePoints = CreateGroup("Save_Points", world);
        AudioClip saveSound = FindSound("Game_Saved");
        int savePointNumber = 1;

        foreach (string[] row in ReadTable("World_Placement.csv"))
        {
            if (row[0] != "Camp_Fire")
            {
                continue;
            }

            string biomeName = row[2];
            Transform savePoint = CreateGroup("Save_Point_" + savePointNumber.ToString("00") + "_" + biomeName, savePoints);
            savePoint.position = new Vector3(ReadNumber(row[3]), ReadNumber(row[4]), ReadNumber(row[5]));

            SphereCollider trigger = savePoint.gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 3.5f;

            savePoint.gameObject.AddComponent<SavePoint>().saveSound = saveSound;

            savePointNumber = savePointNumber + 1;
        }
    }

    // En osynlig kula runt boss-ytan. Använd OnTriggerEnter för att starta bossen
    private static void CreateBossArea(string areaName, Transform parent, Vector3 position, float radius)
    {
        Transform area = CreateGroup(areaName, parent);
        area.position = position;

        SphereCollider trigger = area.gameObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = radius;
    }

    private static void CreateLightAndCamera(Transform world)
    {
        // Solen står i väster, precis som i filmen
        GameObject sunObject = new GameObject("Sun");
        sunObject.transform.rotation = Quaternion.LookRotation(new Vector3(0.80f, -0.62f, 0.34f));

        Light sunLight = sunObject.AddComponent<Light>();
        sunLight.type = LightType.Directional;
        sunLight.color = new Color(1f, 0.92f, 0.76f);
        sunLight.intensity = 1.4f;
        sunLight.shadows = LightShadows.Soft;

        RenderSettings.sun = sunLight;

        // Solen ska inte lysa in i arenan under marken
        sunObject.AddComponent<UndergroundLight>();

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(1283f, 8f, 138f);
        cameraObject.transform.rotation = Quaternion.Euler(6f, -73f, 0f);
        cameraObject.AddComponent<AudioListener>();

        Camera camera = cameraObject.AddComponent<Camera>();
        camera.farClipPlane = 3500f;
        camera.nearClipPlane = 0.2f;

        // Ljus och dimma för varje område
        BiomeAtmosphere atmosphere = world.gameObject.AddComponent<BiomeAtmosphere>();
        atmosphere.sunLight = sunLight;

        // När åskörnen är besegrad får stormen samma ljus som ängarna
        StormEntrance stormEntrance = world.GetComponentInChildren<StormEntrance>();

        if (stormEntrance != null)
        {
            stormEntrance.atmosphere = atmosphere;
        }

        atmosphere.biomeLooks = new BiomeLook[]
        {
            CreateLook("Start", 1011f, 278f, 230f, "CFE0DE", 0.0004f, "8FB4D8", "8C8468", "FFEBC4", 1.4f),
            CreateLook("Forest", 763f, 870f, 250f, "C4D8BE", 0.0010f, "7FA8B4", "66703F", "FFE9B8", 1.3f),
            CreateLook("Fields", 1465f, 960f, 300f, "E2DCBC", 0.0006f, "8AA6CC", "7C7648", "FFE2A8", 1.5f),
            CreateLook("Coast", 2079f, 681f, 290f, "D5E6E6", 0.0004f, "8FB8DC", "8C8468", "FFEFD0", 1.5f),
            CreateLook("Volcano", 2080f, 1547f, 300f, "A06D58", 0.0013f, "85706E", "76503C", "FFB27A", 1.1f),
            CreateLook("Frostlands", 1460f, 1965f, 360f, "DBE9F3", 0.0009f, "9CC0EA", "8093A8", "FFF6EA", 1.3f),
            CreateLook("Storm", 620f, 1620f, 260f, "6D788C", 0.0019f, "7484A0", "4A5262", "C4D0E6", 0.5f),
            CreateLook("Storm_Warning", 960f, 1050f, 95f, "7C8796", 0.0024f, "7E8DA6", "545C62", "CBD3DE", 0.55f),
            CreateLook("World_Tree", 1300f, 1310f, 230f, "A487B8", 0.0013f, "7C6EB8", "56466A", "E0C0D0", 0.8f)
        };

        // Börja med strandens ljus
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = atmosphere.biomeLooks[0].fogColor;
        RenderSettings.fogDensity = atmosphere.biomeLooks[0].fogDensity;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = atmosphere.biomeLooks[0].skyLightColor;
        RenderSettings.ambientEquatorColor = atmosphere.biomeLooks[0].fogColor * 0.7f;
        RenderSettings.ambientGroundColor = atmosphere.biomeLooks[0].groundLightColor;
    }

    private static BiomeLook CreateLook(string biomeName, float centerX, float centerZ, float radius, string fogColor, float fogDensity, string skyColor, string groundColor, string sunColor, float sunIntensity)
    {
        BiomeLook look = new BiomeLook();

        look.biomeName = biomeName;
        look.center = new Vector3(centerX, 0f, centerZ);
        look.radius = radius;
        look.fogColor = ReadColor(fogColor);
        look.fogDensity = fogDensity;
        look.skyLightColor = ReadColor(skyColor);
        look.groundLightColor = ReadColor(groundColor);
        look.sunColor = ReadColor(sunColor);
        look.sunIntensity = sunIntensity;

        return look;
    }

    private static Color ReadColor(string hexColor)
    {
        Color color;
        ColorUtility.TryParseHtmlString("#" + hexColor, out color);
        return color;
    }
}
