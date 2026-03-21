using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
public class RoadPiece : MonoBehaviour
{
    public string name;
    public BiomeEnum biome;

    // Additional data and logic
    public Transform[] wayPoints;
    public BoxCollider overlapCollider;
    private bool isOverlapping = false;

    void Start()
    {
        isOverlapping = CheckOverlapping();
    }

    void Update()
    {
        // Update logic if necessary
        isOverlapping = CheckOverlapping();
    }

    public bool CheckOverlapping()
    {
        // Define the layer mask for the "RoadPieceBoundingBox" layer
        int layerMask = 1 << LayerMask.NameToLayer("RoadPieceBoundingBox");

        // Get the center and extents of the BoxCollider in world space
        Vector3 center = overlapCollider.gameObject.transform.position;
        Vector3 extents = overlapCollider.size * 0.5f; // Convert size to extents

        // Perform the overlap box check
        Collider[] hitColliders = Physics.OverlapBox(center, extents, transform.rotation, layerMask);

        foreach (var hitCollider in hitColliders)
        {
            // Check if the root of the hit collider is not the same as this object's root
            if (hitCollider.transform.parent != this.transform)
            {
                Debug.Log("Overlapped with " + hitCollider.gameObject.name);
                return true;
            }
        }

        return false;
    }



    // Method to calculate the distance traveled based on waypoints
    public float GetDistanceTraveled(Transform playerTransform)
    {
        float totalDistance = 0f;

        for (int i = 0; i < wayPoints.Length - 1; i++)
        {
            totalDistance += Vector3.Distance(wayPoints[i].position, wayPoints[i + 1].position);
        }

        // Add distance from last waypoint to player position
        totalDistance += Vector3.Distance(wayPoints[wayPoints.Length - 1].position, playerTransform.position);

        return totalDistance;
    }

    void OnDrawGizmos()
    {
        if (overlapCollider == null) return;

        // Get the center and extents of the BoxCollider in world space
        Vector3 center = overlapCollider.gameObject.transform.position;
        Vector3 extents = overlapCollider.size * 0.5f; // Convert size to extents

        // Set Gizmo color based on overlap status
        Gizmos.color = isOverlapping ? Color.red : Color.green;

        // Draw the wire cube for the BoxCollider
        Matrix4x4 originalMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(center, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, extents * 2);
        Gizmos.matrix = originalMatrix;
    }
}
