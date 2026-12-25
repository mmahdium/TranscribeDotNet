using System.Runtime.CompilerServices;

namespace TranscribeDotNet.Native;

internal static class NativeBootstrap
{
    [ModuleInitializer]
    internal static void Init()
    {
        NativeLibraryLoader.Register();
    }
}
