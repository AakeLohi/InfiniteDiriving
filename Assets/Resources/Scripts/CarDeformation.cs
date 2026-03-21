using UnityEngine;
using UnityEngine.Events;

public class CarDeformation : MonoBehaviour
{
    [Range(0, 10)]
    public float deformRadius = 0.2f;
    [Range(0, 10)]
    public float maxDeform = 0.1f;
    [Range(0, 1)]
    public float damageFalloff = 1;
    [Range(0, 10)]
    public float damageMultiplier = 1;
    [Range(0, 100000)]
    public float minDamage = 1;

    public AudioClip[] collisionSounds;
    public GameObject[] collisionParticles;

    private MeshFilter carMeshFilter;
    private MeshCollider carMeshCollider;
    private Vector3[] startingVertices;
    private Vector3[] meshVertices;

    private Vector3 carCenter; // Pre-calculated mesh center

    public UnityEvent onCollision;

    void Start()
    {
        carMeshFilter = GetComponent<MeshFilter>();
        carMeshCollider = GetComponent<MeshCollider>();

        startingVertices = carMeshFilter.mesh.vertices;
        meshVertices = carMeshFilter.mesh.vertices;

        // Calculate the center of the mesh once
        carCenter = CalculateMeshCenter();
    }

    // Pre-calculate the center of the mesh
    private Vector3 CalculateMeshCenter()
    {
        // Create a new bounds object with the first vertex as its starting point
        Bounds bounds = new Bounds(startingVertices[0], Vector3.zero);

        // Expand the bounds to include all vertices
        foreach (Vector3 vertex in startingVertices)
        {
            bounds.Encapsulate(vertex);
        }

        // Return the center of the bounds
        return bounds.center;
    }

        // Deform a point based on its position and relative velocity
    public void DeformPoint(Vector3 pointPosition, Vector3 relativeVelocity, float collisionPower)
    {
        // Calculate the falloff based on the speed of the impact
        float speed = collisionPower * 0.2f;

        // Scale deformRadius and damageFalloff based on the velocity
        float dynamicDeformRadius = deformRadius * speed; // Increase deform radius with speed
        float dynamicDamageFalloff = 2; // Steeper falloff for high speeds

        for (int i = 0; i < meshVertices.Length; i++)
        {
            Vector3 vertexPosition = meshVertices[i];
            float distanceFromCollision = Vector3.Distance(vertexPosition, pointPosition);
            float distanceFromOriginal = Vector3.Distance(startingVertices[i], vertexPosition);

            if (distanceFromCollision < dynamicDeformRadius) // If within dynamically scaled deform radius
            {
                // Apply falloff based on dynamic damage falloff and distance
                float falloff = Mathf.Pow(1 - (distanceFromCollision / dynamicDeformRadius), dynamicDamageFalloff);
                float relativeDamageMultiplier = damageMultiplier * collisionPower;

                // Calculate deformation direction
                Vector3 collisionDirection = -relativeVelocity;
                Vector3 toCenterDirection = (carCenter - vertexPosition).normalized * 0.5f; // Small pull towards the center

                Vector3 deformDirection = toCenterDirection; // Flatten the deformation along the direction

                // Apply deformation amount
                float deformAmount = relativeDamageMultiplier * falloff;
                deformAmount = Mathf.Clamp(deformAmount, 0, maxDeform - distanceFromOriginal); // Constrain total deformation

                meshVertices[i] += deformDirection * deformAmount; // Apply deformation
            }
        }

        UpdateMeshVertices();
    }

    void OnCollisionEnter(Collision collision)
    {
        float collisionPower = collision.impulse.magnitude;
        if (collisionPower > minDamage)
        {
            if (collisionSounds.Length > 0)
                AudioSource.PlayClipAtPoint(collisionSounds[Random.Range(0, collisionSounds.Length)], transform.position, 0.5f);

            // 50% chance to not spawn a particle effect
            if (Random.value > 0.8f) return;

            // Choose a random contact point
            ContactPoint point = collision.contacts[Random.Range(0, collision.contacts.Length)];

            // Deform the point based on its position and velocity
            DeformPoint(transform.InverseTransformPoint(point.point), collision.relativeVelocity, collisionPower * 0.01f);

            // Normalize collision power to a reasonable range
            float normalizedPower = Mathf.Log(collisionPower + 1) / Mathf.Log(minDamage + 2);
            normalizedPower = Mathf.Clamp01(normalizedPower);

            // Determine particle index with randomness
            int baseIndex = Mathf.FloorToInt(normalizedPower * (collisionParticles.Length - 1));
            int randomOffset = Random.Range(-1, 1); // Slight randomness (-1, 0, 1)
            int particleIndex = Mathf.Clamp(baseIndex + randomOffset, 0, collisionParticles.Length - 1);

            // Spawn particle effect at the chosen contact point
            Instantiate(collisionParticles[particleIndex], point.point, Quaternion.identity, transform);
        }
    }


    void UpdateMeshVertices()
    {
        carMeshFilter.mesh.vertices = meshVertices;
        carMeshFilter.mesh.RecalculateNormals(); // Ensure smooth lighting after deformation
        carMeshCollider.sharedMesh = carMeshFilter.mesh; // Update collider to match new mesh
    }
}
