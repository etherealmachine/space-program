using Godot;
using System;

public partial class GameManager : Node3D
{
    private Planet _planet;
    private Lander _lander;
    private CameraController _cameraController;
    private GameUI _gameUI;
    private PhysicsDebugger _physicsDebugger;
    private TrajectoryVisualizer _trajectoryVisualizer;

    public override void _Ready()
    {
        // Find the planet and lander in the scene
        _planet = GetNode<Planet>("Planet");
        _lander = GetNode<Lander>("Lander");
        _cameraController = GetNode<CameraController>("CameraController");
        _gameUI = GetNode<GameUI>("GameUI");

        // Set the camera to follow the lander
        _cameraController.Target = _lander;

        // Connect debug toggle signal
        _gameUI.DebugToggled += OnDebugToggled;

        // Connect lock toggle signals
        _gameUI.ProgradeLockToggled += OnProgradeLockToggled;
        _gameUI.RetrogradeLockToggled += OnRetrogradeLockToggled;

        // Create physics debugger
        _physicsDebugger = new PhysicsDebugger();
        AddChild(_physicsDebugger);

        // Create trajectory visualizer
        _trajectoryVisualizer = new TrajectoryVisualizer();
        AddChild(_trajectoryVisualizer);

        // Initialize lander in circular orbit at 200m altitude
        InitializeOrbit();

        // Initialize physics debugger after orbit is set up
        _physicsDebugger.Initialize(_planet, _lander);

        // Enable debug visualization by default
        OnDebugToggled(true);

        GD.Print("Game initialized. Controls:");
        GD.Print("- SPACEBAR: Thrust");
        GD.Print("- WASD/Arrow Keys: Rotate lander");
        GD.Print("- Q/E: Roll");
        GD.Print("- R: Toggle Prograde Lock");
        GD.Print("- F: Toggle Retrograde Lock");
        GD.Print("- IJKL: Orbit camera");
        GD.Print("- U/O: Zoom camera");
        GD.Print("- Debug checkbox: Toggle axis and velocity visualization");
    }

    private void OnProgradeLockToggled(bool enabled)
    {
        if (_lander != null)
        {
            _lander.SetProgradeLock(enabled);
        }
    }

    private void OnRetrogradeLockToggled(bool enabled)
    {
        if (_lander != null)
        {
            _lander.SetRetrogradeLock(enabled);
        }
    }

    private void OnDebugToggled(bool enabled)
    {
        // Update debug visualization for all objects
        if (_lander != null)
        {
            _lander.SetDebugVisible(enabled);
        }
        if (_planet != null)
        {
            _planet.SetDebugVisible(enabled);
        }
        if (_trajectoryVisualizer != null)
        {
            _trajectoryVisualizer.SetVisible(enabled);
        }
    }

    private void InitializeOrbit()
    {
        // Target altitude above surface
        float targetAltitude = 50.0f;
        float orbitRadius = _planet.Radius + targetAltitude;

        GD.Print($"Planet GlobalPosition: {_planet.GlobalPosition}");
        GD.Print($"Planet Radius: {_planet.Radius}");

        // Position the lander at the orbital radius (starting on the +X axis)
        Vector3 orbitPosition = _planet.GlobalPosition + new Vector3(orbitRadius, 0, 0);
        _lander.GlobalPosition = orbitPosition;

        // Calculate orbital velocity using vis-viva equation simplified for circular orbit
        // v = sqrt(G * M / r)
        // where G is gravitational constant, M is planet mass, r is orbital radius
        float orbitalSpeed = Mathf.Sqrt((_planet.GravitationalConstant * _planet.Mass) / orbitRadius);

        // Velocity should be perpendicular to the radius (tangent to orbit)
        // Calculate the perpendicular direction using cross product
        // For orbit in XZ plane: cross(Y-axis, radial-out) gives tangent direction
        Vector3 radialOut = (orbitPosition - _planet.GlobalPosition).Normalized();
        Vector3 tangentDirection = Vector3.Up.Cross(radialOut).Normalized();
        Vector3 orbitalVelocity = tangentDirection * orbitalSpeed;

        // Orient the lander pointing straight up (radially outward from planet)
        // The lander's Y axis (up) should point away from planet
        Vector3 up = radialOut;
        Vector3 right = tangentDirection.Cross(up).Normalized();
        Vector3 forward = up.Cross(right).Normalized();

        // Create basis with Y pointing up (radially outward)
        Basis orbitBasis = new Basis(right, up, forward);
        _lander.GlobalTransform = new Transform3D(orbitBasis, orbitPosition);

        // Set velocity AFTER setting transform to ensure it's not reset
        _lander.LinearVelocity = orbitalVelocity;

        GD.Print($"Initial lander position: {_lander.GlobalPosition}");
        GD.Print($"Distance from planet: {(_lander.GlobalPosition - _planet.GlobalPosition).Length()}");
        GD.Print($"Initial velocity set to: {_lander.LinearVelocity}");
        GD.Print($"Lander initialized in circular orbit:");
        GD.Print($"  Altitude: {targetAltitude} m");
        GD.Print($"  Orbital radius: {orbitRadius} m");
        GD.Print($"  Orbital speed: {orbitalSpeed} m/s");
        GD.Print($"  Planet G={_planet.GravitationalConstant}, M={_planet.Mass}, Lander m={_lander.Mass}");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_planet != null && _lander != null)
        {
            ApplyPlanetGravitySymplectic(delta);
            HandleCollision();
            UpdateUI();

            // Update physics debugger
            if (_physicsDebugger != null)
            {
                _physicsDebugger.Update(delta);
            }

            // Update trajectory visualization
            if (_trajectoryVisualizer != null)
            {
                _trajectoryVisualizer.UpdateTrajectory(
                    _lander.GlobalPosition - _planet.GlobalPosition,
                    _lander.LinearVelocity,
                    _planet.Mass,
                    _planet.Radius,
                    _planet.GravitationalConstant
                );
            }
        }
    }


    private void UpdateUI()
    {
        if (_gameUI != null && _planet != null && _lander != null)
        {
            // Calculate altitude above surface
            float distanceToCenter = (_lander.GlobalPosition - _planet.GlobalPosition).Length();
            float altitude = distanceToCenter - _planet.Radius;

            _gameUI.SetAltitude(altitude);

            // Calculate velocity (speed relative to planet)
            // For a non-rotating planet, this is just the magnitude of linear velocity
            float velocity = _lander.LinearVelocity.Length();
            _gameUI.SetVelocity(velocity);

            // Update artificial horizon with lander orientation
            Vector3 planetUp = (_lander.GlobalPosition - _planet.GlobalPosition).Normalized();
            _gameUI.UpdateHorizon(_lander.GlobalTransform, planetUp, _lander.ProgradeDirection, _lander.RetrogradeDirection);

            // Update conservation metrics
            if (_physicsDebugger != null && _physicsDebugger.IsInitialized())
            {
                _gameUI.UpdateConservationMetrics(
                    _physicsDebugger.GetEnergyDriftPercent(),
                    _physicsDebugger.GetAngularMomentumDriftPercent()
                );
            }
        }
    }

    private void ApplyPlanetGravitySymplectic(double delta)
    {
        // Calculate gravitational force using Newton's law
        // F = G * M * m / r^2

        Vector3 towardPlanet = _planet.GlobalPosition - _lander.GlobalPosition;
        float distance = towardPlanet.Length();

        // Prevent division by zero
        if (distance < _planet.Radius + 0.1f)
        {
            distance = _planet.Radius + 0.1f;
        }

        // Calculate gravitational acceleration: a = G * M / r^2
        float gravAccelMagnitude = _planet.GravitationalConstant * _planet.Mass / (distance * distance);

        // Convert acceleration to force: F = m * a
        Vector3 gravitationalForce = towardPlanet.Normalized() * gravAccelMagnitude * _lander.Mass;

        // Apply force to the lander (let Godot's physics engine handle integration)
        _lander.ApplyCentralForce(gravitationalForce);

        // Debug: Print occasionally to verify forces
        // Uncomment to debug force application
        // if (Engine.GetPhysicsFrames() % 60 == 0)
        // {
        //     GD.Print($"Distance: {distance:F2}, Grav Force: {gravitationalForce.Length():F2}, Velocity: {_lander.LinearVelocity.Length():F2}");
        // }
    }

    private void HandleCollision()
    {
        // Simple collision check - if lander is too close to surface, stop it
        Vector3 toPlanet = _planet.GlobalPosition - _lander.GlobalPosition;
        float distanceToCenter = toPlanet.Length();
        float landerRadius = 0.5f; // Approximate size of the cone

        // Check if lander is intersecting the planet surface
        if (distanceToCenter < (_planet.Radius + landerRadius))
        {
            // Position the lander just above the surface
            Vector3 surfaceNormal = (_lander.GlobalPosition - _planet.GlobalPosition).Normalized();
            Vector3 correctedPosition = _planet.GlobalPosition + surfaceNormal * (_planet.Radius + landerRadius);

            _lander.GlobalPosition = correctedPosition;

            // Stop the lander's velocity component going into the planet
            Vector3 velocity = _lander.LinearVelocity;
            Vector3 velocityIntoSurface = surfaceNormal * velocity.Dot(-surfaceNormal);

            // Only stop velocity if moving into the surface
            if (velocity.Dot(-surfaceNormal) > 0)
            {
                _lander.LinearVelocity = velocity + velocityIntoSurface;
            }

            // Also dampen the velocity on contact (simulate landing)
            _lander.LinearVelocity *= 0.5f;
            _lander.AngularVelocity *= 0.5f;
        }
    }
}
