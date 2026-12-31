using UnityEngine;

// Märkena på kroppen. Ett tänds för varje element som spelaren har fått.
// Så här tänder du ett märke från ett annat skript, till exempel när en boss dör:
//     playerElementMarks.LightUpMark("Ground");
// Namnen är Ground, Water, Fire, Ice och Electric.
public class PlayerElementMarks : MonoBehaviour
{
    public GameObject groundMark;
    public GameObject waterMark;
    public GameObject fireMark;
    public GameObject iceMark;
    public GameObject electricMark;

    private void Start()
    {
        TurnOffAllMarks();
    }

    public void LightUpMark(string elementName)
    {
        GameObject mark = FindMark(elementName);

        if (mark == null)
        {
            Debug.LogWarning("Det finns inget märke som heter " + elementName);
            return;
        }

        mark.SetActive(true);
    }

    private GameObject FindMark(string elementName)
    {
        switch (elementName)
        {
            case "Ground":
                return groundMark;

            case "Water":
                return waterMark;

            case "Fire":
                return fireMark;

            case "Ice":
                return iceMark;

            case "Electric":
                return electricMark;

            default:
                return null;
        }
    }

    // Högerklicka på skriptet i Inspector medan spelet är igång för att testa
    [ContextMenu("Tänd alla märken")]
    public void LightUpAllMarks()
    {
        groundMark.SetActive(true);
        waterMark.SetActive(true);
        fireMark.SetActive(true);
        iceMark.SetActive(true);
        electricMark.SetActive(true);
    }

    [ContextMenu("Släck alla märken")]
    public void TurnOffAllMarks()
    {
        groundMark.SetActive(false);
        waterMark.SetActive(false);
        fireMark.SetActive(false);
        iceMark.SetActive(false);
        electricMark.SetActive(false);
    }
}
