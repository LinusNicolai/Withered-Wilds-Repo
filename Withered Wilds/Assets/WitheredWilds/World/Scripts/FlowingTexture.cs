using UnityEngine;

// Flyttar bilden på ytan sakta, så att vatten och lava ser ut att röra sig
public class FlowingTexture : MonoBehaviour
{
    public Vector2 flowSpeed = new Vector2(0.01f, 0.006f);

    private Material surfaceMaterial;

    private void Start()
    {
        surfaceMaterial = GetComponent<Renderer>().material;
    }

    private void Update()
    {
        surfaceMaterial.mainTextureOffset = flowSpeed * Time.time;
    }
}
