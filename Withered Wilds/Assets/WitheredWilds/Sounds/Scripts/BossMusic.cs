using UnityEngine;

// Ligger på boss-ytan (den osynliga kulan). Stridsmusiken börjar när spelaren går in.
// När bossen är död: bossMusic.BossIsDefeated();
public class BossMusic : MonoBehaviour
{
    public AudioClip fightMusic;

    // Spelas en gång när bossen dör. Får vara tom
    public AudioClip victoryMusic;

    private bool bossIsDefeated = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !bossIsDefeated && MusicPlayer.instance != null)
        {
            MusicPlayer.instance.StartBossMusic(fightMusic);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") && MusicPlayer.instance != null)
        {
            MusicPlayer.instance.StopBossMusic();
        }
    }

    public void BossIsDefeated()
    {
        bossIsDefeated = true;

        if (MusicPlayer.instance != null)
        {
            MusicPlayer.instance.StopBossMusic();
        }

        if (victoryMusic != null && Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(victoryMusic, Camera.main.transform.position);
        }
    }
}
