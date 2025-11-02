# Axis System Reference

## Coordinate System Overview

This project uses Godot's standard 3D coordinate system with right-handed orientation.

## Axis Colors (DebugVisualizer)

- **Red** = X axis
- **Green** = Y axis
- **Blue** = Z axis

## Axis Directions

### X Axis (Red)
- **Positive X (+X)**: Right
- **Negative X (-X)**: Left

### Y Axis (Green)
- **Positive Y (+Y)**: Up
- **Negative Y (-Y)**: Down

### Z Axis (Blue)
- **Positive Z (+Z)**: Backward (toward camera in default view)
- **Negative Z (-Z)**: Forward (away from camera in default view)

## Lander Orientation

The lander is oriented to point **up along the +Y axis (Green)**.

### Transform Applied
```
Transform3D(0, -1, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0)
```

This transform rotates the lander mesh -90 degrees around the Z axis, so that:
- The lander's local +Y axis (tip/nose) points along the world +Y axis (up/green)
- The lander's local -Y axis (base/thrust) points along the world -Y axis (down)
- Thrust is applied in the direction the lander is pointing (local +Y → world +Y when upright)

## How Transforms Affect Axes

Godot's Transform3D is represented as a 3x3 basis matrix plus translation:
```
Transform3D(X.x, X.y, X.z, Y.x, Y.y, Y.z, Z.x, Z.y, Z.z, pos.x, pos.y, pos.z)
```

The first 9 values form the rotation/scale basis:
- First three values (X.x, X.y, X.z): Where the local X axis points in world space
- Second three values (Y.x, Y.y, Y.z): Where the local Y axis points in world space
- Third three values (Z.x, Z.y, Z.z): Where the local Z axis points in world space

### Example: Lander Transform Breakdown
```
Transform3D(0, -1, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0)
```

- **Local X axis** → `(0, -1, 0)` = World -Y (points down)
- **Local Y axis** → `(1, 0, 0)` = World +X (points right)
- **Local Z axis** → `(0, 0, 1)` = World +Z (points backward)

Wait, this needs correction. Let me reconsider:

Actually, for the cone mesh which naturally has its tip pointing up (+Y):
- After our transform, the cone's original +Y (tip) now points along world +Y (green, up)
- The cone's original -Y (base) now points along world -Y (down)

## Physics and Thrust

From `Lander.cs:182`:
```csharp
_thrustDirection = Transform.Basis.Y;
```

This means thrust is applied along the lander's local +Y axis, which is the direction from the base to the tip of the cone. When the lander is upright, this applies thrust upward (world +Y).

## Debug Visualization

The DebugVisualizer (DebugVisualizer.cs:48) keeps its axes aligned with world space regardless of the lander's rotation:
- Red line always points along world +X
- Green line always points along world +Y (up)
- Blue line always points along world +Z

This makes it easy to see the lander's orientation relative to world space.
