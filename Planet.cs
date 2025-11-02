using Godot;
using System;

public partial class Planet : StaticBody3D
{
    [Export] public float Radius = 10.0f;
    [Export] public float Mass = 1000.0f;
    [Export] public float GravitationalConstant = 6.674f; // Simplified G constant

    private MeshInstance3D _meshInstance;
    private CollisionShape3D _collisionShape;
    private DebugVisualizer _debugVisualizer;

    public override void _Ready()
    {
        CreatePlanetMesh();
        CreateCollision();
        CreateDebugVisualizer();
    }

    private void CreateDebugVisualizer()
    {
        _debugVisualizer = new DebugVisualizer();
        _debugVisualizer.AxisLength = Radius * 1.2f; // Scale to be visible outside the planet
        AddChild(_debugVisualizer);
    }

    public void SetDebugVisible(bool visible)
    {
        if (_debugVisualizer != null)
        {
            _debugVisualizer.SetVisible(visible);
        }
    }

    private void CreatePlanetMesh()
    {
        // Create a sphere mesh for the planet
        _meshInstance = new MeshInstance3D();
        var sphereMesh = new SphereMesh();
        sphereMesh.Radius = Radius;
        sphereMesh.Height = Radius * 2;
        sphereMesh.RadialSegments = 64;
        sphereMesh.Rings = 32;

        _meshInstance.Mesh = sphereMesh;

        // Create a material for the planet
        var material = new StandardMaterial3D();
        material.AlbedoColor = new Color(0.3f, 0.5f, 0.3f); // Greenish color
        material.Roughness = 0.8f;
        _meshInstance.MaterialOverride = material;

        AddChild(_meshInstance);
    }

    private void CreateCollision()
    {
        // Create collision shape
        _collisionShape = new CollisionShape3D();
        var sphereShape = new SphereShape3D();
        sphereShape.Radius = Radius;
        _collisionShape.Shape = sphereShape;

        AddChild(_collisionShape);
    }

    public Vector3 CalculateGravitationalForce(Vector3 objectPosition, float objectMass)
    {
        // Calculate direction from object to planet center
        Vector3 direction = GlobalPosition - objectPosition;
        float distance = direction.Length();

        // Prevent division by zero and extreme forces when too close
        if (distance < Radius + 0.1f)
        {
            distance = Radius + 0.1f;
        }

        // Calculate gravitational force using Newton's law of gravitation
        // F = G * (m1 * m2) / r^2
        float forceMagnitude = GravitationalConstant * (Mass * objectMass) / (distance * distance);

        // Return force vector pointing toward planet center
        return direction.Normalized() * forceMagnitude;
    }

    public bool IsColliding(Vector3 objectPosition, float objectRadius = 0.5f)
    {
        float distance = (GlobalPosition - objectPosition).Length();
        return distance <= (Radius + objectRadius);
    }

    public Vector3 GetSurfaceNormal(Vector3 position)
    {
        // Normal points away from planet center
        return (position - GlobalPosition).Normalized();
    }

    public Vector3 GetSurfacePosition(Vector3 direction)
    {
        // Get a position on the surface in the given direction
        return GlobalPosition + direction.Normalized() * Radius;
    }
}
