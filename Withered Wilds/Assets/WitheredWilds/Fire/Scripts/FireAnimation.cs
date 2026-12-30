using UnityEngine;

// Lägg det här skriptet på en Quad som har materialet Fire.
// Skriptet visar en bild av elden i taget, precis som en film.
public class FireAnimation : MonoBehaviour
{
    // Bilden Fire_Flipbook har 8 rutor på bredden och 8 rutor på höjden
    public int columnCount = 8;
    public int rowCount = 8;

    public float framesPerSecond = 30f;

    // Hur många meter elden flyttas mot kameran. Minus betyder bakåt
    public float distanceTowardsCamera = 0f;

    // 1 = helt synlig, 0 = osynlig
    public float fireOpacity = 1f;

    private Material fireMaterial;
    private Transform cameraTransform;
    private float fireTimer;


    void Start()
    {
        fireMaterial = GetComponent<Renderer>().material;
        FindCamera();

        // Visa bara en enda ruta av bilden
        float frameWidth = 1f / columnCount;
        float frameHeight = 1f / rowCount;
        fireMaterial.mainTextureScale = new Vector2(frameWidth, frameHeight);

        // Gör elden mer eller mindre genomskinlig
        Color fireColor = fireMaterial.color;
        fireColor.a = fireOpacity;
        fireMaterial.color = fireColor;

        // Börja på en slumpad plats, så att alla eldar inte rör sig exakt likadant
        fireTimer = Random.Range(0f, 10f);
    }


    // Letar upp kameran med taggen MainCamera
    void FindCamera()
    {
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }


    void LateUpdate()
    {
        // Kameran kan bytas ut medan spelet är igång
        if (cameraTransform == null)
        {
            FindCamera();
            return;
        }

        ShowCurrentFrame();
        StandOnFirePoint();
        TurnTowardsCamera();
    }


    // Räknar ut vilken ruta som ska visas just nu
    void ShowCurrentFrame()
    {
        fireTimer = fireTimer + Time.deltaTime;

        int totalFrameCount = columnCount * rowCount;
        int currentFrame = (int)(fireTimer * framesPerSecond) % totalFrameCount;

        int currentColumn = currentFrame % columnCount;
        int currentRow = currentFrame / columnCount;

        // Första rutan är högst upp till vänster, men Unity räknar nerifrån och upp
        int rowFromBottom = rowCount - 1 - currentRow;

        float offsetX = (float)currentColumn / columnCount;
        float offsetY = (float)rowFromBottom / rowCount;
        fireMaterial.mainTextureOffset = new Vector2(offsetX, offsetY);
    }


    // Eldens nederkant ska stå på punkten, och elden ska alltid peka uppåt
    void StandOnFirePoint()
    {
        if (transform.parent == null)
        {
            return;
        }

        Vector3 firePointPosition = transform.parent.position;
        Vector3 directionToCamera = (cameraTransform.position - firePointPosition).normalized;

        float fireHeight = transform.lossyScale.y;
        Vector3 moveUp = Vector3.up * fireHeight * 0.45f;
        Vector3 moveTowardsCamera = directionToCamera * distanceTowardsCamera;

        transform.position = firePointPosition + moveUp + moveTowardsCamera;
    }


    // Vrider elden mot kameran, men lutar den aldrig
    void TurnTowardsCamera()
    {
        Vector3 directionFromCamera = transform.position - cameraTransform.position;
        directionFromCamera.y = 0f;

        if (directionFromCamera.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(directionFromCamera);
        }
    }
}
