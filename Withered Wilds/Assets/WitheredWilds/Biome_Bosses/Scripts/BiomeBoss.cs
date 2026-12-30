using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Hjärnan i de fem biom-bossarna. Bossen står och väntar tills spelaren går in på boss-ytan.
//
// Så här gör spelarens vapen skada på bossen:
//     biomeBoss.TakeDamage(10f);
//
// När bossen träffar spelaren anropas den här metoden på spelarens skript, om den finns:
//     public void TakeDamage(float damage)
public class BiomeBoss : MonoBehaviour
{
    [Header("Delar")]
    public Animator animator;
    public AudioSource audioSource;

    [Header("Strid")]
    public float maxHealth = 300f;
    public float currentHealth = 300f;
    public BiomeBossAttack[] attacks;

    [Header("Rörelse")]
    public float walkSpeed = 1.2f;
    public float runSpeed = 10f;
    public float turnSpeed = 110f;

    // Animationen som används när bossen har bråttom. Åskörnen flyger i stället för att springa
    public string runClipName = "Run";

    // Närmare än så här går bossen inte (meter)
    public float comfortDistance = 4f;

    [Header("Boss-ytan")]
    public Vector3 arenaCenter;
    public float arenaRadius = 60f;

    [Header("När bossen dör")]
    public SealElement element;
    public TreeGate treeGate;
    public BossMusic bossMusic;

    [Header("Ljud")]
    public AudioClip[] roarSounds;
    public AudioClip[] hurtSounds;
    public AudioClip[] deathSounds;

    public bool isDead = false;
    public bool isFighting = false;

    // Åskörnen vrålar redan när den landar, så den behöver inte vråla en gång till
    public bool roarsWhenFightStarts = true;

    private Transform player;
    private Vector3 homePosition;
    private Quaternion homeRotation;
    private string currentClip = "";
    private int lastAttackNumber = -1;
    private bool hasHitPlayer = false;

    private void Start()
    {
        homePosition = transform.position;
        homeRotation = transform.rotation;
        currentHealth = maxHealth;

        if (arenaCenter == Vector3.zero)
        {
            arenaCenter = transform.position;
        }

        PlayClip("Idle");
    }

    // ============================================================ Börja och sluta

    // Anropas av BiomeBossArea när spelaren går in på boss-ytan
    public void StartFight(Transform newPlayer)
    {
        if (isDead || isFighting)
        {
            return;
        }

        // Bossen kan vara på väg hem. Då avbryter den det
        StopAllCoroutines();

        player = newPlayer;
        isFighting = true;
        StartCoroutine(Fight());
    }

    // Anropas när spelaren lämnar boss-ytan eller dör
    public void StopFight()
    {
        if (isDead || !isFighting)
        {
            return;
        }

        StopAllCoroutines();
        isFighting = false;

        // Bossen går hem och blir frisk igen
        currentHealth = maxHealth;
        StartCoroutine(GoHome());
    }

    // Flyttar hem bossen direkt, till exempel när spelaren har dött
    public void ReturnHomeNow()
    {
        StopAllCoroutines();

        isFighting = false;
        currentHealth = maxHealth;

        transform.position = homePosition;
        transform.rotation = homeRotation;

        PlayClip("Idle");
    }

    // De här två används av StormEntrance när åskörnen gör entré
    public void PlayAnimation(string clipName)
    {
        PlayClip(clipName);
    }

    public void PlayRoarSound()
    {
        PlayRandomSound(roarSounds);
    }

    private IEnumerator Fight()
    {
        yield return TurnToPlayer(0.6f);

        if (roarsWhenFightStarts)
        {
            PlayRoarSound();
            yield return PlayAndWait("Roar");
        }

        while (!isDead)
        {
            BiomeBossAttack attack = ChooseAttack();

            if (attack == null)
            {
                yield return MoveTowardsPlayer(0.4f);
                continue;
            }

            yield return DoAttack(attack);
            yield return Rest(attack.restSeconds);
        }
    }

    private IEnumerator GoHome()
    {
        while (FlatDistance(transform.position, homePosition) > 1f)
        {
            PlayClip("Walk");
            TurnTowards(homePosition, 3f);
            MoveForward(walkSpeed * 2f);
            yield return null;
        }

        transform.rotation = homeRotation;
        PlayClip("Idle");
    }

    // ============================================================ Välja attack

    private BiomeBossAttack ChooseAttack()
    {
        float distance = FlatDistance(transform.position, player.position);
        bool playerIsBehind = AngleToPlayer() > 115f;

        List<int> possibleAttacks = new List<int>();

        for (int attackNumber = 0; attackNumber < attacks.Length; attackNumber++)
        {
            BiomeBossAttack attack = attacks[attackNumber];
            bool isRightDistance = distance >= attack.shortestRange && distance <= attack.longestRange;
            bool isRightSide = !attack.onlyBehind || playerIsBehind;

            // Samma attack kommer inte två gånger i rad om det finns något annat att välja
            if (isRightDistance && isRightSide && attackNumber != lastAttackNumber)
            {
                possibleAttacks.Add(attackNumber);
            }
        }

        if (possibleAttacks.Count == 0)
        {
            lastAttackNumber = -1;
            return null;
        }

        lastAttackNumber = possibleAttacks[Random.Range(0, possibleAttacks.Count)];
        return attacks[lastAttackNumber];
    }

    // ============================================================ Göra en attack

    private IEnumerator DoAttack(BiomeBossAttack attack)
    {
        if (!attack.onlyBehind)
        {
            yield return TurnToPlayer(0.7f);
        }

        hasHitPlayer = false;

        StartCoroutine(PlaySoundLater(attack.startSound, attack.startSoundTime));
        StartCoroutine(CreateWave(attack));
        StartCoroutine(CreateExtraEffects(attack));
        StartCoroutine(CreateProjectiles(attack));
        StartCoroutine(CreateStrikes(attack));

        PlayClip(attack.clipName);

        float clipLength = FindClipLength(attack.clipName);
        float secondsPassed = 0f;

        Vector3 leapStartPosition = transform.position;
        Vector3 leapEndPosition = transform.position;
        bool hasStartedLeap = false;

        while (secondsPassed < clipLength)
        {
            secondsPassed += Time.deltaTime;

            // Språnget siktar på platsen där spelaren står precis när bossen hoppar
            if (attack.longestLeap > 0f && secondsPassed >= attack.leapStart)
            {
                if (!hasStartedLeap)
                {
                    hasStartedLeap = true;
                    leapStartPosition = transform.position;
                    leapEndPosition = FindLeapTarget(attack);
                }

                float progress = Mathf.InverseLerp(attack.leapStart, attack.leapEnd, secondsPassed);

                MoveTo(Vector3.Lerp(leapStartPosition, leapEndPosition, Mathf.SmoothStep(0f, 1f, progress)));
            }

            CheckHit(attack, secondsPassed);
            yield return null;
        }

        if (attack.isCharge)
        {
            yield return Charge(attack);
        }
    }

    private void CheckHit(BiomeBossAttack attack, float secondsPassed)
    {
        if (attack.hitPart == null || attack.hitTimes == null)
        {
            return;
        }

        foreach (float hitTime in attack.hitTimes)
        {
            bool isDangerousNow = secondsPassed >= hitTime && secondsPassed <= hitTime + attack.hitLength;

            if (isDangerousNow && IsTouchingPlayer(attack))
            {
                HitPlayer(attack);
            }

            // Mellan två slag kan spelaren bli träffad igen
            if (secondsPassed > hitTime + attack.hitLength && secondsPassed < hitTime + attack.hitLength + 0.1f)
            {
                hasHitPlayer = false;
            }
        }
    }

    // Rakt fram i hög fart. Springer bossen ut ur ytan slår den i kanten och blir yr
    private IEnumerator Charge(BiomeBossAttack attack)
    {
        float secondsPassed = 0f;

        hasHitPlayer = false;

        if (attack.chargeClipName != "")
        {
            PlayClip(attack.chargeClipName);
        }
        else
        {
            PlayClip(runClipName);
        }

        while (secondsPassed < attack.chargeSeconds)
        {
            secondsPassed += Time.deltaTime;

            // Svänger bara lite, så att det går att kasta sig åt sidan
            TurnTowards(player.position, 0.12f);
            MoveForward(runSpeed);

            if (IsTouchingPlayer(attack))
            {
                HitPlayer(attack);
            }

            if (FlatDistance(transform.position, arenaCenter) > arenaRadius)
            {
                yield return GetStunned(3f);
                yield break;
            }

            yield return null;
        }

        if (attack.chargeEndClipName != "")
        {
            yield return PlayAndWait(attack.chargeEndClipName);
        }
    }

    private bool IsTouchingPlayer(BiomeBossAttack attack)
    {
        if (hasHitPlayer || attack.hitPart == null)
        {
            return false;
        }

        Vector3 playerMiddle = player.position + Vector3.up;

        return Vector3.Distance(attack.hitPart.position, playerMiddle) < attack.hitRadius + 0.4f;
    }

    private void HitPlayer(BiomeBossAttack attack)
    {
        hasHitPlayer = true;
        player.SendMessage("TakeDamage", attack.damage, SendMessageOptions.DontRequireReceiver);
        PlaySound(attack.hitSound);
    }

    // ============================================================ Vågor, projektiler och nedslag

    private IEnumerator CreateWave(BiomeBossAttack attack)
    {
        if (attack.wavePrefab == null)
        {
            yield break;
        }

        yield return new WaitForSeconds(attack.waveTime);

        Vector3 position = transform.position + transform.forward * attack.waveDistanceInFront;
        GameObject waveObject = Instantiate(attack.wavePrefab, position, Quaternion.identity);

        ShockWave wave = waveObject.GetComponent<ShockWave>();
        wave.biggestRadius = attack.waveRadius;
        wave.damage = attack.damage;

        PlaySound(attack.hitSound);
    }

    // Rader i marken, vattenväggar, lavapölar och åskklot. De sköter sig själva när de har skapats
    private IEnumerator CreateExtraEffects(BiomeBossAttack attack)
    {
        if (attack.effectPrefab == null)
        {
            yield break;
        }

        yield return new WaitForSeconds(attack.effectTime);

        for (int effectNumber = 0; effectNumber < attack.effectAmount; effectNumber++)
        {
            float angle = 0f;

            if (attack.effectSpreadAngle >= 360f)
            {
                // Lika långt mellan alla, hela vägen runt
                angle = 360f * effectNumber / attack.effectAmount;
            }
            else if (attack.effectAmount > 1)
            {
                float place = effectNumber / (attack.effectAmount - 1f);
                angle = Mathf.Lerp(-attack.effectSpreadAngle / 2f, attack.effectSpreadAngle / 2f, place);
            }

            Quaternion rotation = transform.rotation * Quaternion.Euler(0f, angle, 0f);
            Vector3 position = transform.position + rotation * Vector3.forward * attack.effectDistance;
            position.y = GroundFinder.FindHeight(position, transform) + attack.effectHeight;

            GameObject effect = Instantiate(attack.effectPrefab, position, rotation);
            effect.SendMessage("SetDamage", attack.damage, SendMessageOptions.DontRequireReceiver);
        }
    }

    private IEnumerator CreateProjectiles(BiomeBossAttack attack)
    {
        if (attack.projectilePrefab == null)
        {
            yield break;
        }

        float secondsPassed = 0f;

        foreach (float projectileTime in attack.projectileTimes)
        {
            yield return new WaitForSeconds(projectileTime - secondsPassed);
            secondsPassed = projectileTime;

            for (int number = 0; number < attack.projectilesEachTime; number++)
            {
                ThrowProjectile(attack, number);
            }

            PlaySound(attack.hitSound);
        }
    }

    private void ThrowProjectile(BiomeBossAttack attack, int number)
    {
        Vector3 startPosition = attack.projectileStart.position + transform.forward * 1.2f;
        Vector3 toPlayer = player.position + Vector3.up - startPosition;

        float angle = 0f;

        if (attack.projectilesEachTime > 1)
        {
            float place = number / (attack.projectilesEachTime - 1f);
            angle = Mathf.Lerp(-attack.spreadAngle / 2f, attack.spreadAngle / 2f, place);
        }

        Quaternion rotation = Quaternion.AngleAxis(angle, Vector3.up) * Quaternion.LookRotation(toPlayer);
        GameObject projectileObject = Instantiate(attack.projectilePrefab, startPosition, rotation);

        Projectile projectile = projectileObject.GetComponent<Projectile>();
        projectile.damage = attack.damage;

        if (attack.upwardSpeed > 0f)
        {
            projectile.AddUpwardSpeed(attack.upwardSpeed);
        }
    }

    private IEnumerator CreateStrikes(BiomeBossAttack attack)
    {
        if (attack.strikePrefab == null)
        {
            yield break;
        }

        yield return new WaitForSeconds(attack.strikeTime);

        for (int strikeNumber = 0; strikeNumber < attack.strikeAmount; strikeNumber++)
        {
            Vector3 position = player.position;

            // Det första nedslaget siktar på spelaren, resten hamnar runt omkring
            if (strikeNumber > 0)
            {
                Vector2 randomPoint = Random.insideUnitCircle * 6f;
                position += new Vector3(randomPoint.x, 0f, randomPoint.y);
            }

            position.y = GroundFinder.FindHeight(position, player);

            GameObject strikeObject = Instantiate(attack.strikePrefab, position, Quaternion.identity);
            strikeObject.GetComponent<GroundStrike>().damage = attack.damage;

            yield return new WaitForSeconds(attack.secondsBetweenStrikes);
        }
    }

    // ============================================================ Skada på bossen

    public void TakeDamage(float damage)
    {
        if (isDead)
        {
            return;
        }

        currentHealth -= damage;
        PlayRandomSound(hurtSounds);

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    // Kan anropas när spelaren gör något extra bra, till exempel blockerar i rätt ögonblick
    public IEnumerator GetStunned(float seconds)
    {
        PlayRandomSound(hurtSounds);
        PlayClip("Stunned");
        yield return new WaitForSeconds(seconds);
    }

    private void Die()
    {
        isDead = true;
        isFighting = false;

        StopAllCoroutines();
        PlayRandomSound(deathSounds);
        PlayClip("Die");

        // Sigillet på porten till världsträdet slocknar
        if (treeGate != null)
        {
            treeGate.BreakSeal(element);
        }

        if (bossMusic != null)
        {
            bossMusic.BossIsDefeated();
        }
    }

    // ============================================================ Rörelse

    private IEnumerator MoveTowardsPlayer(float seconds)
    {
        float secondsPassed = 0f;

        while (secondsPassed < seconds)
        {
            secondsPassed += Time.deltaTime;

            float distance = FlatDistance(transform.position, player.position);
            TurnTowards(player.position, 1f);

            if (distance < comfortDistance)
            {
                PlayClip("Idle");
            }
            else if (distance > 11f)
            {
                PlayClip(runClipName);
                MoveForward(runSpeed * 0.7f);
            }
            else
            {
                PlayClip("Walk");
                MoveForward(walkSpeed * 1.6f);
            }

            yield return null;
        }
    }

    private IEnumerator Rest(float seconds)
    {
        float secondsPassed = 0f;

        PlayClip("Idle");

        while (secondsPassed < seconds)
        {
            secondsPassed += Time.deltaTime;
            TurnTowards(player.position, 0.4f);
            yield return null;
        }
    }

    private IEnumerator TurnToPlayer(float longestTime)
    {
        float secondsPassed = 0f;

        while (secondsPassed < longestTime && AngleToPlayer() > 8f)
        {
            secondsPassed += Time.deltaTime;
            TurnTowards(player.position, 1.6f);
            yield return null;
        }
    }

    private void TurnTowards(Vector3 target, float speedFactor)
    {
        Vector3 direction = target - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.01f)
        {
            return;
        }

        Quaternion wantedRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, wantedRotation, turnSpeed * speedFactor * Time.deltaTime);
    }

    private void MoveForward(float speed)
    {
        MoveTo(transform.position + transform.forward * speed * Time.deltaTime);
    }

    // Flyttar bossen och ställer den på marken
    private void MoveTo(Vector3 position)
    {
        float groundHeight = GroundFinder.FindHeight(position, transform);

        position.y = Mathf.Lerp(transform.position.y, groundHeight, 14f * Time.deltaTime);
        transform.position = position;
    }

    private Vector3 FindLeapTarget(BiomeBossAttack attack)
    {
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;

        // Landa precis framför spelaren och hoppa inte längre än bossen orkar
        float distance = Mathf.Clamp(toPlayer.magnitude - 1.5f, 0f, attack.longestLeap);

        return transform.position + toPlayer.normalized * distance;
    }

    private float AngleToPlayer()
    {
        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;

        return Vector3.Angle(transform.forward, toPlayer);
    }

    private float FlatDistance(Vector3 from, Vector3 to)
    {
        from.y = 0f;
        to.y = 0f;
        return Vector3.Distance(from, to);
    }

    // ============================================================ Animationer och ljud

    private void PlayClip(string clipName)
    {
        bool isLooping = clipName == "Idle" || clipName == "Walk" || clipName == runClipName || clipName == "Stunned";

        // Åskörnens segelflygning och störtdykning
        isLooping = isLooping || clipName == "Glide" || clipName == "Dive";

        // Börja inte om ett klipp som redan spelas i en slinga
        if (isLooping && currentClip == clipName)
        {
            return;
        }

        currentClip = clipName;
        animator.CrossFadeInFixedTime(clipName, 0.18f, 0, 0f);
    }

    private IEnumerator PlayAndWait(string clipName)
    {
        PlayClip(clipName);
        yield return new WaitForSeconds(FindClipLength(clipName));
    }

    private float FindClipLength(string clipName)
    {
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip.name == clipName)
            {
                return clip.length;
            }
        }

        return 1f;
    }

    private IEnumerator PlaySoundLater(AudioClip sound, float seconds)
    {
        yield return new WaitForSeconds(seconds);
        PlaySound(sound);
    }

    private void PlayRandomSound(AudioClip[] sounds)
    {
        if (sounds != null && sounds.Length > 0)
        {
            PlaySound(sounds[Random.Range(0, sounds.Length)]);
        }
    }

    private void PlaySound(AudioClip sound)
    {
        if (sound != null && audioSource != null)
        {
            audioSource.PlayOneShot(sound);
        }
    }
}
