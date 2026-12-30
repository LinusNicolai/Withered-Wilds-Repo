using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Lägger in musiken i scenen som är öppen. Build World gör det av sig själv.
// Vill du göra det för hand: Withered Wilds > Add Music To Open Scene
public static class SoundBuilder
{
    [MenuItem("Withered Wilds/Add Music To Open Scene", false, 20)]
    public static void AddMusicToScene()
    {
        // Ta bort en gammal Music_Player, så att det inte blir två
        GameObject oldMusicPlayer = GameObject.Find("Music_Player");

        if (oldMusicPlayer != null)
        {
            Object.DestroyImmediate(oldMusicPlayer);
        }

        GameObject musicObject = new GameObject("Music_Player");
        MusicPlayer musicPlayer = musicObject.AddComponent<MusicPlayer>();

        // Samma platser som i Withered_Wilds_World
        musicPlayer.areaSounds = new AreaSound[]
        {
            CreateArea("Beach", 1180f, 170f, 150f, "Music_Beach", "Ambience_Beach_Waves"),
            CreateArea("Cliffs", 850f, 380f, 190f, "Music_Forest", "Ambience_Forest_Birds"),
            CreateArea("Forest", 763f, 870f, 250f, "Music_Forest", "Ambience_Forest_Birds"),
            CreateArea("Fields", 1465f, 960f, 300f, "Music_Fields", "Ambience_Fields_Breeze"),
            CreateArea("Coast", 2079f, 730f, 270f, "Music_Coast", "Ambience_Beach_Waves"),
            CreateArea("Volcano", 2080f, 1547f, 300f, "Music_Volcano", "Ambience_Volcano"),
            CreateArea("Frostlands", 1460f, 1965f, 360f, "Music_Frost", "Ambience_Frost_Wind"),
            CreateArea("Storm", 620f, 1620f, 260f, "Music_Storm", "Ambience_Storm_Rain"),
            CreateArea("Storm_Warning", 960f, 1050f, 80f, "Music_Storm", "Ambience_Storm_Rain"),
            CreateArea("World_Tree", 1300f, 1310f, 260f, "Music_World_Tree", "Ambience_World_Tree")
        };

        AddBossMusic("Boss_1_Forest", "Music_Boss_Guardian");
        AddBossMusic("Boss_2_Coast", "Music_Boss_Guardian");
        AddBossMusic("Boss_3_Volcano", "Music_Boss_Guardian");
        AddBossMusic("Boss_4_Ice_Palace", "Music_Boss_Guardian");
        AddBossMusic("Boss_5_Storm", "Music_Boss_Guardian");
        AddBossMusic("Boss_6_World_Tree", "Music_Boss_Poison_Phase_1");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Withered Wilds: musiken är inlagd. Glöm inte att spara scenen.");
    }

    private static AreaSound CreateArea(string areaName, float centerX, float centerZ, float radius, string musicName, string ambienceName)
    {
        AreaSound area = new AreaSound();

        area.areaName = areaName;
        area.center = new Vector3(centerX, 0f, centerZ);
        area.radius = radius;
        area.music = FindSound(musicName);
        area.ambience = FindSound(ambienceName);

        return area;
    }

    // Lägger stridsmusik på en boss-yta, om den finns i scenen
    private static void AddBossMusic(string bossAreaName, string musicName)
    {
        GameObject bossArea = GameObject.Find(bossAreaName);

        if (bossArea == null)
        {
            return;
        }

        BossMusic bossMusic = bossArea.GetComponent<BossMusic>();

        if (bossMusic == null)
        {
            bossMusic = bossArea.AddComponent<BossMusic>();
        }

        bossMusic.fightMusic = FindSound(musicName);
        bossMusic.victoryMusic = FindSound("Music_Victory");

        // Bossen säger till musiken när den är besegrad
        BiomeBossArea biomeBossArea = bossArea.GetComponent<BiomeBossArea>();

        if (biomeBossArea != null && biomeBossArea.boss != null)
        {
            biomeBossArea.boss.bossMusic = bossMusic;
        }
    }

    private static AudioClip FindSound(string soundName)
    {
        AudioClip sound = PackageFiles.FindSound(soundName);

        if (sound == null)
        {
            Debug.LogWarning("Hittar inte ljudet " + soundName);
        }

        return sound;
    }
}
