using System.Globalization;
using Godot;

namespace Skies;

/// <summary>
/// The sky over an open sea, with a fly camera to go up into the clouds: right drag looks, WASD moves along the view,
/// Q/E down and up, Shift is faster, the wheel sets the speed. F1 hides the panel (DemoRoot.Options.cs). Flags:
/// <c>--sky id</c>, <c>--clouds id</c> (a preset and a cloud style of features/Sky/presets), <c>--cloudmap id</c> (a
/// painted map of Demo/cloudmaps), <c>--fly x,y,z,yaw,pitch</c>; the scripted runs are in DemoRoot.Runs.cs.
/// </summary>
public partial class DemoRoot : Node3D
{
    const string MapFolder = "res://src/features/Demo/cloudmaps/";

    Skyscape _sky;
    Camera3D _camera;
    bool _looking;
    float _speed = 80f, _yaw = 55f, _pitch = 8f;
    string _cloudMap = "none";

    public override void _Ready()
    {
        _sky = GetNode<Skyscape>("Skyscape");
        _camera = GetNode<Camera3D>("Camera");
        _camera.Position = new Vector3(0f, 20f, 0f);
        string[] args = OS.GetCmdlineUserArgs();
        if (Arg(args, "--sky") is { } sky) LoadSky(sky);
        if (Arg(args, "--clouds") is { } clouds) LoadClouds(clouds);
        if (Arg(args, "--cloudmap") is { } map) LoadCloudMap(map);
        if (Arg(args, "--fly") is { } fly)
        {
            var p = Array.ConvertAll(fly.Split(','), s => float.Parse(s, CultureInfo.InvariantCulture));
            if (p.Length >= 5) (_camera.Position, _yaw, _pitch) = (new Vector3(p[0], p[1], p[2]), p[3], p[4]);
        }
        Aim();
        BuildPanel();
        ReadRunFlags(args);
    }

    static string Arg(string[] args, string name)
    {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    void LoadSky(string id) => _sky.LoadSky($"{Skyscape.SkyFolder}{id}.json");

    void LoadClouds(string id) => _sky.LoadClouds($"{Skyscape.CloudFolder}{id}.json");

    void LoadCloudMap(string id)
    {
        _cloudMap = id;
        _sky.SetCloudMap(id == "none" ? null : $"{MapFolder}{id}.json");
    }

    void Aim() => _camera.Rotation = new Vector3(Mathf.DegToRad(_pitch), Mathf.DegToRad(_yaw), 0f);

    public override void _Process(double delta)
    {
        RefreshPanel(delta);
        if (Scripted)
        {
            StepRuns(delta);
            return;
        }
        float Axis(Key plus, Key minus) => (Input.IsKeyPressed(plus) ? 1 : 0) - (Input.IsKeyPressed(minus) ? 1 : 0);
        var move = _camera.GlobalBasis * new Vector3(Axis(Key.D, Key.A), 0f, Axis(Key.S, Key.W))
            + Vector3.Up * Axis(Key.E, Key.Q);
        var to = _camera.Position + move * _speed * (Input.IsKeyPressed(Key.Shift) ? 8f : 1f) * (float)delta;
        _camera.Position = to with { Y = Mathf.Max(to.Y, 2f) };
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Scripted) return;
        switch (e)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.Right } button:
                _looking = button.Pressed;
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }:
                _speed = Mathf.Min(_speed * 1.25f, 3000f);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }:
                _speed = Mathf.Max(_speed * 0.8f, 2f);
                break;
            case InputEventMouseMotion motion when _looking:
                _yaw -= motion.Relative.X * 0.2f;
                _pitch = Mathf.Clamp(_pitch - motion.Relative.Y * 0.2f, -89f, 89f);
                Aim();
                break;
        }
    }
}
