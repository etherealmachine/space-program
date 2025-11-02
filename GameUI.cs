using Godot;
using System;

public partial class GameUI : Control
{
    private Label _altitudeLabel;
    private Label _velocityLabel;
    private Label _energyConservationLabel;
    private Label _angularMomentumConservationLabel;
    private float _altitude = 0.0f;
    private float _velocity = 0.0f;
    private SubViewportContainer _horizonViewportContainer;
    private SubViewport _horizonViewport;
    private ArtificialHorizon _artificialHorizon;
    private CheckBox _debugCheckBox;
    private bool _showConservationMetrics = false;
    private Label _progradeLockLabel;
    private Label _retrogradeLockLabel;
    private bool _progradeLocked = false;
    private bool _retrogradeLocked = false;

    [Signal]
    public delegate void DebugToggledEventHandler(bool enabled);

    [Signal]
    public delegate void ProgradeLockToggledEventHandler(bool enabled);

    [Signal]
    public delegate void RetrogradeLockToggledEventHandler(bool enabled);

    public override void _Ready()
    {
        // Create the altitude label
        _altitudeLabel = new Label();
        _altitudeLabel.Position = new Vector2(20, 20);
        _altitudeLabel.AddThemeColorOverride("font_color", Colors.White);
        _altitudeLabel.AddThemeFontSizeOverride("font_size", 24);
        AddChild(_altitudeLabel);

        // Create the velocity label
        _velocityLabel = new Label();
        _velocityLabel.Position = new Vector2(20, 45);
        _velocityLabel.AddThemeColorOverride("font_color", Colors.White);
        _velocityLabel.AddThemeFontSizeOverride("font_size", 24);
        AddChild(_velocityLabel);

        CreateArtificialHorizon();
        CreateDebugCheckBox();
        CreateConservationLabels();
        CreateLockLabels();
        UpdateDisplays();
    }

    public override void _Process(double delta)
    {
        // Check for prograde lock toggle (R key)
        if (Input.IsActionJustPressed("ui_page_up") || Input.IsKeyPressed(Key.R))
        {
            if (Input.IsKeyPressed(Key.R) && !_wasRPressed)
            {
                _progradeLocked = !_progradeLocked;
                if (_progradeLocked)
                {
                    _retrogradeLocked = false; // Can't lock both at once
                    UpdateLockLabels();
                    EmitSignal(SignalName.RetrogradeLockToggled, false);
                }
                UpdateLockLabels();
                EmitSignal(SignalName.ProgradeLockToggled, _progradeLocked);
                _wasRPressed = true;
            }
        }
        else
        {
            _wasRPressed = false;
        }

        // Check for retrograde lock toggle (F key)
        if (Input.IsKeyPressed(Key.F) && !_wasFPressed)
        {
            _retrogradeLocked = !_retrogradeLocked;
            if (_retrogradeLocked)
            {
                _progradeLocked = false; // Can't lock both at once
                UpdateLockLabels();
                EmitSignal(SignalName.ProgradeLockToggled, false);
            }
            UpdateLockLabels();
            EmitSignal(SignalName.RetrogradeLockToggled, _retrogradeLocked);
            _wasFPressed = true;
        }
        else if (!Input.IsKeyPressed(Key.F))
        {
            _wasFPressed = false;
        }
    }

    private bool _wasRPressed = false;
    private bool _wasFPressed = false;

    private void CreateDebugCheckBox()
    {
        // Create debug checkbox in top right corner
        _debugCheckBox = new CheckBox();
        _debugCheckBox.Text = "Debug";
        _debugCheckBox.AddThemeColorOverride("font_color", Colors.White);
        _debugCheckBox.AddThemeFontSizeOverride("font_size", 20);

        // Position in top right (will adjust on resize)
        _debugCheckBox.AnchorLeft = 1.0f;
        _debugCheckBox.AnchorRight = 1.0f;
        _debugCheckBox.AnchorTop = 0.0f;
        _debugCheckBox.AnchorBottom = 0.0f;
        _debugCheckBox.OffsetLeft = -120;
        _debugCheckBox.OffsetRight = -20;
        _debugCheckBox.OffsetTop = 20;
        _debugCheckBox.OffsetBottom = 50;
        _debugCheckBox.GrowHorizontal = Control.GrowDirection.End;

        // Enable by default
        _debugCheckBox.ButtonPressed = true;
        _showConservationMetrics = true;

        _debugCheckBox.Toggled += OnDebugToggled;
        AddChild(_debugCheckBox);

        // Update visibility after checkbox is set
        UpdateConservationLabelsVisibility();
    }

    private void OnDebugToggled(bool enabled)
    {
        _showConservationMetrics = enabled;
        UpdateConservationLabelsVisibility();
        EmitSignal(SignalName.DebugToggled, enabled);
    }

    private void CreateConservationLabels()
    {
        // Energy conservation label
        _energyConservationLabel = new Label();
        _energyConservationLabel.Position = new Vector2(20, 300);
        _energyConservationLabel.AddThemeColorOverride("font_color", Colors.Yellow);
        _energyConservationLabel.AddThemeFontSizeOverride("font_size", 18);
        _energyConservationLabel.Visible = false;
        AddChild(_energyConservationLabel);

        // Angular momentum conservation label
        _angularMomentumConservationLabel = new Label();
        _angularMomentumConservationLabel.Position = new Vector2(20, 325);
        _angularMomentumConservationLabel.AddThemeColorOverride("font_color", Colors.Cyan);
        _angularMomentumConservationLabel.AddThemeFontSizeOverride("font_size", 18);
        _angularMomentumConservationLabel.Visible = false;
        AddChild(_angularMomentumConservationLabel);
    }

    private void CreateLockLabels()
    {
        // Prograde lock label (R key)
        _progradeLockLabel = new Label();
        _progradeLockLabel.Position = new Vector2(20, 70);
        _progradeLockLabel.AddThemeColorOverride("font_color", Colors.Green);
        _progradeLockLabel.AddThemeFontSizeOverride("font_size", 20);
        _progradeLockLabel.Text = "[R] Prograde Lock: OFF";
        AddChild(_progradeLockLabel);

        // Retrograde lock label (F key)
        _retrogradeLockLabel = new Label();
        _retrogradeLockLabel.Position = new Vector2(20, 95);
        _retrogradeLockLabel.AddThemeColorOverride("font_color", new Color(1.0f, 0.5f, 0.0f));
        _retrogradeLockLabel.AddThemeFontSizeOverride("font_size", 20);
        _retrogradeLockLabel.Text = "[F] Retrograde Lock: OFF";
        AddChild(_retrogradeLockLabel);
    }

    private void UpdateLockLabels()
    {
        if (_progradeLockLabel != null)
        {
            _progradeLockLabel.Text = _progradeLocked ? "[R] Prograde Lock: ON" : "[R] Prograde Lock: OFF";
            _progradeLockLabel.AddThemeColorOverride("font_color", _progradeLocked ? Colors.LimeGreen : Colors.Gray);
        }

        if (_retrogradeLockLabel != null)
        {
            _retrogradeLockLabel.Text = _retrogradeLocked ? "[F] Retrograde Lock: ON" : "[F] Retrograde Lock: OFF";
            _retrogradeLockLabel.AddThemeColorOverride("font_color", _retrogradeLocked ? new Color(1.0f, 0.5f, 0.0f) : Colors.Gray);
        }
    }

    private void UpdateConservationLabelsVisibility()
    {
        if (_energyConservationLabel != null)
        {
            _energyConservationLabel.Visible = _showConservationMetrics;
        }
        if (_angularMomentumConservationLabel != null)
        {
            _angularMomentumConservationLabel.Visible = _showConservationMetrics;
        }
    }

    public void UpdateConservationMetrics(float energyDriftPercent, float angularMomentumDriftPercent)
    {
        if (_energyConservationLabel != null)
        {
            _energyConservationLabel.Text = $"Energy Drift: {energyDriftPercent:F4}%";

            // Color code based on drift severity
            if (Mathf.Abs(energyDriftPercent) < 0.5f)
            {
                _energyConservationLabel.AddThemeColorOverride("font_color", Colors.Green);
            }
            else if (Mathf.Abs(energyDriftPercent) < 2.0f)
            {
                _energyConservationLabel.AddThemeColorOverride("font_color", Colors.Yellow);
            }
            else
            {
                _energyConservationLabel.AddThemeColorOverride("font_color", Colors.Red);
            }
        }

        if (_angularMomentumConservationLabel != null)
        {
            _angularMomentumConservationLabel.Text = $"Angular Mom. Drift: {angularMomentumDriftPercent:F4}%";

            // Color code based on drift severity
            if (angularMomentumDriftPercent < 0.1f)
            {
                _angularMomentumConservationLabel.AddThemeColorOverride("font_color", Colors.Green);
            }
            else if (angularMomentumDriftPercent < 1.0f)
            {
                _angularMomentumConservationLabel.AddThemeColorOverride("font_color", Colors.Yellow);
            }
            else
            {
                _angularMomentumConservationLabel.AddThemeColorOverride("font_color", Colors.Red);
            }
        }
    }

    private void CreateArtificialHorizon()
    {
        // Create SubViewport container for the 3D horizon display
        // Make it larger (400x400) and position at bottom center
        _horizonViewportContainer = new SubViewportContainer();
        _horizonViewportContainer.Size = new Vector2(400, 400);
        _horizonViewportContainer.Stretch = true;

        // Anchor to bottom center
        _horizonViewportContainer.AnchorLeft = 0.5f;
        _horizonViewportContainer.AnchorRight = 0.5f;
        _horizonViewportContainer.AnchorTop = 1.0f;
        _horizonViewportContainer.AnchorBottom = 1.0f;
        _horizonViewportContainer.OffsetLeft = -200; // Half width to center
        _horizonViewportContainer.OffsetRight = 200;
        _horizonViewportContainer.OffsetTop = -420; // Position above bottom with margin
        _horizonViewportContainer.OffsetBottom = -20;
        _horizonViewportContainer.GrowHorizontal = Control.GrowDirection.Both;
        _horizonViewportContainer.GrowVertical = Control.GrowDirection.Begin;

        AddChild(_horizonViewportContainer);

        // Create the SubViewport
        _horizonViewport = new SubViewport();
        _horizonViewport.Size = new Vector2I(400, 400);
        _horizonViewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        _horizonViewport.TransparentBg = true;

        // Create a separate World3D to isolate this viewport from the main world
        // This prevents debug visualizers and other objects from the main world showing up
        _horizonViewport.OwnWorld3D = true;

        _horizonViewportContainer.AddChild(_horizonViewport);

        // Create the artificial horizon 3D scene
        _artificialHorizon = new ArtificialHorizon();
        _horizonViewport.AddChild(_artificialHorizon);

        // Add a border/frame around the horizon indicator
        var frame = new Panel();
        frame.Size = new Vector2(408, 408);

        // Anchor frame to bottom center as well
        frame.AnchorLeft = 0.5f;
        frame.AnchorRight = 0.5f;
        frame.AnchorTop = 1.0f;
        frame.AnchorBottom = 1.0f;
        frame.OffsetLeft = -204;
        frame.OffsetRight = 204;
        frame.OffsetTop = -424;
        frame.OffsetBottom = -16;
        frame.GrowHorizontal = Control.GrowDirection.Both;
        frame.GrowVertical = Control.GrowDirection.Begin;

        var styleBox = new StyleBoxFlat();
        styleBox.BorderColor = new Color(1.0f, 0.8f, 0.0f);
        styleBox.BorderWidthLeft = 2;
        styleBox.BorderWidthRight = 2;
        styleBox.BorderWidthTop = 2;
        styleBox.BorderWidthBottom = 2;
        styleBox.BgColor = new Color(0, 0, 0, 0);
        frame.AddThemeStyleboxOverride("panel", styleBox);
        AddChild(frame);
        MoveChild(frame, 0); // Move behind the viewport
    }

    public void SetAltitude(float altitude)
    {
        _altitude = altitude;
        UpdateDisplays();
    }

    public void SetVelocity(float velocity)
    {
        _velocity = velocity;
        UpdateDisplays();
    }

    public void UpdateHorizon(Transform3D landerTransform, Vector3 planetUp, Vector3 progradeDirection, Vector3 retrogradeDirection)
    {
        if (_artificialHorizon != null)
        {
            _artificialHorizon.UpdateOrientation(landerTransform, planetUp, progradeDirection, retrogradeDirection);
        }
    }

    private void UpdateDisplays()
    {
        _altitudeLabel.Text = $"Altitude: {_altitude:F1} m";
        _velocityLabel.Text = $"Velocity: {_velocity:F1} m/s";
    }
}
