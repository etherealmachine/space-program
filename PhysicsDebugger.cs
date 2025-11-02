using Godot;
using System;

/// <summary>
/// Tracks and validates conservation laws in orbital mechanics.
/// Monitors energy, angular momentum, and other physics properties.
/// </summary>
public partial class PhysicsDebugger : Node
{
	private Planet _planet;
	private Lander _lander;

	// Initial values for conservation tracking
	private float _initialTotalEnergy;
	private Vector3 _initialAngularMomentum;
	private float _initialOrbitalSpeed;
	private float _initialAltitude;
	private bool _initialized = false;

	// Current values
	private float _currentTotalEnergy;
	private Vector3 _currentAngularMomentum;
	private float _currentKineticEnergy;
	private float _currentPotentialEnergy;
	private float _currentOrbitalSpeed;
	private float _currentAltitude;

	// Conservation tracking
	private float _energyDrift;
	private float _angularMomentumDrift;
	private float _energyDriftPercent;
	private float _angularMomentumDriftPercent;

	// Tracking over time
	private float _timeSinceStart = 0.0f;
	private float _maxEnergyDrift = 0.0f;
	private float _maxAngularMomentumDrift = 0.0f;

	public void Initialize(Planet planet, Lander lander)
	{
		_planet = planet;
		_lander = lander;

		// Wait one frame for velocities to stabilize
		CallDeferred(nameof(CaptureInitialState));
	}

	private void CaptureInitialState()
	{
		if (_planet == null || _lander == null) return;

		_initialTotalEnergy = CalculateTotalEnergy();
		_initialAngularMomentum = CalculateAngularMomentum();
		_initialOrbitalSpeed = _lander.LinearVelocity.Length();
		_initialAltitude = CalculateAltitude();
		_initialized = true;

		GD.Print("=== Physics Debugger Initialized ===");
		GD.Print($"Initial Total Energy: {_initialTotalEnergy:F2} J");
		GD.Print($"Initial Angular Momentum: {_initialAngularMomentum.Length():F2} kg·m²/s");
		GD.Print($"Initial Orbital Speed: {_initialOrbitalSpeed:F2} m/s");
		GD.Print($"Initial Altitude: {_initialAltitude:F2} m");
	}

	public void Update(double delta)
	{
		if (!_initialized || _planet == null || _lander == null) return;

		_timeSinceStart += (float)delta;

		// Calculate current physics values
		_currentTotalEnergy = CalculateTotalEnergy();
		_currentAngularMomentum = CalculateAngularMomentum();
		_currentKineticEnergy = CalculateKineticEnergy();
		_currentPotentialEnergy = CalculatePotentialEnergy();
		_currentOrbitalSpeed = _lander.LinearVelocity.Length();
		_currentAltitude = CalculateAltitude();

		// Calculate drifts
		_energyDrift = _currentTotalEnergy - _initialTotalEnergy;
		_angularMomentumDrift = (_currentAngularMomentum - _initialAngularMomentum).Length();

		// Calculate percentage drifts (avoid division by zero)
		_energyDriftPercent = _initialTotalEnergy != 0
			? (_energyDrift / Mathf.Abs(_initialTotalEnergy)) * 100.0f
			: 0.0f;
		_angularMomentumDriftPercent = _initialAngularMomentum.Length() != 0
			? (_angularMomentumDrift / _initialAngularMomentum.Length()) * 100.0f
			: 0.0f;

		// Track maximum drifts
		_maxEnergyDrift = Mathf.Max(_maxEnergyDrift, Mathf.Abs(_energyDrift));
		_maxAngularMomentumDrift = Mathf.Max(_maxAngularMomentumDrift, _angularMomentumDrift);
	}

	private float CalculateTotalEnergy()
	{
		return CalculateKineticEnergy() + CalculatePotentialEnergy();
	}

	private float CalculateKineticEnergy()
	{
		// KE = 0.5 * m * v²
		float speed = _lander.LinearVelocity.Length();
		return 0.5f * _lander.Mass * speed * speed;
	}

	private float CalculatePotentialEnergy()
	{
		// Gravitational PE = -G * M * m / r
		// Negative because we define PE = 0 at infinity
		float distance = (_lander.GlobalPosition - _planet.GlobalPosition).Length();
		if (distance < 0.01f) distance = 0.01f; // Prevent division by zero

		return -_planet.GravitationalConstant * _planet.Mass * _lander.Mass / distance;
	}

	private Vector3 CalculateAngularMomentum()
	{
		// L = r × p = r × (m * v)
		// where r is position relative to planet center
		Vector3 r = _lander.GlobalPosition - _planet.GlobalPosition;
		Vector3 p = _lander.Mass * _lander.LinearVelocity;
		return r.Cross(p);
	}

	private float CalculateAltitude()
	{
		float distance = (_lander.GlobalPosition - _planet.GlobalPosition).Length();
		return distance - _planet.Radius;
	}

	/// <summary>
	/// Calculates the specific orbital energy (energy per unit mass)
	/// For circular orbits, this should remain constant.
	/// </summary>
	private float CalculateSpecificOrbitalEnergy()
	{
		float speed = _lander.LinearVelocity.Length();
		float distance = (_lander.GlobalPosition - _planet.GlobalPosition).Length();

		// ε = v²/2 - μ/r, where μ = GM
		float mu = _planet.GravitationalConstant * _planet.Mass;
		return (speed * speed / 2.0f) - (mu / distance);
	}

	/// <summary>
	/// Prints detailed diagnostics to console
	/// </summary>
	public void PrintDiagnostics()
	{
		if (!_initialized) return;

		GD.Print("\n=== Physics Conservation Diagnostics ===");
		GD.Print($"Time Elapsed: {_timeSinceStart:F2} s");
		GD.Print("\n--- Energy Analysis ---");
		GD.Print($"Initial Total Energy: {_initialTotalEnergy:F2} J");
		GD.Print($"Current Total Energy: {_currentTotalEnergy:F2} J");
		GD.Print($"Current Kinetic Energy: {_currentKineticEnergy:F2} J");
		GD.Print($"Current Potential Energy: {_currentPotentialEnergy:F2} J");
		GD.Print($"Energy Drift: {_energyDrift:F2} J ({_energyDriftPercent:F4}%)");
		GD.Print($"Max Energy Drift: {_maxEnergyDrift:F2} J");

		GD.Print("\n--- Angular Momentum Analysis ---");
		GD.Print($"Initial Angular Momentum: {_initialAngularMomentum.Length():F2} kg·m²/s");
		GD.Print($"Initial L Vector: {_initialAngularMomentum}");
		GD.Print($"Current Angular Momentum: {_currentAngularMomentum.Length():F2} kg·m²/s");
		GD.Print($"Current L Vector: {_currentAngularMomentum}");
		GD.Print($"Angular Momentum Drift: {_angularMomentumDrift:F2} kg·m²/s ({_angularMomentumDriftPercent:F4}%)");
		GD.Print($"Max Angular Momentum Drift: {_maxAngularMomentumDrift:F2} kg·m²/s");

		GD.Print("\n--- Orbital Parameters ---");
		GD.Print($"Initial Speed: {_initialOrbitalSpeed:F2} m/s");
		GD.Print($"Current Speed: {_currentOrbitalSpeed:F2} m/s");
		GD.Print($"Speed Change: {_currentOrbitalSpeed - _initialOrbitalSpeed:F2} m/s");
		GD.Print($"Initial Altitude: {_initialAltitude:F2} m");
		GD.Print($"Current Altitude: {_currentAltitude:F2} m");
		GD.Print($"Altitude Change: {_currentAltitude - _initialAltitude:F2} m");

		GD.Print("\n--- Conservation Status ---");
		CheckConservationLaws();
		GD.Print("=====================================\n");
	}

	private void CheckConservationLaws()
	{
		// Energy should be conserved to within numerical precision
		// Typical tolerance for Euler integration: ~0.1-1% per orbit
		const float ENERGY_WARNING_THRESHOLD = 0.5f; // 0.5% drift
		const float ENERGY_ERROR_THRESHOLD = 2.0f; // 2% drift

		const float ANGULAR_MOMENTUM_WARNING_THRESHOLD = 0.1f; // 0.1% drift
		const float ANGULAR_MOMENTUM_ERROR_THRESHOLD = 1.0f; // 1% drift

		// Check energy conservation
		if (Mathf.Abs(_energyDriftPercent) < ENERGY_WARNING_THRESHOLD)
		{
			GD.Print("✓ Energy Conservation: GOOD");
		}
		else if (Mathf.Abs(_energyDriftPercent) < ENERGY_ERROR_THRESHOLD)
		{
			GD.Print("⚠ Energy Conservation: WARNING - Drift detected");
		}
		else
		{
			GD.Print("✗ Energy Conservation: POOR - Significant drift!");
		}

		// Check angular momentum conservation
		// This should be VERY well conserved for central force motion
		if (_angularMomentumDriftPercent < ANGULAR_MOMENTUM_WARNING_THRESHOLD)
		{
			GD.Print("✓ Angular Momentum Conservation: GOOD");
		}
		else if (_angularMomentumDriftPercent < ANGULAR_MOMENTUM_ERROR_THRESHOLD)
		{
			GD.Print("⚠ Angular Momentum Conservation: WARNING - Drift detected");
		}
		else
		{
			GD.Print("✗ Angular Momentum Conservation: POOR - Significant drift!");
		}
	}

	// Getters for UI display
	public float GetEnergyDriftPercent() => _energyDriftPercent;
	public float GetAngularMomentumDriftPercent() => _angularMomentumDriftPercent;
	public float GetCurrentTotalEnergy() => _currentTotalEnergy;
	public float GetInitialTotalEnergy() => _initialTotalEnergy;
	public Vector3 GetCurrentAngularMomentum() => _currentAngularMomentum;
	public Vector3 GetInitialAngularMomentum() => _initialAngularMomentum;
	public bool IsInitialized() => _initialized;
}
