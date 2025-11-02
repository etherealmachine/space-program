using Godot;
using System;

public partial class CameraController : Node3D
{
    [Export] public Node3D Target; // The lander to follow
    [Export] public float OrbitSpeed = 2.0f;
    [Export] public float ZoomSpeed = 2.0f;
    [Export] public float MinDistance = 3.0f;
    [Export] public float MaxDistance = 50.0f;
    [Export] public float InitialDistance = 3.0f;

    private Camera3D _camera;
    private float _currentDistance;
    private float _orbitAngleH = 0.0f; // Horizontal angle
    private float _orbitAngleV = 30.0f; // Vertical angle (pitch)

    public override void _Ready()
    {
        // Create the camera
        _camera = new Camera3D();
        AddChild(_camera);

        _currentDistance = InitialDistance;

        UpdateCameraPosition();
    }

    public override void _Process(double delta)
    {
        HandleOrbitInput(delta);
        HandleZoomInput(delta);
        UpdateCameraPosition();
    }

    private void HandleOrbitInput(double delta)
    {
        float horizontalInput = 0.0f;
        float verticalInput = 0.0f;

        // Mouse middle button + drag for orbit
        if (Input.IsMouseButtonPressed(MouseButton.Middle))
        {
            // This would need mouse motion events, for now using keyboard
        }

        // Keyboard controls for camera orbit (numpad or IJKL)
        if (Input.IsKeyPressed(Key.J))
        {
            horizontalInput = -1.0f;
        }
        if (Input.IsKeyPressed(Key.L))
        {
            horizontalInput = 1.0f;
        }
        if (Input.IsKeyPressed(Key.I))
        {
            verticalInput = 1.0f;
        }
        if (Input.IsKeyPressed(Key.K))
        {
            verticalInput = -1.0f;
        }

        // Apply orbit rotation
        _orbitAngleH += horizontalInput * OrbitSpeed * (float)delta * 60.0f;
        _orbitAngleV += verticalInput * OrbitSpeed * (float)delta * 60.0f;

        // Clamp vertical angle to avoid flipping
        _orbitAngleV = Mathf.Clamp(_orbitAngleV, -85.0f, 85.0f);
    }

    private void HandleZoomInput(double delta)
    {
        // Zoom with U/O keys
        float zoomInput = 0.0f;

        if (Input.IsKeyPressed(Key.U))
        {
            zoomInput = -1.0f;
        }
        if (Input.IsKeyPressed(Key.O))
        {
            zoomInput = 1.0f;
        }

        // Apply zoom
        _currentDistance += zoomInput * ZoomSpeed * (float)delta * 60.0f;
        _currentDistance = Mathf.Clamp(_currentDistance, MinDistance, MaxDistance);
    }

    private void UpdateCameraPosition()
    {
        if (Target == null)
            return;

        // Convert spherical coordinates to cartesian
        float radH = Mathf.DegToRad(_orbitAngleH);
        float radV = Mathf.DegToRad(_orbitAngleV);

        // Calculate position relative to target
        Vector3 offset = new Vector3(
            Mathf.Cos(radV) * Mathf.Sin(radH),
            Mathf.Sin(radV),
            Mathf.Cos(radV) * Mathf.Cos(radH)
        ) * _currentDistance;

        // Set camera position
        _camera.GlobalPosition = Target.GlobalPosition + offset;

        // Look at target
        _camera.LookAt(Target.GlobalPosition, Vector3.Up);
    }
}
