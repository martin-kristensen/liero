using Godot;

namespace Liero.Game;

/// <summary>The light for 3D models in the menu, which are not part of the game's own world.</summary>
public static class MenuLight
{
    public static DirectionalLight3D Create() => new()
    {
        RotationDegrees = new Vector3(-40, -30, 0),
        LightEnergy = 1.2f,
    };

    public static Environment CreateEnvironment() => new()
    {
        AmbientLightSource = Environment.AmbientSource.Color,
        AmbientLightColor = new Color(0.75f, 0.8f, 1),
        AmbientLightEnergy = 0.6f,
    };
}
