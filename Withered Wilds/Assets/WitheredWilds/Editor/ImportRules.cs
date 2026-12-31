using System;
using UnityEditor;
using UnityEngine;

// Ställer in alla filer i mappen WitheredWilds rätt när de läggs in första gången.
// Ändrar du en inställning själv efteråt får den vara kvar.
public class ImportRules : AssetPostprocessor
{
    // De här animationerna ska börja om när de är slut
    private static readonly string[] LoopingClips = { "Idle", "Walk", "Run", "Roll", "Charge", "Enchant", "Rest", "Hold", "Stunned", "Fly", "Slide", "Glide", "Dive", "Fall", "Jog", "Crouch_Idle", "Crouch_Walk" };

    private bool IsNewPackageFile()
    {
        return assetPath.Contains("/WitheredWilds/") && assetImporter.importSettingsMissing;
    }

    // ============================================================ Modeller

    private void OnPreprocessModel()
    {
        if (!IsNewPackageFile())
        {
            return;
        }

        ModelImporter importer = (ModelImporter)assetImporter;

        importer.importCameras = false;
        importer.importLights = false;

        if (HasAnimations(assetPath))
        {
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;

            // Spelaren syns hela tiden, så dess animationer sparas exakt som de är gjorda
            if (assetPath.Contains("/Player/Models/"))
            {
                importer.animationCompression = ModelImporterAnimationCompression.Off;
            }
        }
        else
        {
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
        }

        // Djuren, bossarna, vapnen och effekterna delar på ett enda material, som EffectBuilder skapar
        if (UsesCreatureColors(assetPath))
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
        }

        // Världens modeller delar på ett enda material, som WorldBuilder skapar
        if (assetPath.Contains("/World/Models/"))
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importBlendShapes = false;

            // Marken måste kunna läsa gräsets och blommornas modeller
            importer.isReadable = assetPath.Contains("Ground_Plants");
        }
    }

    private static bool UsesCreatureColors(string modelPath)
    {
        string[] folders = { "/Animals/Models/", "/Biome_Bosses/Models/", "/Effects/Models/", "/Boss/Models/", "/Weapons/", "/Fire/Models/", "/Arena/", "/Player/Models/" };

        foreach (string folder in folders)
        {
            if (modelPath.Contains(folder))
            {
                return true;
            }
        }

        return false;
    }

    private void OnPreprocessAnimation()
    {
        if (!IsNewPackageFile() || !HasAnimations(assetPath))
        {
            return;
        }

        ModelImporter importer = (ModelImporter)assetImporter;

        importer.clipAnimations = CreateClips(importer);
    }

    public static bool HasAnimations(string modelPath)
    {
        return modelPath.Contains("/Animals/Models/") || modelPath.Contains("/Boss/Models/") || modelPath.Contains("/Biome_Bosses/Models/") || modelPath.Contains("/Weapons/") || modelPath.Contains("/Player/Models/");
    }

    // Ger animationerna korta namn och väljer vilka som ska börja om från början
    public static ModelImporterClipAnimation[] CreateClips(ModelImporter importer)
    {
        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;

        foreach (ModelImporterClipAnimation clip in clips)
        {
            // I filen heter klippet till exempel "Fire_Lion|Walk". Det räcker med "Walk"
            string longName = clip.takeName;
            string shortName = longName.Substring(longName.LastIndexOf('|') + 1);

            clip.name = shortName;
            clip.loopTime = Array.IndexOf(LoopingClips, shortName) >= 0;

            // Igelkotten rullar runt och runt, men spelaren rullar bara ett varv
            if (shortName == "Roll" && importer.assetPath.Contains("/Player/"))
            {
                clip.loopTime = false;
            }
        }

        return clips;
    }

    // Används av PrefabBuilder om filen lades in innan det här skriptet fanns
    public static void FixAnimatedModel(string modelPath)
    {
        ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;

        if (importer == null)
        {
            return;
        }

        // Saknas det klipp är filen från en äldre version och måste ställas in igen
        bool hasAllClips = importer.clipAnimations.Length > 0 && importer.clipAnimations.Length >= importer.defaultClipAnimations.Length;
        bool isRight = importer.animationType == ModelImporterAnimationType.Generic && hasAllClips;

        if (isRight || importer.defaultClipAnimations.Length == 0)
        {
            return;
        }

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.clipAnimations = CreateClips(importer);
        importer.SaveAndReimport();
    }

    // ============================================================ Bilder

    private void OnPreprocessTexture()
    {
        if (!IsNewPackageFile())
        {
            return;
        }

        TextureImporter importer = (TextureImporter)assetImporter;

        if (assetPath.Contains("/UI/") || assetPath.Contains("/Map/"))
        {
            SetUpSprite(importer);
        }
        else if (assetPath.Contains("/Fire/") || assetPath.Contains("/Aurora/"))
        {
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 4096;
        }
    }

    // Bilder som ska användas i menyer och på skärmen
    private static void SetUpSprite(TextureImporter importer)
    {
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 4096;
    }

    // Används av PrefabBuilder om bilderna lades in innan det här skriptet fanns
    public static void FixSprites(string rootFolder)
    {
        string[] folders = { rootFolder + "UI", rootFolder + "Map" };

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", folders))
        {
            TextureImporter importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;

            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                SetUpSprite(importer);
                importer.SaveAndReimport();
            }
        }
    }

    // ============================================================ Ljud

    private void OnPreprocessAudio()
    {
        if (!IsNewPackageFile())
        {
            return;
        }

        AudioImporter importer = (AudioImporter)assetImporter;
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;

        if (assetPath.Contains("/Music/"))
        {
            // Långa låtar läses lite i taget, så att de inte tar upp minne
            settings.loadType = AudioClipLoadType.Streaming;
        }
        else if (assetPath.Contains("/Ambience/"))
        {
            settings.loadType = AudioClipLoadType.CompressedInMemory;
        }
        else
        {
            // Korta effekter ska kunna spelas direkt
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
        }

        importer.defaultSampleSettings = settings;
    }
}
