using System.Collections;
using UnityEngine;

// Flockens ledare. Strövar runt med AnimalWander och ylar ibland. Då svarar resten av flocken.
// De andra vargarna har skriptet WolfPackMember.
[RequireComponent(typeof(AnimalAnimation))]
public class WolfPackAlpha : MonoBehaviour
{
    public WolfPackMember[] packMembers;

    // Så länge dröjer det mellan ylen (sekunder)
    public float shortestWait = 25f;
    public float longestWait = 60f;

    // Hur länge alfan står still medan den ylar
    public float howlSeconds = 4f;

    private AnimalAnimation animalAnimation;
    private AnimalWander animalWander;

    private void Awake()
    {
        animalAnimation = GetComponent<AnimalAnimation>();
        animalWander = GetComponent<AnimalWander>();
    }

    // Körs varje gång flocken tänds, även när den har varit gömd för att spelaren var långt bort
    private void OnEnable()
    {
        SetWalking(true);
        StartCoroutine(HowlSometimes());
    }

    private IEnumerator HowlSometimes()
    {
        while (!animalAnimation.isDead)
        {
            yield return new WaitForSeconds(Random.Range(shortestWait, longestWait));

            if (!animalAnimation.isDead)
            {
                yield return HowlTogether();
            }
        }
    }

    // Kan också anropas från ett annat skript, till exempel när flocken ser spelaren:
    //     StartCoroutine(wolfPackAlpha.HowlTogether());
    public IEnumerator HowlTogether()
    {
        SetWalking(false);

        // Vänta tills alfan har stannat
        yield return new WaitForSeconds(0.6f);

        animalAnimation.Howl();

        foreach (WolfPackMember member in packMembers)
        {
            yield return new WaitForSeconds(0.35f);

            if (member != null)
            {
                member.Howl();
            }
        }

        yield return new WaitForSeconds(howlSeconds);

        SetWalking(true);
    }

    private void SetWalking(bool canWalk)
    {
        if (animalWander != null)
        {
            animalWander.enabled = canWalk;
        }
    }
}
