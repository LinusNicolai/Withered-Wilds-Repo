using UnityEngine;

// Gömmer rutor av världen som är långt bort, så att spelet flyter bättre.
// Alla barn till det här objektet är rutor med träd, stenar eller buskar.
public class HideFarChunks : MonoBehaviour
{
    // Lämna tom om kameran ska användas
    public Transform player;

    // Rutor längre bort än så här göms (i meter)
    public float viewDistance = 300f;

    // Hur många rutor som kontrolleras varje bild. Fler = snabbare men tyngre
    public int chunksCheckedPerFrame = 6;

    private Transform[] chunks;
    private int nextChunkNumber = 0;

    private void Start()
    {
        if (player == null && Camera.main != null)
        {
            player = Camera.main.transform;
        }

        chunks = new Transform[transform.childCount];

        for (int chunkNumber = 0; chunkNumber < chunks.Length; chunkNumber++)
        {
            chunks[chunkNumber] = transform.GetChild(chunkNumber);
            ShowOrHideChunk(chunks[chunkNumber]);
        }
    }

    private void Update()
    {
        if (chunks.Length == 0)
        {
            return;
        }

        for (int i = 0; i < chunksCheckedPerFrame; i++)
        {
            ShowOrHideChunk(chunks[nextChunkNumber]);

            nextChunkNumber++;

            // Börja om från början när alla rutor är kontrollerade
            if (nextChunkNumber >= chunks.Length)
            {
                nextChunkNumber = 0;
            }
        }
    }

    private void ShowOrHideChunk(Transform chunk)
    {
        if (player == null || chunk == null)
        {
            return;
        }

        float distance = Vector3.Distance(player.position, chunk.position);
        bool shouldBeVisible = distance < viewDistance;

        if (chunk.gameObject.activeSelf != shouldBeVisible)
        {
            chunk.gameObject.SetActive(shouldBeVisible);
        }
    }
}
