using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Gör prefabs av effekterna till attackerna: vågor, projektiler och nedslag.
// Gör också materialet som alla djur och bossar delar på.
public static class EffectBuilder
{
    private static string rootFolder;
    private static Material creatureMaterial;
    private static bool rebuildEverything = false;

    // ============================================================ Materialet som alla djur delar

    public static Material GetCreatureMaterial()
    {
        rootFolder = PackageFiles.FindRootFolder();
        PackageFiles.CreateFolder("Animals/Materials");

        string materialPath = rootFolder + "Animals/Materials/Creature.mat";
        bool usesUrp = GraphicsSettings.currentRenderPipeline != null;

        SetUpColorTexture("Animals/Textures/Creature_Colors.png");
        SetUpColorTexture("Animals/Textures/Creature_Glow.png");

        Texture2D colors = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "Animals/Textures/Creature_Colors.png");
        Texture2D glow = AssetDatabase.LoadAssetAtPath<Texture2D>(rootFolder + "Animals/Textures/Creature_Glow.png");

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

        // Det som lyser: ögon, lava och blixtar
        material.EnableKeyword("_EMISSION");
        material.SetTexture("_EmissionMap", glow);
        material.SetColor("_EmissionColor", Color.white * 4f);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        material.enableInstancing = true;

        EditorUtility.SetDirty(material);
        creatureMaterial = material;
        return material;
    }

    // Bilden är en karta med små färgrutor. Den får inte bli suddig
    private static void SetUpColorTexture(string pathInPackage)
    {
        TextureImporter importer = AssetImporter.GetAtPath(rootFolder + pathInPackage) as TextureImporter;

        if (importer == null || (importer.filterMode == FilterMode.Point && !importer.mipmapEnabled))
        {
            return;
        }

        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 512;
        importer.SaveAndReimport();
    }

    // Sätter det gemensamma materialet på alla delar av en modell
    public static void UseCreatureMaterial(GameObject model)
    {
        if (creatureMaterial == null)
        {
            GetCreatureMaterial();
        }

        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
        {
            Material[] materials = new Material[renderer.sharedMaterials.Length];

            for (int i = 0; i < materials.Length; i++)
            {
                materials[i] = creatureMaterial;
            }

            renderer.sharedMaterials = materials;
        }
    }

    // ============================================================ Effekterna

    // rebuildOldEffects = true gör om alla effekter, till exempel efter en uppdatering
    public static void CreateEffects(bool rebuildOldEffects)
    {
        rebuildEverything = rebuildOldEffects;
        GetCreatureMaterial();
        PackageFiles.CreateFolder("Effects/Prefabs");

        // Vågor: namn, modell, hur stor, hur snabb, skada
        CreateWave("Wave_Ground", 13f, 11f, 15f);
        CreateWave("Wave_Water", 13f, 10f, 15f);
        CreateWave("Wave_Fire", 13f, 11f, 15f);
        CreateWave("Wave_Electric", 9f, 13f, 15f);
        CreateWave("Wave_Ice", 9f, 11f, 15f);

        // Lavapölen ligger kvar en stund där något har landat
        CreateLavaPool();

        // Projektiler: namn, fart, skada, storlek på träffen, hur snabbt den faller, vad som blir kvar
        CreateProjectile("Water_Ball", 13f, 10f, 1.0f, 0f, "");
        CreateProjectile("Fire_Ball", 13f, 12f, 1.0f, 0f, "");
        CreateProjectile("Poison_Ball", 12f, 10f, 0.9f, 0f, "");
        CreateProjectile("Lava_Rock", 13f, 20f, 1.6f, 12f, "Lava_Pool");
        CreateProjectile("Ice_Shard", 16f, 10f, 0.9f, 0f, "");
        CreateProjectile("Quill", 17f, 5f, 0.7f, 0f, "");
        CreateProjectile("Snow_Ball", 10f, 6f, 0.8f, 3f, "");
        CreateProjectile("Feather_Bolt", 18f, 10f, 0.9f, 0f, "");

        // Nedslag: namn, modell, hur länge ringen varnar, radie, skada
        CreateStrike("Root_Strike", "Root_Spikes", 0.8f, 1.8f, 15f, "Roots_Burst");
        CreateStrike("Ice_Strike", "Ice_Spikes", 0.9f, 1.8f, 15f, "Ice_Burst");
        CreateStrike("Lightning_Strike", "Lightning_Strike", 1.0f, 2.0f, 20f, "Lightning_Zap");
        CreateStrike("Lava_Strike", "Lava_Burst", 0.9f, 1.8f, 18f, "Lava_Burst");
        CreateFallingIcicle();

        // Rader i marken: namn, modell, längd, bredd, fart, avstånd mellan bitarna, storlek, sekunder, skada, ljud
        CreateLine("Line_Roots", "Root_Spikes", 18f, 2.2f, 18f, 1.5f, 0.8f, 1.0f, 15f, "Roots_Burst");
        CreateLine("Line_Ice", "Ice_Spikes", 26f, 2.8f, 22f, 1.5f, 1.05f, 1.2f, 18f, "Ice_Burst");
        CreateLine("Line_Electric", "Electric_Spikes", 16f, 1.8f, 24f, 1.3f, 0.9f, 0.5f, 15f, "Orb_Pop");
        CreateLine("Small_Line_Roots", "Root_Spikes", 9f, 1.6f, 14f, 1.2f, 0.55f, 0.9f, 12f, "Roots_Burst");
        CreateLine("Small_Line_Ice", "Ice_Spikes", 7f, 1.3f, 14f, 1.0f, 0.5f, 0.9f, 10f, "Ice_Burst");
        CreateLine("Small_Line_Electric", "Electric_Spikes", 7f, 1.1f, 16f, 0.9f, 0.45f, 0.4f, 8f, "Orb_Pop");
        CreateFireTrail();

        CreateWaterWall();
        CreateThunderOrb();
    }

    public static GameObject LoadEffect(string effectName)
    {
        return PackageFiles.LoadPrefab("Effects/Prefabs/" + effectName + ".prefab");
    }

    private static bool EffectExists(string effectName)
    {
        return !rebuildEverything && File.Exists(rootFolder + "Effects/Prefabs/" + effectName + ".prefab");
    }

    private static void SaveEffect(GameObject effect)
    {
        PrefabUtility.SaveAsPrefabAsset(effect, rootFolder + "Effects/Prefabs/" + effect.name + ".prefab");
        Object.DestroyImmediate(effect);
    }

    // Hämtar en modell ur filen Attack_Effects och lägger den som ett barn
    private static GameObject AddEffectModel(string modelName, string objectName, Transform parent)
    {
        GameObject holder = new GameObject(objectName);
        holder.transform.SetParent(parent, false);

        GameObject modelFile = AssetDatabase.LoadAssetAtPath<GameObject>(rootFolder + "Effects/Models/Attack_Effects.fbx");
        Transform part = PackageFiles.FindChild(modelFile.transform, modelName);

        if (part == null)
        {
            Debug.LogWarning("Hittar inte effekten " + modelName);
            return holder;
        }

        GameObject model = new GameObject("Model");
        model.transform.SetParent(holder.transform, false);
        model.transform.localRotation = part.localRotation;
        model.transform.localScale = part.localScale;
        model.AddComponent<MeshFilter>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;

        MeshRenderer meshRenderer = model.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = creatureMaterial;
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;

        return holder;
    }

    private static void CreateWave(string effectName, float radius, float speed, float damage)
    {
        if (EffectExists(effectName))
        {
            return;
        }

        GameObject effect = new GameObject(effectName);
        AddEffectModel(effectName, "Wave", effect.transform);

        ShockWave wave = effect.AddComponent<ShockWave>();
        wave.biggestRadius = radius;
        wave.growSpeed = speed;
        wave.damage = damage;

        SaveEffect(effect);

        // En liten våg till djuren
        GameObject smallEffect = new GameObject("Small_" + effectName);
        AddEffectModel(effectName, "Wave", smallEffect.transform);

        ShockWave smallWave = smallEffect.AddComponent<ShockWave>();
        smallWave.biggestRadius = 3.5f;
        smallWave.growSpeed = 7f;
        smallWave.startHeight = 0.45f;
        smallWave.endHeight = 0.15f;
        smallWave.damage = damage * 0.5f;

        SaveEffect(smallEffect);
    }

    private static void CreateProjectile(string effectName, float speed, float damage, float hitRadius, float gravity, string landingEffect)
    {
        if (EffectExists(effectName))
        {
            return;
        }

        GameObject effect = new GameObject(effectName);
        AddEffectModel(effectName, "Projectile", effect.transform);

        Projectile projectile = effect.AddComponent<Projectile>();
        projectile.speed = speed;
        projectile.damage = damage;
        projectile.hitRadius = hitRadius;
        projectile.gravity = gravity;

        if (landingEffect != "")
        {
            projectile.landingEffectPrefab = LoadEffect(landingEffect);
        }

        SaveEffect(effect);
    }

    private static void CreateStrike(string effectName, string modelName, float warningSeconds, float radius, float damage, string soundName)
    {
        if (EffectExists(effectName))
        {
            return;
        }

        GameObject effect = new GameObject(effectName);

        GroundStrike strike = effect.AddComponent<GroundStrike>();
        strike.warningRing = AddEffectModel("Warning_Red", "Warning_Ring", effect.transform);
        strike.strikeModel = AddEffectModel(modelName, "Strike", effect.transform);
        strike.warningSeconds = warningSeconds;
        strike.radius = radius;
        strike.damage = damage;
        strike.strikeSound = PackageFiles.FindSound(soundName);

        SaveEffect(effect);
    }

    // ============================================================ Effekter som det bara finns en av

    // En istapp som faller ner från taket. Skuggan på marken visar var den landar
    private static void CreateFallingIcicle()
    {
        if (EffectExists("Icicle_Strike"))
        {
            return;
        }

        GameObject effect = new GameObject("Icicle_Strike");

        GroundStrike strike = effect.AddComponent<GroundStrike>();
        strike.warningRing = AddEffectModel("Fall_Shadow", "Shadow", effect.transform);
        strike.strikeModel = AddEffectModel("Icicle", "Icicle", effect.transform);
        strike.warningSeconds = 1.1f;
        strike.strikeSeconds = 1.0f;
        strike.fallHeight = 14f;
        strike.radius = 1.5f;
        strike.damage = 16f;
        strike.strikeSound = PackageFiles.FindSound("Icicle_Shatter_1");

        SaveEffect(effect);
    }

    private static void CreateLine(string effectName, string modelName, float length, float width, float speed, float distanceBetweenPieces, float pieceSize, float pieceSeconds, float damage, string soundName)
    {
        if (EffectExists(effectName))
        {
            return;
        }

        GameObject effect = new GameObject(effectName);

        GroundLine line = effect.AddComponent<GroundLine>();
        line.warningLine = AddEffectModel("Warning_Line", "Warning", effect.transform);
        line.pieceModel = AddEffectModel(modelName, "Piece", effect.transform);
        line.length = length;
        line.width = width;
        line.speed = speed;
        line.distanceBetweenPieces = distanceBetweenPieces;
        line.pieceSize = pieceSize;
        line.pieceSeconds = pieceSeconds;
        line.damage = damage;
        line.startSound = PackageFiles.FindSound(soundName);

        SaveEffect(effect);
    }

    // Rävens spår av riktig eld. Använder samma eld som brasan och facklan
    private static void CreateFireTrail()
    {
        GameObject firePrefab = PackageFiles.LoadPrefab("Fire/Prefabs/Fire.prefab");

        if (EffectExists("Fire_Trail") || firePrefab == null)
        {
            return;
        }

        GameObject effect = new GameObject("Fire_Trail");
        GameObject piece = new GameObject("Piece");
        piece.transform.SetParent(effect.transform, false);
        PrefabUtility.InstantiatePrefab(firePrefab, piece.transform);

        GroundLine line = effect.AddComponent<GroundLine>();
        line.warningLine = AddEffectModel("Warning_Line", "Warning", effect.transform);
        line.pieceModel = piece;
        line.warningSeconds = 0.1f;
        line.length = 6f;
        line.width = 1.2f;
        line.speed = 11f;
        line.distanceBetweenPieces = 0.8f;
        line.pieceSize = 0.9f;
        line.pieceSeconds = 1.8f;
        line.damage = 8f;

        SaveEffect(effect);
    }

    private static void CreateWaterWall()
    {
        if (EffectExists("Water_Wall"))
        {
            return;
        }

        GameObject effect = new GameObject("Water_Wall");
        AddEffectModel("Water_Wall", "Wall", effect.transform);

        WaterWall waterWall = effect.AddComponent<WaterWall>();
        waterWall.rollSound = PackageFiles.FindSound("Water_Wall_Roll");

        SaveEffect(effect);
    }

    private static void CreateThunderOrb()
    {
        if (EffectExists("Thunder_Orb"))
        {
            return;
        }

        GameObject effect = new GameObject("Thunder_Orb");
        GameObject orbModel = AddEffectModel("Thunder_Orb", "Orb", effect.transform);
        orbModel.AddComponent<SlowSpin>().degreesPerSecond = 200f;

        // Så att spelarens vapen märker att det träffar klotet
        SphereCollider orbCollider = effect.AddComponent<SphereCollider>();
        orbCollider.radius = 0.7f;
        orbCollider.isTrigger = true;

        Rigidbody body = effect.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        HomingOrb homingOrb = effect.AddComponent<HomingOrb>();
        homingOrb.popSound = PackageFiles.FindSound("Orb_Pop");

        SaveEffect(effect);
    }

    private static void CreateLavaPool()
    {
        if (EffectExists("Lava_Pool"))
        {
            return;
        }

        GameObject effect = new GameObject("Lava_Pool");
        AddEffectModel("Lava_Pool", "Pool", effect.transform);

        DangerPool dangerPool = effect.AddComponent<DangerPool>();
        dangerPool.startSound = PackageFiles.FindSound("Lava_Splash");

        SaveEffect(effect);
    }
}
