using System.Collections;
using UnityEngine;

// De fem elementen som låser porten till världsträdet
public enum SealElement
{
    Ground,
    Water,
    Fire,
    Ice,
    Electric
}

// Porten till världsträdet. Varje boss har ett sigill på porten.
// När en boss dör: treeGate.BreakSeal(SealElement.Ground);
// När alla fem är slocknade öppnas porten av sig själv.
public class TreeGate : MonoBehaviour
{
    // Alla listor ligger i ordningen Ground, Water, Fire, Ice, Electric
    public GameObject[] litSeals;
    public GameObject[] darkSeals;
    public GameObject[] poisonRoots;

    // Giftets knut mitt på dörren
    public GameObject poisonHeart;

    public Transform leftDoor;
    public Transform rightDoor;

    // Hur många grader dörrarna öppnas och hur lång tid det tar
    public float openAngle = 81f;
    public float openSeconds = 5f;

    // Ljuden får vara tomma
    public AudioClip sealBrokenSound;
    public AudioClip gateOpenSound;

    // Bocka i de här rutorna i Inspector om du vill testa
    public bool[] sealIsBroken = new bool[5];

    private bool gateIsOpen = false;

    private void Start()
    {
        // Visa sigillen rätt från början
        for (int sealNumber = 0; sealNumber < sealIsBroken.Length; sealNumber++)
        {
            ShowSeal(sealNumber);
        }

        if (AllSealsAreBroken())
        {
            OpenGate();
        }
    }

    // Anropas när en boss är besegrad
    public void BreakSeal(SealElement element)
    {
        int sealNumber = (int)element;

        if (sealIsBroken[sealNumber])
        {
            return;
        }

        sealIsBroken[sealNumber] = true;
        ShowSeal(sealNumber);
        PlaySound(sealBrokenSound);

        if (AllSealsAreBroken())
        {
            OpenGate();
        }
    }

    private void ShowSeal(int sealNumber)
    {
        bool isBroken = sealIsBroken[sealNumber];

        litSeals[sealNumber].SetActive(!isBroken);
        poisonRoots[sealNumber].SetActive(!isBroken);
        darkSeals[sealNumber].SetActive(isBroken);
    }

    private bool AllSealsAreBroken()
    {
        foreach (bool isBroken in sealIsBroken)
        {
            if (!isBroken)
            {
                return false;
            }
        }

        return true;
    }

    private void OpenGate()
    {
        if (gateIsOpen)
        {
            return;
        }

        gateIsOpen = true;
        poisonHeart.SetActive(false);
        PlaySound(gateOpenSound);

        StartCoroutine(TurnDoors());
    }

    private IEnumerator TurnDoors()
    {
        Quaternion leftStart = leftDoor.localRotation;
        Quaternion rightStart = rightDoor.localRotation;

        // Dörrarna öppnas inåt, åt varsitt håll
        Quaternion leftEnd = leftStart * Quaternion.Euler(0f, -openAngle, 0f);
        Quaternion rightEnd = rightStart * Quaternion.Euler(0f, openAngle, 0f);

        float secondsPassed = 0f;

        while (secondsPassed < openSeconds)
        {
            secondsPassed += Time.deltaTime;

            // SmoothStep gör att dörrarna börjar och slutar mjukt
            float progress = Mathf.SmoothStep(0f, 1f, secondsPassed / openSeconds);

            leftDoor.localRotation = Quaternion.Slerp(leftStart, leftEnd, progress);
            rightDoor.localRotation = Quaternion.Slerp(rightStart, rightEnd, progress);

            yield return null;
        }
    }

    private void PlaySound(AudioClip sound)
    {
        if (sound != null)
        {
            AudioSource.PlayClipAtPoint(sound, transform.position + Vector3.up * 10f);
        }
    }
}
