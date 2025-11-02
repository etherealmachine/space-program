using Godot;
using System;

public partial class Lander : RigidBody3D
{
    [Export] public float ThrustForce = 15.0f;
    [Export] public float RotationSpeed = 2.0f;
    [Export] public float Mass = 1.0f;

    private Vector3 _thrustDirection = Vector3.Zero;
    private Vector3 _rotationInput = Vector3.Zero;
    private MeshInstance3D _meshInstance;
    private CollisionShape3D _collisionShape;
    private DebugVisualizer _debugVisualizer;
    private bool _progradeLocked = false;
    private bool _retrogradeLocked = false;

    // Public properties for prograde/retrograde vectors (computed in local space)
    public Vector3 ProgradeDirection { get; private set; } = Vector3.Zero;
    public Vector3 RetrogradeDirection { get; private set; } = Vector3.Zero;

    public override void _Ready()
    {
        // Set the mass of the lander
        this.Mass = Mass;

        // Enable physics
        GravityScale = 0.0f; // We'll handle gravity manually for Newtonian physics

        // Disable linear damping for realistic space physics (no air resistance)
        LinearDamp = 0.0f;
        LinearDampMode = DampMode.Replace;

        // Enable angular damping to simulate RCS stabilization/friction
        AngularDamp = 2.0f; // Moderate damping - will stop rotation gradually
        AngularDampMode = DampMode.Replace;

        CreateLanderMesh();
        CreateCollision();
        CreateDebugVisualizer();
    }

    private void CreateDebugVisualizer()
    {
        _debugVisualizer = new DebugVisualizer();
        _debugVisualizer.AxisLength = 1.5f; // Scale to be visible outside the lander
        _debugVisualizer.VelocityScale = 0.3f; // Scale velocity vectors appropriately
        AddChild(_debugVisualizer);
    }

    private void CreateLanderMesh()
    {
        // Get or create the mesh instance
        _meshInstance = GetNodeOrNull<MeshInstance3D>("MeshInstance3D");
        if (_meshInstance == null)
        {
            _meshInstance = new MeshInstance3D();
            AddChild(_meshInstance);
        }

        // Create a cone mesh for the lander
        var coneMesh = new CylinderMesh();
        coneMesh.TopRadius = 0.0f; // Cone shape
        coneMesh.BottomRadius = 0.5f;
        coneMesh.Height = 1.0f;
        coneMesh.RadialSegments = 16;

        _meshInstance.Mesh = coneMesh;

        // Create a material for the lander
        var material = new StandardMaterial3D();
        material.AlbedoColor = new Color(0.8f, 0.8f, 0.9f); // Light gray/silver
        material.Metallic = 0.7f;
        material.Roughness = 0.3f;
        _meshInstance.MaterialOverride = material;

        // Cone naturally points up along +Y (tip at top)
        // No rotation needed - tip points along lander's +Y axis (radially outward)
        // Thrust comes from base (opposite end), pointing along -Y
    }

    private void CreateCollision()
    {
        // Get or create collision shape
        _collisionShape = GetNodeOrNull<CollisionShape3D>("CollisionShape3D");
        if (_collisionShape == null)
        {
            _collisionShape = new CollisionShape3D();
            AddChild(_collisionShape);
        }

        // Create a capsule collision shape that approximates the cone
        var capsuleShape = new CapsuleShape3D();
        capsuleShape.Radius = 0.3f;
        capsuleShape.Height = 1.0f;
        _collisionShape.Shape = capsuleShape;

        // Match the mesh rotation
        _collisionShape.RotationDegrees = new Vector3(180, 0, 0);
    }

    public override void _PhysicsProcess(double delta)
    {
        ComputeProgradeRetrogradeVectors();
        HandleInput();
        ApplyThrust(delta);
        ApplyRotation(delta);
        ApplyOrientationLock(delta);
        UpdateDebugVisualizer();
    }

    private void ComputeProgradeRetrogradeVectors()
    {
        // Compute prograde (velocity direction) and retrograde (opposite) in local space
        if (LinearVelocity.Length() > 0.01f)
        {
            // Transform global velocity to local space
            Vector3 localVelocity = GlobalTransform.Basis.Inverse() * LinearVelocity;
            ProgradeDirection = localVelocity.Normalized();
            RetrogradeDirection = -ProgradeDirection;

            // Debug: Log when locked to see the vector values
            if (_progradeLocked || _retrogradeLocked)
            {
                GD.Print($"Prograde (local): {ProgradeDirection}, Locked to: {(_progradeLocked ? "PROGRADE" : "RETROGRADE")}");
            }
        }
        else
        {
            // No velocity, no meaningful prograde/retrograde
            ProgradeDirection = Vector3.Zero;
            RetrogradeDirection = Vector3.Zero;
        }
    }

    public void SetProgradeLock(bool enabled)
    {
        _progradeLocked = enabled;
        if (enabled)
        {
            _retrogradeLocked = false;
        }
    }

    public void SetRetrogradeLock(bool enabled)
    {
        _retrogradeLocked = enabled;
        if (enabled)
        {
            _progradeLocked = false;
        }
    }

    private void UpdateDebugVisualizer()
    {
        if (_debugVisualizer != null)
        {
            // Update velocity vector in world space
            // Since DebugVisualizer now locks to world rotation, pass world-space velocity
            _debugVisualizer.UpdateVelocity(LinearVelocity);
        }
    }

    public void SetDebugVisible(bool visible)
    {
        if (_debugVisualizer != null)
        {
            _debugVisualizer.SetVisible(visible);
        }
    }

    private void HandleInput()
    {
        // Reset inputs
        _thrustDirection = Vector3.Zero;
        _rotationInput = Vector3.Zero;

        // Thrust control (spacebar)
        if (Input.IsActionPressed("ui_accept")) // Spacebar
        {
            // Thrust in the direction the lander is pointing (up in local space)
            _thrustDirection = Transform.Basis.Y;
        }

        // Rotation controls (arrow keys / WASD)
        // Pitch (forward/backward rotation)
        if (Input.IsActionPressed("ui_up") || Input.IsKeyPressed(Key.W))
        {
            _rotationInput.X = -1.0f;
        }
        if (Input.IsActionPressed("ui_down") || Input.IsKeyPressed(Key.S))
        {
            _rotationInput.X = 1.0f;
        }

        // Yaw (left/right rotation)
        if (Input.IsActionPressed("ui_left") || Input.IsKeyPressed(Key.A))
        {
            _rotationInput.Y = 1.0f;
        }
        if (Input.IsActionPressed("ui_right") || Input.IsKeyPressed(Key.D))
        {
            _rotationInput.Y = -1.0f;
        }

        // Roll (Q/E keys)
        if (Input.IsKeyPressed(Key.Q))
        {
            _rotationInput.Z = -1.0f;
        }
        if (Input.IsKeyPressed(Key.E))
        {
            _rotationInput.Z = 1.0f;
        }
    }

    private void ApplyThrust(double delta)
    {
        if (_thrustDirection.Length() > 0)
        {
            // Apply thrust force in the direction the lander is pointing
            Vector3 force = _thrustDirection.Normalized() * ThrustForce;
            ApplyCentralForce(force);
        }
    }

    private void ApplyRotation(double delta)
    {
        if (_rotationInput.Length() > 0)
        {
            // Apply rotational torque
            Vector3 torque = _rotationInput * RotationSpeed;
            ApplyTorque(torque);
        }
    }

    private void ApplyOrientationLock(double delta)
    {
        Vector3 targetDirection = Vector3.Zero;

        if (_progradeLocked && ProgradeDirection.Length() > 0.01f)
        {
            targetDirection = ProgradeDirection;
        }
        else if (_retrogradeLocked && RetrogradeDirection.Length() > 0.01f)
        {
            targetDirection = RetrogradeDirection;
        }
        else
        {
            return; // No lock active
        }

        // We want the lander's +Y axis (up) to point in the target direction
        // Transform target from local space to global space
        Vector3 globalTargetDirection = GlobalTransform.Basis * targetDirection;

        // Current up direction in global space
        Vector3 currentUp = GlobalTransform.Basis.Y;

        // Calculate the rotation needed
        Vector3 rotationAxis = currentUp.Cross(globalTargetDirection);
        float rotationAngle = currentUp.AngleTo(globalTargetDirection);

        // If we're close enough, don't apply torque (prevent oscillation)
        if (rotationAngle < 0.01f)
        {
            // Dampen angular velocity when locked on target
            AngularVelocity *= 0.9f;
            return;
        }

        // Apply torque to rotate toward target
        // Torque magnitude proportional to angle (P controller)
        float torqueMagnitude = rotationAngle * 10.0f; // Adjust gain as needed

        if (rotationAxis.Length() > 0.001f)
        {
            Vector3 torque = rotationAxis.Normalized() * torqueMagnitude;
            ApplyTorque(torque);
        }
    }
}
