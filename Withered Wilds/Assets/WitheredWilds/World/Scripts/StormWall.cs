using System.Collections.Generic;
using UnityEngine;

// Orkanen runt åskörnens boss-yta. Alla delar skapas när spelet startar och snurrar sedan runt mitten.
//
// Så här styrs den från andra skript:
//     stormWall.OpenGate();     vinden lyfter så att det blir en öppning
//     stormWall.CloseGate();    öppningen stängs igen
//     stormWall.CalmDown();     hela stormen försvinner
public class StormWall : MonoBehaviour
{
    [Header("Modeller")]
    public GameObject[] windPiecePrefabs;
    public GameObject[] windBandPrefabs;
    public GameObject lowFunnelPrefab;
    public GameObject highFunnelPrefab;
    public GameObject gateDoorPrefab;
    public GameObject gateArchPrefab;

    [Header("Porten")]
    // Åt vilket håll porten ligger. 0 = öster, 90 = norr
    public float gateDegrees = 95f;
    public float gateHalfWidth = 13f;
    public float gateHeight = 30f;
    public float secondsToOpen = 3f;

    [Header("När stormen är över")]
    public float secondsToCalmDown = 8f;

    [Header("Den osynliga väggen")]
    public float invisibleWallRadius = 84f;

    [Header("Prestanda")]
    // Längre bort än så här göms de små väggbitarna
    public float showPiecesDistance = 420f;

    // En kort bit av väggen. Bitarna finns bara längst ner, där porten är
    private class WindPiece
    {
        public Transform body;
        public float degrees;
        public float radius;
        public float height;
        public float size;
        public float speed;
        public float tilt;
        public float wavePlace;
    }

    // Ett långt band som sveper runt högt upp
    private class WindBand
    {
        public Transform body;
        public float degrees;
        public float height;
        public float size;
        public float speed;
    }

    // Varje rad med väggbitar: höjd, radie, antal, storlek och fart (grader per sekund)
    private readonly float[] rowHeights = { -3f, 2.5f, 8f, 13.5f, 19.5f, 26f, 4f, 15f };
    private readonly float[] rowRadii = { 83.5f, 82.5f, 84f, 83.5f, 85.5f, 87f, 96.5f, 97f };
    private readonly int[] rowCounts = { 30, 32, 31, 30, 28, 24, 26, 25 };
    private readonly float[] rowSizes = { 0.70f, 0.62f, 0.66f, 0.70f, 0.78f, 0.95f, 0.95f, 1.0f };
    private readonly float[] rowSpeeds = { 14f, 16f, 13.5f, 15f, 12.5f, 13f, 12f, 11f };

    // Hur bred orkanen är på olika höjd
    private readonly float[] funnelHeights = { 24f, 40f, 58f, 80f, 106f, 136f, 170f, 206f, 244f };
    private readonly float[] funnelRadii = { 94.5f, 98f, 102f, 107f, 113f, 120f, 129f, 140f, 154f };

    private const int BandCount = 54;

    private List<WindPiece> pieces = new List<WindPiece>();
    private List<WindBand> bands = new List<WindBand>();
    private List<Collider> gateColliders = new List<Collider>();
    private List<Collider> wallColliders = new List<Collider>();

    private Transform pieceGroup;
    private Transform highFunnel;
    private Transform lowFunnel;
    private Transform gateDoor;
    private Transform gateArch;

    // 0 = stängd, 1 = helt öppen
    private float openAmount = 0f;
    private float wantedOpenAmount = 0f;

    // 0 = full storm, 1 = helt lugnt
    private float calmAmount = 0f;
    private bool isCalmingDown = false;

    private void Awake()
    {
        CreatePieces();
        CreateBands();
        CreateFunnel();
        CreateInvisibleWall();
    }

    // ============================================================ Det här anropas av andra skript

    public void OpenGate()
    {
        wantedOpenAmount = 1f;
    }

    public void CloseGate()
    {
        wantedOpenAmount = 0f;
    }

    public bool GateIsOpen()
    {
        return openAmount >= 0.95f;
    }

    public void CalmDown()
    {
        isCalmingDown = true;
    }

    // ============================================================ Varje bildruta

    private void Update()
    {
        openAmount = Mathf.MoveTowards(openAmount, wantedOpenAmount, Time.deltaTime / secondsToOpen);

        if (isCalmingDown)
        {
            calmAmount = Mathf.MoveTowards(calmAmount, 1f, Time.deltaTime / secondsToCalmDown);
        }

        SetColliders();

        if (calmAmount >= 1f)
        {
            // Stormen är borta. Då behövs varken bitarna eller skriptet längre
            for (int childNumber = 0; childNumber < transform.childCount; childNumber++)
            {
                transform.GetChild(childNumber).gameObject.SetActive(false);
            }

            enabled = false;
            return;
        }

        MovePieces();
        MoveBands();
        MoveFunnel();
    }

    private void MovePieces()
    {
        bool isClose = true;

        if (Camera.main != null)
        {
            isClose = Vector3.Distance(Camera.main.transform.position, transform.position) < showPiecesDistance;
        }

        if (pieceGroup.gameObject.activeSelf != isClose)
        {
            pieceGroup.gameObject.SetActive(isClose);
        }

        foreach (WindPiece piece in pieces)
        {
            piece.degrees = Mathf.Repeat(piece.degrees + piece.speed * Time.deltaTime, 360f);

            if (isClose)
            {
                MovePiece(piece);
            }
        }
    }

    private void MovePiece(WindPiece piece)
    {
        float wave = Mathf.Sin(Time.time * 0.9f + piece.wavePlace) * 0.8f * piece.size;
        float highHeight = gateHeight + piece.height * 0.5f;

        // Hur mycket biten lyfts för att ge plats åt porten, här och en liten bit längre fram
        float lift = GetGateLift(piece.degrees, piece.radius);
        float liftAhead = GetGateLift(piece.degrees + 1f, piece.radius);

        float height = Mathf.Lerp(piece.height + wave, highHeight, lift) + calmAmount * 70f;
        float radius = piece.radius + 3.5f * lift;

        // Biten lutar uppåt när den är på väg upp över porten och neråt på andra sidan
        float metersAhead = piece.radius * Mathf.Deg2Rad;
        float slope = (liftAhead - lift) * (highHeight - piece.height) / metersAhead;
        float tilt = piece.tilt + Mathf.Atan(slope) * Mathf.Rad2Deg;

        piece.body.localPosition = PointOnCircle(piece.degrees, radius, height);
        piece.body.localRotation = Quaternion.Euler(0f, 90f - piece.degrees, 0f) * Quaternion.Euler(0f, 0f, -tilt);
        piece.body.localScale = Vector3.one * piece.size * Mathf.Max(0.01f, 1f - calmAmount);
    }

    // 1 mitt i porten när den är öppen. 0 långt från porten eller när den är stängd
    private float GetGateLift(float degrees, float radius)
    {
        float degreesFromGate = Mathf.DeltaAngle(degrees, gateDegrees);
        float metersFromGate = Mathf.Abs(degreesFromGate) * Mathf.Deg2Rad * radius;

        // Övergången är 17 meter lång på varje sida, så att vinden böjer sig mjukt
        float closeness = Mathf.Clamp01((gateHalfWidth + 17f - metersFromGate) / 17f);

        return Mathf.SmoothStep(0f, 1f, closeness) * Mathf.SmoothStep(0f, 1f, openAmount);
    }

    private void MoveBands()
    {
        foreach (WindBand band in bands)
        {
            band.degrees = Mathf.Repeat(band.degrees + band.speed * Time.deltaTime, 360f);

            float wave = Mathf.Sin(Time.time * 0.6f + band.height) * 1.2f;

            band.body.localPosition = new Vector3(0f, band.height + wave + calmAmount * 90f, 0f);
            band.body.localRotation = Quaternion.Euler(0f, 180f - band.degrees, 0f);
            band.body.localScale = new Vector3(band.size, band.size * Mathf.Max(0.01f, 1f - calmAmount), band.size);
        }
    }

    private void MoveFunnel()
    {
        float stormSize = Mathf.Max(0.01f, 1f - calmAmount);
        float smoothOpen = Mathf.SmoothStep(0f, 1f, openAmount);

        highFunnel.Rotate(0f, -5f * Time.deltaTime, 0f);
        highFunnel.localScale = new Vector3(1f, stormSize, 1f);
        lowFunnel.localScale = new Vector3(1f, stormSize, 1f);

        // Dörren dras upp som en gardin
        gateDoor.gameObject.SetActive(smoothOpen < 0.98f);
        gateDoor.localScale = new Vector3(1f, Mathf.Max(0.01f, 1f - smoothOpen) * stormSize, 1f);

        // Valvet växer fram runt öppningen
        gateArch.gameObject.SetActive(smoothOpen > 0.02f);
        gateArch.localScale = Vector3.one * Mathf.Max(0.01f, smoothOpen) * stormSize;
    }

    private Vector3 PointOnCircle(float degrees, float radius, float height)
    {
        float radians = degrees * Mathf.Deg2Rad;

        return new Vector3(Mathf.Cos(radians) * radius, height, Mathf.Sin(radians) * radius);
    }

    // ============================================================ Skapa delarna

    private void CreatePieces()
    {
        pieceGroup = new GameObject("Wind_Pieces").transform;
        pieceGroup.SetParent(transform, false);

        for (int row = 0; row < rowHeights.Length; row++)
        {
            for (int number = 0; number < rowCounts[row]; number++)
            {
                WindPiece piece = new WindPiece();

                // Varannan rad förskjuts ett halvt steg, precis som tegelstenar
                float halfStep = (row % 2) * 0.5f;

                piece.degrees = 360f * (number + halfStep) / rowCounts[row];
                piece.radius = rowRadii[row] + 1.2f * Mathf.Sin(number * 2.9f + row * 1.3f);
                piece.height = rowHeights[row];
                piece.size = rowSizes[row];
                piece.speed = rowSpeeds[row];
                piece.tilt = 7.5f + 3f * Mathf.Sin(number * 1.7f + row);
                piece.wavePlace = number * 2.3f + row;

                GameObject prefab = windPiecePrefabs[ChoosePieceNumber(row, number)];
                piece.body = Instantiate(prefab, pieceGroup).transform;

                pieces.Add(piece);
                MovePiece(piece);
            }
        }
    }

    // De flesta bitarna är mörka. Några få är ljusa eller lila
    private int ChoosePieceNumber(int row, int number)
    {
        int place = (number * 7 + row * 5) % 11;

        if (place == 0)
        {
            return 4;
        }

        if (place == 4)
        {
            return 3;
        }

        if (place == 7)
        {
            return 2;
        }

        return place % 2;
    }

    private void CreateBands()
    {
        // I vilken ordning de fem sorternas band kommer
        int[] bandOrder = { 1, 0, 2, 0, 3, 1, 0, 4, 1, 2, 0, 3 };

        for (int number = 0; number < BandCount; number++)
        {
            float place = number / (BandCount - 1f);
            int kind = bandOrder[number % bandOrder.Length];

            WindBand band = new WindBand();

            // Tätare längst ner och glesare högst upp
            band.height = 33f + Mathf.Pow(place, 1.25f) * 205f;

            // Vart fjärde band ligger på utsidan så att stormen är fin även utifrån
            float distanceFromFunnel = number % 4 == 3 ? 6f : -5.5f - 1.5f * (number % 3);

            // Banden är gjorda för radien 100 meter
            band.size = (FindFunnelRadius(band.height) + distanceFromFunnel) / 100f;
            band.degrees = Mathf.Repeat(number * 137.5f, 360f);
            band.speed = 14f - 8.5f * place;

            if (kind == 3)
            {
                // De smala ljusa banden går lite snabbare
                band.speed += 3f;
            }

            band.body = Instantiate(windBandPrefabs[kind], transform).transform;
            bands.Add(band);
        }
    }

    private float FindFunnelRadius(float height)
    {
        for (int number = 1; number < funnelHeights.Length; number++)
        {
            if (height <= funnelHeights[number])
            {
                float place = Mathf.InverseLerp(funnelHeights[number - 1], funnelHeights[number], height);
                return Mathf.Lerp(funnelRadii[number - 1], funnelRadii[number], place);
            }
        }

        return funnelRadii[funnelRadii.Length - 1];
    }

    private void CreateFunnel()
    {
        // Modellerna är vända åt andra hållet, därför 180 grader
        Quaternion modelRotation = Quaternion.Euler(0f, 180f, 0f);

        lowFunnel = Instantiate(lowFunnelPrefab, transform).transform;
        lowFunnel.localRotation = modelRotation;

        // Högsta och lägsta delen möts 25 meter upp
        highFunnel = Instantiate(highFunnelPrefab, transform).transform;
        highFunnel.localRotation = modelRotation;

        gateDoor = Instantiate(gateDoorPrefab, transform).transform;
        gateDoor.localPosition = new Vector3(0f, 26f, 0f);
        gateDoor.localRotation = modelRotation;

        gateArch = Instantiate(gateArchPrefab, transform).transform;
        gateArch.localPosition = PointOnCircle(gateDegrees, 91f, -1.5f);
        gateArch.localRotation = Quaternion.Euler(0f, 270f - gateDegrees, 0f);
    }

    // ============================================================ Den osynliga väggen

    private void CreateInvisibleWall()
    {
        GameObject wallObject = new GameObject("Invisible_Wall");
        wallObject.transform.SetParent(transform, false);

        const float degreesPerBox = 5f;
        int boxCount = Mathf.RoundToInt(360f / degreesPerBox);

        for (int number = 0; number < boxCount; number++)
        {
            float degrees = gateDegrees + number * degreesPerBox;

            GameObject boxObject = new GameObject("Wall_" + number);
            boxObject.transform.SetParent(wallObject.transform, false);
            boxObject.transform.localPosition = PointOnCircle(degrees, invisibleWallRadius, 5f);
            boxObject.transform.localRotation = Quaternion.Euler(0f, 90f - degrees, 0f);

            BoxCollider box = boxObject.AddComponent<BoxCollider>();
            box.size = new Vector3(7.8f, 60f, 3f);

            // De fem lådorna mitt i porten stängs av när den är öppen
            bool isInGate = Mathf.Abs(Mathf.DeltaAngle(degrees, gateDegrees)) < 11f;

            if (isInGate)
            {
                gateColliders.Add(box);
            }
            else
            {
                wallColliders.Add(box);
            }
        }
    }

    private void SetColliders()
    {
        bool stormIsStrong = !isCalmingDown;

        foreach (Collider gateCollider in gateColliders)
        {
            gateCollider.enabled = stormIsStrong && openAmount < 0.6f;
        }

        foreach (Collider wallCollider in wallColliders)
        {
            wallCollider.enabled = stormIsStrong;
        }
    }
}
