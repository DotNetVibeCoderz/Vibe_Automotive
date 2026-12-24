using Automotive.Net.Visualization;
using ThreeNet;

namespace Automotive.Net.Adapters.Three;

/// <summary>Renders a scene to an image without a window. Needs a GPU or a software Vulkan/D3D12 driver.</summary>
public static class SceneImage
{
    /// <returns>RGBA pixels, row by row from the top.</returns>
    public static byte[] Render(SceneModel model, int width, int height, double time = 0, uint background = 0xDCE3E1)
    {
        ThreeNetRuntime.Initialize(LogLevel.Error);
        var binding = new ThreeSceneBinding(model, background);
        using var scene = binding.Scene;
        binding.Update(time);
        binding.PlaceCamera(model.Camera.YawDegrees, model.Camera.PitchDegrees, model.Camera.Distance);
        using var renderer = Renderer.CreateOffscreen(RendererOptions.Default with { Width = width, Height = height, MsaaSamples = 4 });
        renderer.Render(scene, binding.Camera);
        return renderer.ReadPixels();
    }
}
