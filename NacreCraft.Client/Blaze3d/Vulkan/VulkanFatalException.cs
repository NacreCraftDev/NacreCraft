using Silk.NET.Vulkan;

namespace NacreCraft.Client.Blaze3d.Vulkan;

//VulkanFatalException an unrecoverable Vulkan failure such as device loss or host/device memory exhaustion
//Frame rendering must stop and the client must tear its GPU resources down; retrying a frame after this only leaks
//more command buffers and fences until the host runs out of memory
public sealed class VulkanFatalException : Exception
{
    public VulkanFatalException(string message, Result result, Exception? inner = null)
        : base($"{message}: {result}", inner)
    {
        Result = result;
    }

    public Result Result { get; }

    //IsFatal whether a result code means the device can no longer be used
    public static bool IsFatal(Result result)
        => result is Result.ErrorDeviceLost or Result.ErrorOutOfDeviceMemory or Result.ErrorOutOfHostMemory;

    //ThrowIfFatal raises the fatal exception for a failed result; other codes fall through to the caller
    public static void ThrowIfFatal(string operation, Result result)
    {
        if (!IsFatal(result)) return;
        throw new VulkanFatalException(operation, result);
    }
}
