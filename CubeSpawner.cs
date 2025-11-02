using Godot;
using System;

public partial class CubeSpawner : Node3D
{
    public override void _Ready()
    {
        SpawnCube();
    }

    private void SpawnCube()
    {
        // Create a new MeshInstance3D node
        var meshInstance = new MeshInstance3D();

        // Create a BoxMesh (unit cube)
        var boxMesh = new BoxMesh();
        boxMesh.Size = new Vector3(1, 1, 1);

        // Assign the mesh to the mesh instance
        meshInstance.Mesh = boxMesh;

        // Create a standard material for the cube
        var material = new StandardMaterial3D();
        material.AlbedoColor = new Color(0.5f, 0.7f, 1.0f); // Light blue color
        meshInstance.MaterialOverride = material;

        // Set the position to (0, 0, 0)
        meshInstance.Position = new Vector3(0, 0, 0);

        // Add the cube to the scene
        AddChild(meshInstance);

        GD.Print("Cube spawned at position (0, 0, 0)");
    }
}
