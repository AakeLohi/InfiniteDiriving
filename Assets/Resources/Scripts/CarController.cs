using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("References")]
    public Transform[] frontWheels; // Front Left, Front Right
    public Transform[] rearWheels; // Rear Left, Rear Right

    [Header("Car Settings")]
    public float topSpeed = 50f;
    public float acceleration = 30f;
    public float brakeForce = 20f;
    public float steeringAngle = 30f;
    public AnimationCurve accelerationCurve; // Curve for smoother acceleration
    public float suspensionHeight = 0.4f;
    public float suspensionForce = 300f;
    public float suspensionDamping = 15f; // Damping force to resist oscillations
    public float tireGrip = 0.5f; // Multiplier for tire friction
    public float tireMass = 2f; // Multiplier for tire friction
    public float tireRadius = 0.26f;

    public enum DriveType { FrontWheelDrive, RearWheelDrive, AllWheelDrive }
    public DriveType driveType = DriveType.AllWheelDrive; // Default to All-Wheel Drive

    [Header("Debug")]
    public bool isGrounded;

    private Rigidbody rb;
    private float currentSpeed;
    private Vector2 input;
    private bool isBraking;
    private float steering;

    // Private variable to track the speed of the motorized wheels
    private float motorizedWheelSpeed;

    private int layerMask;

    public float steeringSpeedFactor = 1f; // This factor will reduce steering as speed increases

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        Vector3 middle = Vector3.zero;
        foreach (Transform t in frontWheels) middle += t.localPosition;
        foreach (Transform t in rearWheels) middle += t.localPosition;
        middle /= (frontWheels.Length + rearWheels.Length); // Average position of tires
        middle.y = 0.1f;
        rb.centerOfMass = middle; // Set center of mass
        Vector2 input = TouchInput.Instance.GetInputVector();
        layerMask = ~(1 << gameObject.layer); // Exclude only this layer
    }

    private void Update()
    {
        // Gather input (replace with mobile controls as needed)
        if (TouchInput.Instance != null)
        {
            input = TouchInput.Instance.GetInputVector();
        }
        else
        {
            input.y = Input.GetAxis("Vertical");
            input.x = Input.GetAxis("Horizontal");
            isBraking = Input.GetKey(KeyCode.Space);
        }
    }

    private void FixedUpdate()
    {
        currentSpeed = rb.velocity.magnitude;

        isGrounded = false;
        // Apply forces to front wheels and rear wheels based on drive type
        foreach (Transform wheel in frontWheels)
        {
            ApplyTireForces(wheel, true); // Front wheels always steer
        }

        foreach (Transform wheel in rearWheels)
        {
            ApplyTireForces(wheel, false); // Rear wheels are non-steering
        }

        ApplySteering();
    }

    private void RotateWheel(Transform wheel, bool isMotorized)
    {
        // Get the wheel's velocity at its position
        Vector3 wheelVelocity = rb.GetPointVelocity(wheel.position);
        
        // Use the Z component of the local velocity to determine the speed in the direction of the wheel
        float wheelSpeed = transform.InverseTransformDirection(wheelVelocity).z;

        if (isMotorized && input.y != 0)
        {
            // If the car is nearly stationary, directly use motorizedWheelSpeed to spin the wheel
            if (Mathf.Abs(wheelSpeed) < 0.1f)
            {
                wheelSpeed = motorizedWheelSpeed * input.y;
            }
            else
            {
                // Blend motorized speed with actual wheel speed based on how fast the car is moving
                float speedFactor = Mathf.Clamp01(Mathf.Abs(wheelSpeed) / motorizedWheelSpeed); // Blend factor, limits between 0 and 1
                wheelSpeed = Mathf.Lerp(wheelSpeed, motorizedWheelSpeed * input.y, speedFactor);
            }
        }

        // Calculate the wheel's circumference (2 * pi * radius)
        float wheelCircumference = 2f * Mathf.PI * tireRadius;

        // Calculate how much the wheel should rotate based on its speed and the wheel's circumference
        float rotationAmount = wheelSpeed / wheelCircumference * Time.fixedDeltaTime;

        // Apply the calculated rotation to the wheel's local rotation around the X-axis
        wheel.Rotate(Vector3.right, rotationAmount * 360f);
    }

    private void ApplyTireForces(Transform wheel, bool isFrontWheel)
    {
        RaycastHit hit;
        bool rayDidHit = Physics.Raycast(wheel.position, -wheel.up, out hit, suspensionHeight, layerMask);
        Vector3 wheelVelocity = rb.GetPointVelocity(wheel.position);
        Transform wheelChild = wheel.GetChild(0);
        RotateWheel(wheelChild, (isFrontWheel && (driveType == DriveType.FrontWheelDrive || driveType == DriveType.AllWheelDrive)) || 
                            (!isFrontWheel && (driveType == DriveType.RearWheelDrive || driveType == DriveType.AllWheelDrive)));

        if (rayDidHit)
        {   
            isGrounded = true;

            // Calculate the new local position for the child object
            Vector3 newLocalPosition = wheelChild.localPosition;
            newLocalPosition.y = -hit.distance + tireRadius;
            wheelChild.localPosition = newLocalPosition;

            float alignmentFactor = Mathf.Clamp01(Vector3.Dot(wheel.up, hit.normal)); //THE ALIGNMENT OF THE TIRES SUSPENSION DIRECTION TO THE GROUND HIT(HOW TILTED THE TIRE HITTING THE GROUND IS)

            // Suspension force
            float offset = suspensionHeight - hit.distance;
            float suspensionVelocity = Vector3.Dot(wheel.up, wheelVelocity);
            float force = (offset * suspensionForce) - (suspensionVelocity * suspensionDamping);

            Vector3 suspensionForceVector = wheel.up * force * alignmentFactor;

            // Lateral grip force
            float lateralVelocity = Vector3.Dot(wheel.right, wheelVelocity);
            float gripReductionFactor = 1.0f / (1.0f + Mathf.Abs(lateralVelocity) * (1.0f - tireGrip));
            float desiredLateralChange = -lateralVelocity * tireGrip * gripReductionFactor;
            float lateralAcceleration = desiredLateralChange / Time.fixedDeltaTime;

            Vector3 lateralGripForce = wheel.right * lateralAcceleration * alignmentFactor;



            // Drive/braking force
            Vector3 driveForceVector = Vector3.zero;
            if (input.y != 0f)
            {
                float carSpeed = Vector3.Dot(transform.forward, rb.velocity);
                float normalizedSpeed = Mathf.Clamp01(Mathf.Abs(carSpeed) / topSpeed);
                
                // Adjust acceleration for AWD
                float torqueMultiplier = (driveType == DriveType.AllWheelDrive) ? 0.5f : 1f;
                float availableTorque = accelerationCurve.Evaluate(normalizedSpeed) * input.y * acceleration * torqueMultiplier;

                motorizedWheelSpeed = accelerationCurve.Evaluate(normalizedSpeed) * acceleration;

                // Determine the forward direction projected onto the surface normal
                Vector3 forwardOnSurface = Vector3.ProjectOnPlane(wheel.forward, hit.normal).normalized;

                // Apply torque based on drive type
                if (isFrontWheel && (driveType == DriveType.FrontWheelDrive || driveType == DriveType.AllWheelDrive))
                {
                    driveForceVector = forwardOnSurface * availableTorque;
                }
                if (!isFrontWheel && (driveType == DriveType.RearWheelDrive || driveType == DriveType.AllWheelDrive))
                {
                    driveForceVector = forwardOnSurface * availableTorque;
                }
            }


            if (isBraking)
            {
                driveForceVector = -wheel.forward * brakeForce * Vector3.Dot(wheel.forward, rb.velocity);
            }

            // Combine forces and apply them at the wheel's position
            Vector3 totalForce = suspensionForceVector + lateralGripForce + driveForceVector;
            rb.AddForceAtPosition(totalForce, wheel.position);
        }
    }


    private void ApplySteering()
    {
        // Adjust steering sensitivity based on the speed of the car
        float speedFactor = Mathf.Clamp01(currentSpeed / topSpeed); // Normalize speed between 0 and 1
        float adjustedSteeringAngle = steeringAngle * (1 - speedFactor); // Reduce steering at higher speeds

        steering = Mathf.Lerp(steering, input.x * adjustedSteeringAngle, 0.8f * (1 - speedFactor*0.5f));

        // Rotate front wheels to simulate steering (visual)
        foreach (Transform wheel in frontWheels)
        {
            wheel.localRotation = Quaternion.Euler(0, steering, 0);
        }
    }

    private void OnDrawGizmos()
    {
        // Visualize suspension raycasts
        if (frontWheels != null)
        {
            foreach (Transform wheel in frontWheels)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawLine(wheel.position + (wheel.up * tireRadius), wheel.position - wheel.up * suspensionHeight);
                Gizmos.DrawWireSphere((wheel.position- wheel.up * suspensionHeight) + wheel.up * tireRadius, tireRadius);
            }
        }

        if (rearWheels != null)
        {
            foreach (Transform wheel in rearWheels)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(wheel.position + (wheel.up * tireRadius), wheel.position - wheel.up * suspensionHeight);
                Gizmos.DrawWireSphere((wheel.position- wheel.up * suspensionHeight) + wheel.up * tireRadius, tireRadius);
            }
        }
    }
}
