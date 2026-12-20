using NacreCraft.Client.Blaze3d.Textures;

namespace NacreCraft.Client.Blaze3d.Systems;

//GpuSurfaceBackend raw swapchain operations, aligns with vanilla GpuSurfaceBackend
public interface GpuSurfaceBackend : IDisposable
{
    void Configure(GpuSurface.Configuration configuration);

    bool IsSuboptimal { get; }

    void AcquireNextTexture();

    void BlitFromTexture(CommandEncoderBackend commandEncoder, GpuTextureView textureView);

    void Present();

    //Abandon drops an acquired image without presenting it, used when a lost device is being torn down
    void Abandon();

    IReadOnlyCollection<GpuSurface.PresentMode> SupportedPresentModes();
}
