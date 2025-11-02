using Godot;
using System;

public partial class ArtificialHorizon : Node3D
{
    private MeshInstance3D _sphereMesh;
    private Camera3D _camera;
    private Node3D _pitchLadderContainer;

    public override void _Ready()
    {
        CreateSphere();
        CreatePitchLadder();
        CreateCamera();
    }

    private void CreateSphere()
    {
        _sphereMesh = new MeshInstance3D();
        var sphereMesh = new SphereMesh();
        sphereMesh.Radius = 1.0f;
        sphereMesh.Height = 2.0f;
        sphereMesh.RadialSegments = 64;
        sphereMesh.Rings = 32;

        _sphereMesh.Mesh = sphereMesh;

        // Create hemisphere material with shader
        var material = new ShaderMaterial();
        var shader = new Shader();
        shader.Code = @"
shader_type spatial;
render_mode unshaded;

void fragment() {
    // Color based on LOCAL Y position (sphere's own coordinates)
    // This ensures the horizon line is always at the equator from camera's view
    // Upper hemisphere (local y > 0) = sky/space (blue) - represents directions away from planet
    // Lower hemisphere (local y <= 0) = ground/planet (brown) - represents directions toward planet

    if (VERTEX.y > 0.0) {
        // Sky/Space - blue color (top hemisphere, away from planet)
        ALBEDO = vec3(0.2, 0.5, 0.8);
    } else {
        // Ground/Planet - brown/orange color (bottom hemisphere, toward planet)
        ALBEDO = vec3(0.6, 0.35, 0.2);
    }
}
";
        material.Shader = shader;
        _sphereMesh.MaterialOverride = material;

        AddChild(_sphereMesh);
    }

    private void CreatePitchLadder()
    {
        _pitchLadderContainer = new Node3D();
        AddChild(_pitchLadderContainer);

        // Create pitch lines at 10 degree intervals from -90 to +90
        for (int angle = -90; angle <= 90; angle += 10)
        {
            if (angle == 0)
            {
                // Horizon line - make it more prominent
                CreatePitchLine(angle, 0.4f, 0.03f, new Color(1.0f, 1.0f, 0.0f)); // Yellow, longer, thicker
            }
            else
            {
                // Regular pitch lines
                CreatePitchLine(angle, 0.3f, 0.02f, new Color(1.0f, 1.0f, 1.0f)); // White
            }
        }
    }

    private void CreatePitchLine(int pitchAngle, float length, float thickness, Color color)
    {
        // Convert pitch angle to position on sphere
        float pitchRad = Mathf.DegToRad(pitchAngle);
        float radius = 1.0f; // Match sphere radius

        // Position the line at the correct latitude on the sphere
        float y = Mathf.Sin(pitchRad) * radius;
        float xzRadius = Mathf.Cos(pitchRad) * radius;

        // Create a horizontal line using a thin box
        var mesh = new MeshInstance3D();
        var boxMesh = new BoxMesh();
        boxMesh.Size = new Vector3(length, thickness, thickness);
        mesh.Mesh = boxMesh;

        // Create material
        var material = new StandardMaterial3D();
        material.AlbedoColor = color;
        material.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        material.NoDepthTest = true; // Always visible on top
        mesh.MaterialOverride = material;

        // Position at the correct height and slightly in front of sphere surface
        mesh.Position = new Vector3(0, y, xzRadius * 1.01f);

        _pitchLadderContainer.AddChild(mesh);

        // Add angle labels for major divisions (every 30 degrees)
        if (pitchAngle % 30 == 0 && pitchAngle != 0)
        {
            CreatePitchLabel(pitchAngle, y, xzRadius);
        }
    }

    private void CreatePitchLabel(int angle, float y, float xzRadius)
    {
        // Create a small label showing the pitch angle
        var label = new Label3D();
        label.Text = $"{Math.Abs(angle)}°";
        label.FontSize = 24;
        label.Modulate = Colors.White;
        label.Billboard = BaseMaterial3D.BillboardModeEnum.Enabled;
        label.NoDepthTest = true;

        // Position labels on both sides of the pitch line
        float labelOffset = 0.25f;

        // Left label
        var leftLabel = (Label3D)label.Duplicate();
        leftLabel.Position = new Vector3(-labelOffset, y, xzRadius * 1.02f);
        _pitchLadderContainer.AddChild(leftLabel);

        // Right label
        var rightLabel = (Label3D)label.Duplicate();
        rightLabel.Position = new Vector3(labelOffset, y, xzRadius * 1.02f);
        _pitchLadderContainer.AddChild(rightLabel);
    }

    private void CreateCamera()
    {
        _camera = new Camera3D();
        _camera.Position = new Vector3(0, 0, 3.0f);
        _camera.LookAt(Vector3.Zero, Vector3.Up);
        AddChild(_camera);
    }

    public void UpdateOrientation(Transform3D landerTransform, Vector3 planetUp, Vector3 progradeDirection, Vector3 retrogradeDirection)
    {
        // The artificial horizon shows the lander's orientation relative to the planet:
        // - Sphere's +Y (blue) = away from planet (space)
        // - Sphere's -Y (brown) = toward planet (ground)
        // - When lander points along planetUp, we should see mostly blue
        // - When lander points toward planet, we should see mostly brown

        // Step 1: Create a planet-centered coordinate frame where +Y = planetUp
        Vector3 planetY = planetUp.Normalized();
        // Use retrograde as the reference direction to avoid issues when prograde is parallel to planetUp
        Vector3 planetX = planetY.Cross(retrogradeDirection).Normalized();
        if (planetX.LengthSquared() < 0.01f) // Fallback if retrograde is parallel to planetUp
        {
            planetX = planetY.Cross(Vector3.Forward).Normalized();
        }
        Vector3 planetZ = planetX.Cross(planetY).Normalized();
        Basis planetFrameBasis = new Basis(planetX, planetY, planetZ);

        // Step 2: Transform the lander's basis into planet-relative space
        // We want: when lander.Basis.Y == planetUp, sphere shows blue (top hemisphere)
        Basis landerBasisInPlanetFrame = planetFrameBasis.Inverse() * landerTransform.Basis;

        // Step 3: Sphere orientation = inverse of lander orientation (artificial horizon counter-rotates)
        Basis sphereOrientation = landerBasisInPlanetFrame.Inverse();

        // Step 4: Apply a 90 degree rotation around X axis to tilt the sphere
        // This makes the camera (looking at -Z) see the north pole (+Y) instead of the equator
        // When lander points up, sphere tilts so blue hemisphere faces the camera
        Basis tilt = new Basis(Vector3.Right, Mathf.DegToRad(90));
        sphereOrientation = tilt * sphereOrientation;

        // Apply the orientation to both the sphere and pitch ladder
        _sphereMesh.Transform = new Transform3D(sphereOrientation, Vector3.Zero);
        _pitchLadderContainer.Transform = _sphereMesh.Transform;
    }
}
