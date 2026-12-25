using System.Runtime.InteropServices;

namespace TranscribeDotNet.Native;

internal sealed unsafe class NativeStrings : IDisposable
{
    private readonly List<IntPtr> _ptrs = new();
    private GCHandle _arrayHandle;

    public sbyte* AddString(string? value)
    {
        if (value is null) return null;
        var ptr = Interop.StringToUtf8(value);
        _ptrs.Add(ptr);
        return (sbyte*)ptr;
    }

    public sbyte** AddStringArray(IReadOnlyList<string>? values, out int count)
    {
        if (values is null || values.Count == 0)
        {
            count = 0;
            return null;
        }

        var arr = new IntPtr[values.Count];
        for (var i = 0; i < values.Count; i++)
        {
            if (values[i] is null)
                throw new ArgumentException($"Value at index {i} is null.", nameof(values));
            arr[i] = Interop.StringToUtf8(values[i]);
            _ptrs.Add(arr[i]);
        }

        _arrayHandle = GCHandle.Alloc(arr, GCHandleType.Pinned);
        count = arr.Length;
        return (sbyte**)_arrayHandle.AddrOfPinnedObject();
    }

    public void Dispose()
    {
        if (_arrayHandle.IsAllocated)
            _arrayHandle.Free();
        foreach (var ptr in _ptrs)
            Interop.FreeUtf8(ptr);
        _ptrs.Clear();
    }
}
