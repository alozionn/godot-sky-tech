using System.Globalization;
using Godot;

namespace Skies;

/// <summary>
/// The demo's panel (F1): the preset, style and cloud map in use, and the sky's settings as live knobs.
/// </summary>
public partial class DemoRoot
{
    readonly List<Parameter> _parameters = [];
    double _refreshClock;

    static string[] Ids(string folder) => DirAccess.GetFilesAt(folder)
        .Where(n => n.EndsWith(".json", StringComparison.Ordinal)).Select(n => n[..^5])
        .OrderBy(n => n, StringComparer.Ordinal).ToArray();

    void BuildPanel()
    {
        _parameters.AddRange(Options());
        GetNode<ParameterPanel>("Ui/Panel").Show([new ParameterSet("Sky", _parameters)]);
    }

    // WHY: code changes values behind the panel's back (a preset sets them all); four times a second is enough
    void RefreshPanel(double delta)
    {
        _refreshClock += delta;
        if (_refreshClock < 0.25) return;
        _refreshClock = 0;
        foreach (var p in _parameters) p.Refresh();
    }

    void ChangeSky(Action<SkySettings> change)
    {
        var s = _sky.Settings.Copy();
        change(s);
        _sky.Apply(s);
    }

    List<Parameter> Options()
    {
        var sun = GetNode<DirectionalLight3D>("Sun");
        float SunYaw() => Mathf.RadToDeg(Mathf.Atan2(sun.GlobalBasis.Z.X, sun.GlobalBasis.Z.Z));
        float SunElevation() => Mathf.RadToDeg(Mathf.Asin(Mathf.Clamp(sun.GlobalBasis.Z.Y, -1f, 1f)));
        return
        [
            Parameter.Bool("sky_on", "Volumetric sky", "", 0, () => _sky.Active, _sky.SetActive),
            Parameter.Enum("sky_preset", "Sky preset", "", 1, Ids(Skyscape.SkyFolder),
                () => _sky.Settings.Id, LoadSky),
            Parameter.Enum("cloud_style", "Cloud style", "", 2, Ids(Skyscape.CloudFolder),
                () => _sky.Settings.Clouds.Id, LoadClouds),
            Parameter.Enum("cloud_map", "Cloud map", "", 3, ["none", .. Ids(MapFolder)],
                () => _cloudMap, LoadCloudMap),
            Parameter.Float("sun_elevation", "Sun elevation (°)", "", 4, SunElevation,
                v => ChangeSky(s => (s.SunElevation, s.SunYaw) = (v, SunYaw())), -15, 90, 0.25),
            Parameter.Float("sun_yaw", "Sun from (°)", "", 5, SunYaw,
                v => ChangeSky(s => (s.SunYaw, s.SunElevation) = (v, SunElevation())), -180, 180, 1),
            Parameter.Float("coverage", "Cloud cover", "", 6, () => _sky.Settings.Coverage,
                v => ChangeSky(s => s.Coverage = v), 0, 1, 0.01),
            Parameter.Float("cloud_type", "Cloud type", "", 7, () => _sky.Settings.CloudType,
                v => ChangeSky(s => s.CloudType = v), 0, 1, 0.01),
            Parameter.Float("storms", "Storm towers", "", 8, () => _sky.Settings.Storms,
                v => ChangeSky(s => s.Storms = v), 0, 1, 0.01),
            Parameter.Float("extinction", "Cloud density (1/m)", "", 9, () => _sky.Settings.Extinction,
                v => ChangeSky(s => s.Extinction = v), 0.002, 0.12, 0.001),
            Parameter.Float("cirrus", "Cirrus", "", 10, () => _sky.Settings.Cirrus, v => ChangeSky(s => s.Cirrus = v),
                0, 1, 0.01),
            Parameter.Float("cirrocumulus", "Cirrocumulus", "", 11, () => _sky.Settings.Cirrocumulus,
                v => ChangeSky(s => s.Cirrocumulus = v), 0, 1, 0.01),
            Parameter.Float("cloud_wind", "Cloud wind (m/s)", "", 12, () => _sky.Settings.WindSpeed,
                v => ChangeSky(s => s.WindSpeed = v), 0, 80, 0.5),
            Parameter.Float("planet", "Planet", "", 13, () => _sky.Settings.Planet,
                v => ChangeSky(s => s.Planet = v), 0, 2, 0.05),
            Parameter.Float("time_lapse", "Time-lapse (x)", "", 14, () => _sky.Settings.TimeScale,
                v => ChangeSky(s => s.TimeScale = v), 0, 300, 1),
            Parameter.Float("shafts", "Light shafts", "", 15, () => _sky.Settings.Shafts,
                v => ChangeSky(s => s.Shafts = v), 0, 4, 0.05),
            Parameter.Float("cloud_shadows", "Cloud shadows", "", 16, () => _sky.Settings.CloudShadows,
                v => ChangeSky(s => s.CloudShadows = v), 0, 1, 0.05),
            Parameter.Float("cloud_stretch", "Cloud stretch (x)", "", 17, () => _sky.Settings.CloudStretch,
                v => ChangeSky(s => s.CloudStretch = v), 1, 4, 0.05),
            Parameter.Int("steps", "March steps", "", 18, () => _sky.Settings.Steps,
                v => ChangeSky(s => s.Steps = v), 16, 192),
            Parameter.Readout("height", "Camera height", "", 19,
                () => $"{_camera.GlobalPosition.Y.ToString("F0", CultureInfo.InvariantCulture)} m"),
        ];
    }
}
