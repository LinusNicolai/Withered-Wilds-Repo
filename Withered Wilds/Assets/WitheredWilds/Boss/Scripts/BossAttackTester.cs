using System.Collections.Generic;
using UnityEngine;

// En attack: vad klippet heter och vilka tider som gäller (i sekunder)
public class BossAttack
{
    public string clipName;
    public float clipLength;

    // Så länge får bossen vända sig mot spelaren. Sedan är riktningen låst.
    public float aimTime;

    // Mellan de här tiderna gör attacken skada
    public float damageStart;
    public float damageEnd;


    public BossAttack(string clipName, float clipLength, float aimTime, float damageStart, float damageEnd)
    {
        this.clipName = clipName;
        this.clipLength = clipLength;
        this.aimTime = aimTime;
        this.damageStart = damageStart;
        this.damageEnd = damageEnd;
    }
}


// Testar bossen: den siktar på spelaren och gör en attack i taget, om och om igen.
// Lägg skriptet på bossen.
public class BossAttackTester : MonoBehaviour
{
    public Transform player;
    public Transform arenaCenter;
    public Animator bossAnimator;

    // Bossens ljud. Får vara tom
    public BossSounds bossSounds;

    // Ringen på marken som varnar innan bossen kommer upp under spelaren. Får vara tom.
    public GameObject warningCircle;

    // Kryssa i rutan på draken, men inte på drakormen
    public bool isPhaseTwo = false;

    public float turnSpeed = 120f;
    public float pauseBetweenAttacks = 1.5f;

    // Sant medan attacken gör skada. BossHitbox läser det här.
    public bool isDangerousNow = false;


    private List<BossAttack> allAttacks = new List<BossAttack>();
    private BossAttack currentAttack;
    private int attackNumber = 0;
    private float attackTimer = 0f;
    private bool hasReturnedToIdle = false;
    private bool hasPlayedSound = false;

    // Hålet i Attack_Erupt ligger så här långt bakom bossens mitt
    private const float DistanceToHole = 23f;


    private void Start()
    {
        // Är rutan Player tom letar skriptet upp den som har taggen Player
        if (player == null)
        {
            FindPlayer();
        }

        if (isPhaseTwo == true)
        {
            AddPhaseTwoAttacks();
        }
        else
        {
            AddPhaseOneAttacks();
        }

        StartAttack();
    }


    private void FindPlayer()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }
    }


    private void Update()
    {
        // Utan spelare har bossen inget att sikta på
        if (player == null)
        {
            FindPlayer();
            return;
        }

        attackTimer = attackTimer + Time.deltaTime;

        // Bossen får bara sikta i början av attacken. Annars går det inte att hinna undan.
        bool isAiming = attackTimer < currentAttack.aimTime;
        bool isWaiting = attackTimer > currentAttack.clipLength;

        if (isAiming == true || isWaiting == true)
        {
            TurnTowardsPlayer();
        }

        // Gör attacken skada just nu?
        isDangerousNow = attackTimer > currentAttack.damageStart && attackTimer < currentAttack.damageEnd;

        // Spela ljudet precis när attacken börjar göra skada
        if (bossSounds != null && hasPlayedSound == false && attackTimer > currentAttack.damageStart)
        {
            bossSounds.PlayForAttack(currentAttack.clipName);
            hasPlayedSound = true;
        }

        // Ta bort varningen när bossen kommer upp
        if (warningCircle != null && attackTimer > currentAttack.damageStart)
        {
            warningCircle.SetActive(false);
        }

        // Efter dyket är bossen under marken. Då kommer nästa attack direkt, utan paus.
        bool isUnderground = currentAttack.clipName == "Attack_Dive";

        if (isWaiting == true && isUnderground == true)
        {
            StartNextAttack();
            return;
        }

        // Klippet är slut: stå och vänta en stund
        if (isWaiting == true && hasReturnedToIdle == false)
        {
            PlayClip("Idle");
            hasReturnedToIdle = true;
        }

        if (attackTimer > currentAttack.clipLength + pauseBetweenAttacks)
        {
            StartNextAttack();
        }
    }


    private void StartNextAttack()
    {
        attackNumber = attackNumber + 1;

        // Börja om från början när alla attacker är gjorda
        if (attackNumber >= allAttacks.Count)
        {
            attackNumber = 0;
        }

        StartAttack();
    }


    private void StartAttack()
    {
        currentAttack = allAttacks[attackNumber];
        attackTimer = 0f;
        hasReturnedToIdle = false;
        hasPlayedSound = false;

        if (currentAttack.clipName == "Attack_Erupt" && player != null)
        {
            MoveHoleToPlayer();
        }

        PlayClip(currentAttack.clipName);
    }


    private void PlayClip(string clipName)
    {
        // Byt klipp mjukt på 0,2 sekunder. Bossen ska inte glida under marken, så Erupt byter direkt.
        float blendTime = 0.2f;

        if (clipName == "Attack_Erupt")
        {
            blendTime = 0f;
        }

        bossAnimator.CrossFadeInFixedTime(clipName, blendTime);
    }


    private void TurnTowardsPlayer()
    {
        Vector3 directionToPlayer = player.position - transform.position;
        directionToPlayer.y = 0f;

        Quaternion wantedRotation = Quaternion.LookRotation(directionToPlayer);

        transform.rotation = Quaternion.RotateTowards(transform.rotation, wantedRotation, turnSpeed * Time.deltaTime);
    }


    // Flyttar bossen så att hålet hamnar precis där spelaren står
    private void MoveHoleToPlayer()
    {
        // Bossen faller in mot mitten, så att den alltid stannar kvar i arenan
        Vector3 directionToCenter = arenaCenter.position - player.position;
        directionToCenter.y = 0f;

        // Står spelaren mitt i arenan spelar det ingen roll åt vilket håll bossen faller
        if (directionToCenter.magnitude < 1f)
        {
            directionToCenter = Vector3.forward;
        }

        directionToCenter = directionToCenter.normalized;

        Vector3 holePosition = player.position;
        holePosition.y = arenaCenter.position.y;

        transform.position = holePosition + directionToCenter * DistanceToHole;
        transform.rotation = Quaternion.LookRotation(directionToCenter);

        if (warningCircle != null)
        {
            warningCircle.transform.position = holePosition;
            warningCircle.SetActive(true);
        }
    }


    private void AddPhaseOneAttacks()
    {
        // Ordning: klippets namn, längd, siktar till, skada från, skada till
        allAttacks.Add(new BossAttack("Attack_Bite", 2.88f, 0.55f, 1.16f, 1.34f));
        allAttacks.Add(new BossAttack("Attack_Tail_Sweep", 4.2f, 0.6f, 1.3f, 2.9f));
        allAttacks.Add(new BossAttack("Attack_Bite_Combo", 3.9f, 0.45f, 0.74f, 2.8f));
        allAttacks.Add(new BossAttack("Attack_Tail_Slam", 4f, 0.75f, 1.46f, 1.66f));
        allAttacks.Add(new BossAttack("Attack_Breath", 4.1f, 1f, 1.28f, 2.95f));
        allAttacks.Add(new BossAttack("Attack_Dive", 3f, 0.6f, 1.06f, 1.6f));
        allAttacks.Add(new BossAttack("Attack_Erupt", 4.4f, 0f, 1f, 2.5f));
    }


    private void AddPhaseTwoAttacks()
    {
        // Ordning: klippets namn, längd, siktar till, skada från, skada till
        allAttacks.Add(new BossAttack("Attack_Bite_Dive", 3.4f, 0.7f, 1.14f, 1.82f));
        allAttacks.Add(new BossAttack("Attack_Wing_Slam", 5f, 0.7f, 1.14f, 2.96f));
        allAttacks.Add(new BossAttack("Attack_Gust", 3.1f, 0.9f, 1.05f, 2.35f));
        allAttacks.Add(new BossAttack("Attack_Body_Slam", 4.4f, 1f, 1.58f, 1.92f));
        allAttacks.Add(new BossAttack("Attack_Breath_Line", 3.9f, 1f, 1.32f, 2.5f));
    }
}
