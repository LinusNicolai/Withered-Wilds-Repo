using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Små hjälpmetoder som de andra byggskripten använder: hittar mappar, ljud, modeller och prefabs
public static class PackageFiles
{
    // Letar upp mappen WitheredWilds, så att den får ligga var som helst i Assets
    public static string FindRootFolder()
    {
        string wantedEnding = "World/Data/World_Placement.csv";

        foreach (string guid in AssetDatabase.FindAssets("World_Placement"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (path.EndsWith("WitheredWilds/" + wantedEnding))
            {
                return path.Substring(0, path.Length - wantedEnding.Length);
            }
        }

        return "";
    }

    // Skapar en mapp om den inte redan finns. Exempel: CreateFolder("Animals/Prefabs")
    public static void CreateFolder(string folder)
    {
        string rootFolder = FindRootFolder();

        if (AssetDatabase.IsValidFolder(rootFolder + folder))
        {
            return;
        }

        int slashPosition = folder.LastIndexOf('/');
        string parentFolder = rootFolder.TrimEnd('/');
        string newFolderName = folder;

        if (slashPosition >= 0)
        {
            CreateFolder(folder.Substring(0, slashPosition));

            parentFolder = rootFolder + folder.Substring(0, slashPosition);
            newFolderName = folder.Substring(slashPosition + 1);
        }

        AssetDatabase.CreateFolder(parentFolder, newFolderName);
    }

    public static GameObject LoadPrefab(string pathInPackage)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(FindRootFolder() + pathInPackage);
    }

    // ============================================================ Är dina prefabs från en äldre version?

    // Höjs när prefabs behöver göras om efter en uppdatering
    private const int NewestPrefabVersion = 6;

    public static bool PrefabsAreOld()
    {
        string versionPath = FindRootFolder() + "Prefab_Version.txt";

        if (!File.Exists(versionPath))
        {
            return true;
        }

        int savedVersion;
        bool isNumber = int.TryParse(File.ReadAllText(versionPath), out savedVersion);

        return !isNumber || savedVersion < NewestPrefabVersion;
    }

    public static void SavePrefabVersion()
    {
        File.WriteAllText(FindRootFolder() + "Prefab_Version.txt", NewestPrefabVersion.ToString());
    }

    // Letar upp ett ljud. Finns det inte blir svaret null
    public static AudioClip FindSound(string soundName)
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

    // Letar upp alla varianter av ett ljud: Sword_Hit, Sword_Hit_1, Sword_Hit_2 och så vidare
    public static AudioClip[] FindSounds(string soundName)
    {
        List<AudioClip> foundSounds = new List<AudioClip>();

        AudioClip soundWithoutNumber = FindSound(soundName);

        if (soundWithoutNumber != null)
        {
            foundSounds.Add(soundWithoutNumber);
        }

        for (int soundNumber = 1; soundNumber <= 4; soundNumber++)
        {
            AudioClip sound = FindSound(soundName + "_" + soundNumber);

            if (sound != null)
            {
                foundSounds.Add(sound);
            }
        }

        return foundSounds.ToArray();
    }

    // Letar upp en animation inne i en modellfil
    public static AnimationClip FindClip(string modelPath, string clipName)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
        {
            AnimationClip clip = asset as AnimationClip;

            if (clip != null && clip.name == clipName)
            {
                return clip;
            }
        }

        return null;
    }

    // Letar upp en del av en modell, även om den ligger långt in
    public static Transform FindChild(Transform parent, string childName)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == childName)
            {
                return child;
            }
        }

        return null;
    }
}
