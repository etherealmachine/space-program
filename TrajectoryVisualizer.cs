using Godot;
using System;
using System.Collections.Generic;

public partial class TrajectoryVisualizer : Node3D
{
	private ImmediateMesh _mesh;
	private MeshInstance3D _meshInstance;
	private StandardMaterial3D _material;

	private const int NUM_SEGMENTS = 200; // Number of segments for smooth ellipse
	private const float LINE_THICKNESS = 0.05f;

	[Export]
	public bool ShowTrajectory { get; set; } = true;

	[Export]
	public Color TrajectoryColor { get; set; } = new Color(0, 1, 1, 0.6f); // Cyan with transparency

	public override void _Ready()
	{
		// Create mesh instance for rendering
		_meshInstance = new MeshInstance3D();
		AddChild(_meshInstance);

		// Create immediate mesh for dynamic rendering
		_mesh = new ImmediateMesh();
		_meshInstance.Mesh = _mesh;

		// Create material with transparency
		_material = new StandardMaterial3D();
		_material.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
		_material.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
		_material.NoDepthTest = true; // Always visible
		_material.AlbedoColor = TrajectoryColor;
		_material.CullMode = BaseMaterial3D.CullModeEnum.Disabled; // Visible from both sides

		_meshInstance.MaterialOverride = _material;
	}

	/// <summary>
	/// Calculate and render the orbital trajectory based on current state
	/// </summary>
	public void UpdateTrajectory(Vector3 position, Vector3 velocity, float planetMass, float planetRadius, float gravitationalConstant)
	{
		if (!ShowTrajectory)
		{
			_mesh.ClearSurfaces();
			return;
		}

		// Calculate orbital parameters
		var orbitalParams = CalculateOrbitalParameters(position, velocity, planetMass, gravitationalConstant);

		// Check if orbit is valid (not escape trajectory or crash trajectory)
		if (orbitalParams.Eccentricity >= 1.0f || orbitalParams.SemiMajorAxis < 0)
		{
			// Hyperbolic or parabolic trajectory - don't draw for now
			_mesh.ClearSurfaces();
			return;
		}

		// Check if periapsis is below surface
		float periapsis = orbitalParams.SemiMajorAxis * (1 - orbitalParams.Eccentricity);
		if (periapsis < planetRadius)
		{
			// Trajectory intersects planet - draw only the valid portion
			DrawPartialOrbit(orbitalParams, position, planetRadius);
		}
		else
		{
			// Complete orbit is valid
			DrawCompleteOrbit(orbitalParams);
		}
	}

	private OrbitalParameters CalculateOrbitalParameters(Vector3 position, Vector3 velocity, float planetMass, float gravitationalConstant)
	{
		// Standard gravitational parameter
		float mu = gravitationalConstant * planetMass;

		// Distance from planet center
		float r = position.Length();
		float v = velocity.Length();

		// Specific orbital energy: ε = v²/2 - μ/r
		float specificEnergy = (v * v) / 2.0f - mu / r;

		// Specific angular momentum vector: h = r × v
		Vector3 angularMomentumVec = position.Cross(velocity);
		float h = angularMomentumVec.Length(); // Specific angular momentum magnitude

		// Semi-major axis: a = -μ / (2ε)
		float semiMajorAxis = -mu / (2.0f * specificEnergy);

		// Eccentricity: e = sqrt(1 + (2εh²) / μ²)
		float eccentricity = Mathf.Sqrt(1.0f + (2.0f * specificEnergy * h * h) / (mu * mu));

		// Semi-minor axis: b = a * sqrt(1 - e²)
		float semiMinorAxis = semiMajorAxis * Mathf.Sqrt(1.0f - eccentricity * eccentricity);

		// Orbital plane normal (perpendicular to orbit)
		Vector3 normal = angularMomentumVec.Normalized();

		// Eccentricity vector (points toward periapsis)
		Vector3 eccentricityVec = ((v * v - mu / r) * position - position.Dot(velocity) * velocity) / mu;

		// Direction to periapsis (major axis direction)
		Vector3 periapsisDir = eccentricityVec.Normalized();
		if (eccentricity < 0.0001f) // Nearly circular
		{
			// For circular orbits, use current position as reference
			periapsisDir = position.Normalized();
		}

		// Minor axis direction (perpendicular to periapsis in orbital plane)
		Vector3 minorAxisDir = normal.Cross(periapsisDir).Normalized();

		return new OrbitalParameters
		{
			SemiMajorAxis = semiMajorAxis,
			SemiMinorAxis = semiMinorAxis,
			Eccentricity = eccentricity,
			Normal = normal,
			PeriapsisDirection = periapsisDir,
			MinorAxisDirection = minorAxisDir,
			SpecificEnergy = specificEnergy,
			AngularMomentum = h
		};
	}

	private void DrawCompleteOrbit(OrbitalParameters orbit)
	{
		_mesh.ClearSurfaces();
		_mesh.SurfaceBegin(Mesh.PrimitiveType.LineStrip);

		// Draw ellipse using parametric equation
		for (int i = 0; i <= NUM_SEGMENTS; i++)
		{
			float t = (float)i / NUM_SEGMENTS * Mathf.Tau; // 0 to 2π
			Vector3 point = GetEllipsePoint(orbit, t);
			_mesh.SurfaceAddVertex(point);
		}

		_mesh.SurfaceEnd();
	}

	private void DrawPartialOrbit(OrbitalParameters orbit, Vector3 currentPos, float planetRadius)
	{
		_mesh.ClearSurfaces();

		// Calculate the true anomaly range where orbit is above surface
		List<Vector3> validPoints = new List<Vector3>();

		for (int i = 0; i <= NUM_SEGMENTS; i++)
		{
			float t = (float)i / NUM_SEGMENTS * Mathf.Tau;
			Vector3 point = GetEllipsePoint(orbit, t);

			if (point.Length() >= planetRadius)
			{
				validPoints.Add(point);
			}
		}

		if (validPoints.Count < 2)
		{
			return; // Not enough points to draw
		}

		_mesh.SurfaceBegin(Mesh.PrimitiveType.LineStrip);
		foreach (var point in validPoints)
		{
			_mesh.SurfaceAddVertex(point);
		}
		_mesh.SurfaceEnd();
	}

	private Vector3 GetEllipsePoint(OrbitalParameters orbit, float trueAnomaly)
	{
		// Ellipse in polar coordinates: r = a(1-e²) / (1 + e*cos(θ))
		float r = orbit.SemiMajorAxis * (1.0f - orbit.Eccentricity * orbit.Eccentricity) /
				  (1.0f + orbit.Eccentricity * Mathf.Cos(trueAnomaly));

		// Convert to Cartesian coordinates in orbital plane
		float x = r * Mathf.Cos(trueAnomaly);
		float y = r * Mathf.Sin(trueAnomaly);

		// Transform to 3D space using orbital orientation
		Vector3 point = x * orbit.PeriapsisDirection + y * orbit.MinorAxisDirection;

		return point;
	}

	public void SetVisible(bool visible)
	{
		ShowTrajectory = visible;
		if (!visible && _mesh != null)
		{
			_mesh.ClearSurfaces();
		}
	}

	private struct OrbitalParameters
	{
		public float SemiMajorAxis;
		public float SemiMinorAxis;
		public float Eccentricity;
		public Vector3 Normal;
		public Vector3 PeriapsisDirection;
		public Vector3 MinorAxisDirection;
		public float SpecificEnergy;
		public float AngularMomentum;
	}
}
