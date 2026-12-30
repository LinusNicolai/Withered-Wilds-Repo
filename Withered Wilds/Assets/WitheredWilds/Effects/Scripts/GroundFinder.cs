using UnityEngine;

// Hjälper andra skript att hitta marken. Används så här:
//     float groundHeight = GroundFinder.FindHeight(transform.position, transform);
public static class GroundFinder
{
    // Söker rakt neråt efter marken. Träffar på objektet självt räknas inte
    public static float FindHeight(Vector3 position, Transform objectToIgnore)
    {
        Vector3 startPoint = position + Vector3.up * 4f;
        float highestPoint = position.y;
        bool foundGround = false;

        RaycastHit[] hits = Physics.RaycastAll(startPoint, Vector3.down, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in hits)
        {
            bool isOwnCollider = objectToIgnore != null && hit.transform.IsChildOf(objectToIgnore);

            // Spelaren och andra som rör sig är inte mark
            bool isLiving = hit.collider is CharacterController || hit.collider.attachedRigidbody != null;

            if (isOwnCollider || isLiving)
            {
                continue;
            }

            if (!foundGround || hit.point.y > highestPoint)
            {
                highestPoint = hit.point.y;
                foundGround = true;
            }
        }

        return highestPoint;
    }
}
