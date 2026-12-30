using System.Collections.Generic;
using UnityEngine;

// Lägg det här skriptet på ett eldvapen eller på eldräven.
// Skriptet ritar en lång, sammanhängande eld genom punkterna FireLineA_1, FireLineA_2 och så vidare.
// Elden följer med när vapnet svingas och när djuret rör sig.
public class FireLine : MonoBehaviour
{
    public Material fireLineMaterial;

    // Vilka punkter elden ska följa. Pilbågen och räven har även FireLineB_
    public string pointName = "FireLineA_";

    // Hur bred elden är i meter
    public float fireWidth = 0.45f;

    // Hur långt framför och bakom vapnet elden brinner
    public float fireDepth = 0.045f;

    // Hur mycket den främre elden syns. Lågt värde = man ser vapnet igenom elden
    public float frontFireOpacity = 0.55f;

    // Bilden Fire_Line har 4 rutor på bredden och 16 rutor på höjden
    public int columnCount = 4;
    public int rowCount = 16;

    public float framesPerSecond = 30f;

    private List<Transform> linePoints = new List<Transform>();
    private LineRenderer backFire;
    private LineRenderer frontFire;
    private Transform cameraTransform;
    private float fireTimer;


    void Start()
    {
        FindCamera();

        // Börja på en slumpad plats, så att alla eldar inte rör sig exakt likadant
        fireTimer = Random.Range(0f, 10f);

        FindLinePoints();

        backFire = CreateLine("Fire Back", 1f);
        frontFire = CreateLine("Fire Front", frontFireOpacity);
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

        fireTimer = fireTimer + Time.deltaTime;

        // Den främre elden ligger 1 sekund före, så att de två inte ser likadana ut
        ShowCurrentFrame(backFire, fireTimer);
        ShowCurrentFrame(frontFire, fireTimer + 1f);

        FollowPoints(backFire, -fireDepth);
        FollowPoints(frontFire, fireDepth);
    }


    // Letar upp punkt nummer 1, sedan 2, sedan 3, tills det inte finns fler
    void FindLinePoints()
    {
        int pointNumber = 1;
        Transform foundPoint = FindChildByName(pointName + pointNumber);

        while (foundPoint != null)
        {
            linePoints.Add(foundPoint);

            pointNumber = pointNumber + 1;
            foundPoint = FindChildByName(pointName + pointNumber);
        }
    }


    Transform FindChildByName(string searchedName)
    {
        Transform[] allChildren = GetComponentsInChildren<Transform>();

        foreach (Transform child in allChildren)
        {
            if (child.name == searchedName)
            {
                return child;
            }
        }

        return null;
    }


    // Skapar ett band som alltid är vänt mot kameran
    LineRenderer CreateLine(string lineName, float opacity)
    {
        GameObject lineObject = new GameObject(lineName);
        lineObject.transform.SetParent(transform, false);

        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.material = fireLineMaterial;
        line.positionCount = linePoints.Count;
        line.useWorldSpace = true;
        line.alignment = LineAlignment.View;
        line.textureMode = LineTextureMode.Stretch;
        line.startWidth = fireWidth;
        line.endWidth = fireWidth;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Visa bara en enda ruta av bilden
        float frameWidth = 1f / columnCount;
        float frameHeight = 1f / rowCount;
        line.material.mainTextureScale = new Vector2(frameWidth, frameHeight);

        Color fireColor = line.material.color;
        fireColor.a = opacity;
        line.material.color = fireColor;

        return line;
    }


    // Räknar ut vilken ruta av bilden som ska visas just nu
    void ShowCurrentFrame(LineRenderer line, float time)
    {
        int totalFrameCount = columnCount * rowCount;
        int currentFrame = (int)(time * framesPerSecond) % totalFrameCount;

        int currentColumn = currentFrame % columnCount;
        int currentRow = currentFrame / columnCount;

        // Första rutan är högst upp till vänster, men Unity räknar nerifrån och upp
        int rowFromBottom = rowCount - 1 - currentRow;

        float offsetX = (float)currentColumn / columnCount;
        float offsetY = (float)rowFromBottom / rowCount;
        line.material.mainTextureOffset = new Vector2(offsetX, offsetY);
    }


    // Flyttar bandet till punkterna, lite framför eller lite bakom
    void FollowPoints(LineRenderer line, float distanceTowardsCamera)
    {
        for (int i = 0; i < linePoints.Count; i++)
        {
            Vector3 pointPosition = linePoints[i].position;
            Vector3 directionToCamera = (cameraTransform.position - pointPosition).normalized;

            line.SetPosition(i, pointPosition + directionToCamera * distanceTowardsCamera);
        }
    }
}
