using Godot;

namespace Skies;

/// <summary>
/// The demo's scripted runs, for reviewing a change without the editor; <c>--noui</c> hides the panel and the FPS
/// counter. <c>--shot path.png</c>: one frame, with each sky pass's GPU time. <c>--flicker path.png [--frames n]</c>:
/// temporal noise, which a still cannot show. The sky stands still (time-lapse 0), so only noise changes between
/// frames: after 4 s to settle, n frames (default 60) are read back, and each pixel's mean brightness change from one
/// to the next is the flicker the eye sees. It prints the mean and 99th percentile over the frame and its top half, and
/// saves a heat map: the frame darkened, with flicker in red (full red at 8 levels of 255).
/// </summary>
public partial class DemoRoot
{
    string _shotPath;
    double _shotClock;

    bool Scripted => _shotPath != null || _flickerPath != null;

    void ReadRunFlags(string[] args)
    {
        _shotPath = Arg(args, "--shot");
        _flickerPath = Arg(args, "--flicker");
        if (Arg(args, "--frames") is { } frames)
            _flickerFrames = int.Parse(frames, System.Globalization.CultureInfo.InvariantCulture);
        if (Array.IndexOf(args, "--noui") < 0) return;
        GetNode<CanvasLayer>("Ui").Hide();
        GetNodeOrNull<CanvasLayer>("/root/DebugMenu")?.Hide();
    }

    void StepRuns(double delta)
    {
        if (_shotPath != null) StepShot(delta);
        else StepFlicker(delta);
    }

    /// <summary>Settles for 3 s, times the sky passes over the next 2 s, saves the frame and quits.</summary>
    void StepShot(double delta)
    {
        _shotClock += delta;
        if (_shotClock > 3) _sky.Effect.Profile = true;
        if (_shotClock <= 5) return;
        GD.Print($"[Sky] {_sky.Effect.ProfileReport()}");
        GetViewport().GetTexture().GetImage().SavePng(_shotPath);
        _shotPath = null;
        GetTree().Quit();
    }

    string _flickerPath;
    int _flickerFrames = 60, _flickerTaken = -1;
    double _flickerClock;
    float[] _flickerPrev, _flickerSum;
    Image _flickerLast;


    void StepFlicker(double delta)
    {
        _flickerClock += delta;
        if (_flickerTaken < 0)
        {
            _sky.Settings.TimeScale = 0f;
            if (_flickerClock < 4) return;
            _flickerTaken = 0;
        }
        var image = GetViewport().GetTexture().GetImage();
        image.Convert(Image.Format.Rgb8);
        byte[] data = image.GetData();
        int pixels = data.Length / 3;
        _flickerSum ??= new float[pixels];
        var luma = new float[pixels];
        for (int p = 0; p < pixels; p++)
            luma[p] = 0.2126f * data[p * 3] + 0.7152f * data[p * 3 + 1] + 0.0722f * data[p * 3 + 2];
        if (_flickerPrev != null)
            for (int p = 0; p < pixels; p++) _flickerSum[p] += MathF.Abs(luma[p] - _flickerPrev[p]);
        (_flickerPrev, _flickerLast) = (luma, image);
        if (++_flickerTaken <= _flickerFrames) return;
        ReportFlicker(image.GetWidth(), image.GetHeight());
        _flickerPath = null;
        GetTree().Quit();
    }

    void ReportFlicker(int width, int height)
    {
        int pixels = width * height;
        var mean = new float[pixels];
        for (int p = 0; p < pixels; p++) mean[p] = _flickerSum[p] / _flickerFrames;
        static (double mean, float p99) Stats(float[] values, int count)
        {
            var part = values[..count];
            double sum = 0;
            foreach (float v in part) sum += v;
            Array.Sort(part);
            return (sum / count, part[(int)(count * 0.99)]);
        }
        var all = Stats(mean, pixels);
        var top = Stats(mean, pixels / 2);
        GD.Print($"[Flicker] frame mean {all.mean:F2}, p99 {all.p99:F1}; top half mean {top.mean:F2}, " +
                 $"p99 {top.p99:F1} (levels of 255 per frame, {_flickerFrames} frames)");
        byte[] data = _flickerLast.GetData();
        for (int p = 0; p < pixels; p++)
        {
            float heat = Math.Clamp(mean[p] / 8f, 0f, 1f);
            for (int c = 0; c < 3; c++) data[p * 3 + c] = (byte)(data[p * 3 + c] * 0.35f * (1f - heat));
            data[p * 3] = (byte)Math.Max(data[p * 3], heat * 255f);
        }
        Image.CreateFromData(width, height, false, Image.Format.Rgb8, data).SavePng(_flickerPath);
    }
}
