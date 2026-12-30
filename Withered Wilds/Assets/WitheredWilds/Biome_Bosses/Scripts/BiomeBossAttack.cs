using System;
using UnityEngine;

// En av bossens attacker. Allt går att ändra i Inspector på bossen.
[Serializable]
public class BiomeBossAttack
{
    // Samma namn som animationen har i modellen
    public string clipName;

    // Så långt bort får spelaren vara för att attacken ska väljas (meter)
    public float shortestRange = 0f;
    public float longestRange = 6f;

    // Används den här bara när spelaren står bakom bossen?
    public bool onlyBehind = false;

    // Hur länge bossen vilar efteråt. Det är då spelaren ska slå tillbaka
    public float restSeconds = 1.2f;

    public float damage = 20f;

    [Header("Närstrid: kroppsdelen som träffar")]
    public Transform hitPart;
    public float hitRadius = 1.8f;

    // När i animationen den kan träffa (sekunder). Flera tal = flera slag
    public float[] hitTimes;
    public float hitLength = 0.25f;

    [Header("Språng: bossen flyttas mot spelaren")]
    public float leapStart = 0f;
    public float leapEnd = 0f;
    public float longestLeap = 0f;

    [Header("Rusning: springer rakt fram efter animationen")]
    public bool isCharge = false;
    public float chargeSeconds = 2.6f;

    // Får vara tomma. Isbjörnen glider på magen i stället för att springa
    public string chargeClipName = "";
    public string chargeEndClipName = "";

    [Header("Våg längs marken")]
    public GameObject wavePrefab;
    public float waveTime = 0f;
    public float waveRadius = 12f;
    public float waveDistanceInFront = 2f;

    [Header("Rader, vattenvägg, lavapölar eller åskklot")]
    public GameObject effectPrefab;
    public float effectTime = 0f;
    public int effectAmount = 1;

    // Flera sprids ut som en solfjäder (grader). 360 = hela vägen runt bossen
    public float effectSpreadAngle = 0f;

    // Hur långt framför bossen och hur högt över marken (meter)
    public float effectDistance = 2f;
    public float effectHeight = 0f;

    [Header("Saker som kastas eller sprutas")]
    public GameObject projectilePrefab;
    public Transform projectileStart;
    public float[] projectileTimes;
    public int projectilesEachTime = 1;
    public float spreadAngle = 0f;
    public float upwardSpeed = 0f;

    [Header("Nedslag runt spelaren")]
    public GameObject strikePrefab;
    public float strikeTime = 0f;
    public int strikeAmount = 0;
    public float secondsBetweenStrikes = 0.3f;

    [Header("Ljud")]
    public AudioClip startSound;
    public float startSoundTime = 0f;
    public AudioClip hitSound;
}
