using UnityEngine;

// Ligger vid varje lägereld. Spelet sparas när spelaren går fram till elden.
// Spelaren måste ha taggen "Player".
public class SavePoint : MonoBehaviour
{
    // Ljudet får vara tomt
    public AudioClip saveSound;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        SavePlayer(other.transform);

        if (saveSound != null)
        {
            AudioSource.PlayClipAtPoint(saveSound, transform.position);
        }

        Debug.Log("Spelet är sparat vid " + gameObject.name);
    }

    private void SavePlayer(Transform player)
    {
        PlayerPrefs.SetInt("HasSavedGame", 1);

        PlayerPrefs.SetFloat("SavedPlayerX", player.position.x);
        PlayerPrefs.SetFloat("SavedPlayerY", player.position.y);
        PlayerPrefs.SetFloat("SavedPlayerZ", player.position.z);

        PlayerPrefs.Save();
    }

    // Finns det något sparat? Anropas så här: SavePoint.HasSavedGame()
    public static bool HasSavedGame()
    {
        return PlayerPrefs.GetInt("HasSavedGame", 0) == 1;
    }

    // Platsen där spelaren sparade senast. Anropas så här: SavePoint.GetSavedPosition()
    public static Vector3 GetSavedPosition()
    {
        float x = PlayerPrefs.GetFloat("SavedPlayerX");
        float y = PlayerPrefs.GetFloat("SavedPlayerY");
        float z = PlayerPrefs.GetFloat("SavedPlayerZ");

        return new Vector3(x, y, z);
    }
}
