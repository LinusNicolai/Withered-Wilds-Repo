using UnityEngine;

// En varg i flocken. Den håller sin plats bakom alfan: går när den är nära och springer när den har hamnat efter.
// Dör alfan strövar vargen vidare på egen hand.
[RequireComponent(typeof(AnimalAnimation))]
public class WolfPackMember : MonoBehaviour
{
    public AnimalAnimation alpha;

    // Platsen i flocken, räknat från alfan (meter). x = åt sidan, z = framåt. Minus z är bakom
    public Vector3 placeInPack = new Vector3(2f, 0f, -3f);

    // Vargen står still tills platsen är så här långt bort, så att den inte trippar runt hela tiden
    public float startDistance = 2f;
    public float stopDistance = 0.6f;

    // Längre bort än så här springer den
    public float runDistance = 7f;

    public float turnSpeed = 200f;

    private AnimalAnimation animalAnimation;
    private bool isMoving = false;

    private void Start()
    {
        animalAnimation = GetComponent<AnimalAnimation>();
    }

    private void Update()
    {
        if (animalAnimation.isDead)
        {
            return;
        }

        if (alpha == null || alpha.isDead)
        {
            LeavePack();
            return;
        }

        Vector3 wantedPosition = alpha.transform.position + alpha.transform.rotation * placeInPack;
        Vector3 toPlace = wantedPosition - transform.position;
        toPlace.y = 0f;

        float distance = toPlace.magnitude;

        if (distance > startDistance)
        {
            isMoving = true;
        }

        if (distance < stopDistance)
        {
            isMoving = false;
        }

        if (isMoving)
        {
            MoveTowards(toPlace, distance);
        }
    }

    public void Howl()
    {
        // Bara vargar som står still ylar
        if (!isMoving && !animalAnimation.isDead)
        {
            animalAnimation.Howl();
        }
    }

    private void MoveTowards(Vector3 toPlace, float distance)
    {
        // Lite snabbare än alfan, så att vargen hinner ikapp
        float speed = alpha.walkSpeed * 1.2f;

        if (distance > runDistance)
        {
            speed = animalAnimation.runSpeed;
        }

        Quaternion wantedRotation = Quaternion.LookRotation(toPlace);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, wantedRotation, turnSpeed * Time.deltaTime);

        Vector3 nextPosition = transform.position + transform.forward * speed * Time.deltaTime;
        float groundHeight = GroundFinder.FindHeight(nextPosition, transform);

        // Gå inte uppför väggar eller ner i vattnet
        bool isTooSteep = Mathf.Abs(groundHeight - transform.position.y) > 0.8f;
        bool isWater = groundHeight < 0.3f;

        if (isTooSteep || isWater)
        {
            isMoving = false;
            return;
        }

        nextPosition.y = Mathf.Lerp(transform.position.y, groundHeight, 12f * Time.deltaTime);
        transform.position = nextPosition;
    }

    private void LeavePack()
    {
        AnimalWander animalWander = GetComponent<AnimalWander>();

        if (animalWander != null)
        {
            animalWander.enabled = true;
        }

        enabled = false;
    }
}
