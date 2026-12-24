using Automotive.Net.Telematics;
using MediaPipeNet.Imaging;
using MediaPipeNet.Tasks.Vision;

namespace Automotive.Net.Adapters.MediaPipe;

/// <summary>Measures eye closure in camera frames with the MediaPipe face model. Frames are processed locally and not stored.</summary>
/// <remarks>The first use downloads the face model when it is not in the model cache.</remarks>
public sealed class FaceEyeTracker : IEyeTracker, IDisposable
{
    private readonly FaceLandmarker _model = FaceLandmarker.Create(new() { OutputFaceBlendshapes = true });

    public EyeSample Read(ReadOnlySpan<byte> rgb, int width, int height, DateTimeOffset time)
    {
        using var image = MPImage.FromPixelData(rgb, width, height, PixelFormat.Rgb24);
        return Read(image, time);
    }

    public EyeSample Read(MPImage image, DateTimeOffset time)
    {
        if (_model.Detect(image).Faces is not [var face, ..]) return new(time, 0, FaceVisible: false);
        // Both eyes: a wink or one covered eye is not sleep.
        return new(time, Math.Min(face.GetBlendshape("eyeBlinkLeft"), face.GetBlendshape("eyeBlinkRight")));
    }

    public void Dispose() => _model.Dispose();
}
