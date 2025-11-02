using Godot;
using System;

/// <summary>
/// Provides debug visualization for 3D objects including XYZ axes and velocity vectors.
/// Automatically scales to be visible outside the parent object.
/// </summary>
public partial class DebugVisualizer : Node3D
{
	[Export]
	public float AxisLength { get; set; } = 2.0f;

	[Export]
	public float AxisThickness { get; set; } = 0.05f;

	[Export]
	public float VelocityScale { get; set; } = 0.5f;

	[Export]
	public float VelocityThickness { get; set; } = 0.08f;

	private MeshInstance3D _xAxis;
	private MeshInstance3D _yAxis;
	private MeshInstance3D _zAxis;
	private MeshInstance3D _velocityVector;

	private StandardMaterial3D _xMaterial;
	private StandardMaterial3D _yMaterial;
	private StandardMaterial3D _zMaterial;
	private StandardMaterial3D _velocityMaterial;

	private bool _isVisible = false;

	public override void _Ready()
	{
		CreateAxes();
		CreateVelocityVector();
		UpdateVisibility();
	}

	public override void _Process(double delta)
	{
		// Keep axes aligned with world space by counteracting parent rotation
		if (GetParent() is Node3D parent)
		{
			// Set our rotation to be the inverse of the parent's global rotation
			// This makes our local axes always point in world directions
			GlobalTransform = new Transform3D(Basis.Identity, GlobalPosition);
		}
	}

	private void CreateAxes()
	{
		// Create materials
		_xMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(1, 0, 0), // Red for X
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			DisableReceiveShadows = true,
			NoDepthTest = true // Always visible through objects
		};

		_yMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0, 1, 0), // Green for Y
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			DisableReceiveShadows = true,
			NoDepthTest = true
		};

		_zMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(0, 0, 1), // Blue for Z
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			DisableReceiveShadows = true,
			NoDepthTest = true
		};

		// Create X axis (Red)
		_xAxis = CreateAxisMesh(_xMaterial, new Vector3(1, 0, 0));
		AddChild(_xAxis);

		// Create Y axis (Green)
		_yAxis = CreateAxisMesh(_yMaterial, new Vector3(0, 1, 0));
		AddChild(_yAxis);

		// Create Z axis (Blue)
		_zAxis = CreateAxisMesh(_zMaterial, new Vector3(0, 0, 1));
		AddChild(_zAxis);
	}

	private MeshInstance3D CreateAxisMesh(StandardMaterial3D material, Vector3 direction)
	{
		var meshInstance = new MeshInstance3D();

		var cylinderMesh = new CylinderMesh
		{
			TopRadius = AxisThickness,
			BottomRadius = AxisThickness,
			Height = AxisLength
		};

		meshInstance.Mesh = cylinderMesh;
		meshInstance.MaterialOverride = material;

		// Position and rotate the cylinder to point in the correct direction
		meshInstance.Position = direction * (AxisLength / 2.0f);

		// Rotate the cylinder to align with the direction
		if (direction.X != 0)
		{
			meshInstance.RotationDegrees = new Vector3(0, 0, -90);
		}
		else if (direction.Z != 0)
		{
			meshInstance.RotationDegrees = new Vector3(90, 0, 0);
		}
		// Y axis doesn't need rotation as cylinder default is Y-up

		return meshInstance;
	}

	private void CreateVelocityVector()
	{
		_velocityMaterial = new StandardMaterial3D
		{
			AlbedoColor = new Color(1, 1, 0), // Yellow for velocity
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			DisableReceiveShadows = true,
			NoDepthTest = true
		};

		_velocityVector = new MeshInstance3D
		{
			MaterialOverride = _velocityMaterial
		};

		AddChild(_velocityVector);
	}

	/// <summary>
	/// Updates the velocity vector visualization based on the current velocity.
	/// </summary>
	/// <param name="velocity">The velocity vector in world/global coordinates</param>
	public void UpdateVelocity(Vector3 velocity)
	{
		if (_velocityVector == null) return;

		float speed = velocity.Length();

		// Only show velocity vector if there's meaningful movement
		if (speed < 0.01f)
		{
			_velocityVector.Visible = false;
			return;
		}

		_velocityVector.Visible = _isVisible;

		// Scale the arrow based on velocity magnitude
		float arrowLength = speed * VelocityScale;

		// Create arrow mesh (cylinder + cone for tip)
		var cylinderLength = arrowLength * 0.8f;
		var coneLength = arrowLength * 0.2f;

		// Update cylinder
		var cylinderMesh = new CylinderMesh
		{
			TopRadius = VelocityThickness,
			BottomRadius = VelocityThickness,
			Height = cylinderLength
		};

		_velocityVector.Mesh = cylinderMesh;

		// Position the arrow to start at the origin and point in velocity direction
		var direction = velocity.Normalized();
		_velocityVector.Position = direction * (cylinderLength / 2.0f);

		// Rotate to align with velocity direction
		if (direction.Length() > 0.001f)
		{
			// Calculate rotation to align Y-up cylinder with velocity direction
			var up = Vector3.Up;
			var rotationAxis = up.Cross(direction).Normalized();
			var angle = Mathf.Acos(up.Dot(direction));

			if (rotationAxis.Length() > 0.001f)
			{
				_velocityVector.Transform = new Transform3D(
					new Basis(rotationAxis, angle),
					_velocityVector.Position
				);
			}
			else if (direction.Dot(up) < 0)
			{
				// Handle 180-degree case
				_velocityVector.RotationDegrees = new Vector3(180, 0, 0);
			}
		}
	}

	/// <summary>
	/// Shows or hides all debug visualizations.
	/// </summary>
	public void SetVisible(bool visible)
	{
		_isVisible = visible;
		UpdateVisibility();
	}

	/// <summary>
	/// Toggles the visibility of debug visualizations.
	/// </summary>
	public void Toggle()
	{
		SetVisible(!_isVisible);
	}

	private void UpdateVisibility()
	{
		if (_xAxis != null) _xAxis.Visible = _isVisible;
		if (_yAxis != null) _yAxis.Visible = _isVisible;
		if (_zAxis != null) _zAxis.Visible = _isVisible;
		if (_velocityVector != null) _velocityVector.Visible = _isVisible;
	}

	/// <summary>
	/// Gets the current visibility state.
	/// </summary>
	public bool IsVisible()
	{
		return _isVisible;
	}
}
