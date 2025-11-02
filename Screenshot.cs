using Godot;
using System;

public partial class Screenshot : Node
{
	private string _screenshotDir = "screenshots";
	private float _screenshotTimer = -1;
	private bool _shouldQuitAfterScreenshot = false;

	public override void _Ready()
	{
		// Ensure screenshots directory exists
		if (!DirAccess.DirExistsAbsolute(_screenshotDir))
		{
			DirAccess.MakeDirAbsolute(_screenshotDir);
		}

		// Check for --screenshot-after command line argument
		var args = OS.GetCmdlineArgs();
		foreach (var arg in args)
		{
			if (arg.StartsWith("--screenshot-after="))
			{
				var timeStr = arg.Substring("--screenshot-after=".Length);
				if (float.TryParse(timeStr, out float seconds))
				{
					_screenshotTimer = seconds;
					_shouldQuitAfterScreenshot = true;
					GD.Print($"Screenshot will be taken after {seconds} seconds");
				}
			}
		}
	}

	public override void _Process(double delta)
	{
		if (_screenshotTimer > 0)
		{
			_screenshotTimer -= (float)delta;
			if (_screenshotTimer <= 0)
			{
				TakeScreenshot();
				if (_shouldQuitAfterScreenshot)
				{
					GetTree().Quit();
				}
			}
		}
	}

	public override void _Input(InputEvent @event)
	{
		// Check for F12 key press
		if (@event is InputEventKey keyEvent && keyEvent.Pressed && !keyEvent.Echo)
		{
			if (keyEvent.Keycode == Key.F12)
			{
				TakeScreenshot();
			}
		}
	}

	private void TakeScreenshot()
	{
		// Get the viewport
		var viewport = GetViewport();
		var image = viewport.GetTexture().GetImage();

		// Generate filename with timestamp
		var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
		var filename = $"{_screenshotDir}/screenshot_{timestamp}.png";

		// Save the screenshot
		var error = image.SavePng(filename);

		if (error == Error.Ok)
		{
			GD.Print($"Screenshot saved to: {filename}");
		}
		else
		{
			GD.PrintErr($"Failed to save screenshot: {error}");
		}
	}

	// Public method to manually trigger screenshot (can be called from other scripts)
	public void CaptureScreenshot()
	{
		TakeScreenshot();
	}
}
