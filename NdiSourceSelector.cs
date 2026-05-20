using System;
using System.Runtime.InteropServices;

namespace GpioPanel;

internal static class NdiSourceSelector
{
    public static string[] GetSourceNames()
    {
        var create = new NDIlib.NDIlib_find_create_t
        {
            show_local_sources = true,
            p_groups = IntPtr.Zero,
            p_extra_ips = IntPtr.Zero
        };

        IntPtr finder = NDIlib.NDIlib_find_create_v2(ref create);
        if (finder == IntPtr.Zero)
            return Array.Empty<string>();

        try
        {
            string[] result = Array.Empty<string>();
            var timeoutAt = DateTime.UtcNow.AddSeconds(2);

            while (DateTime.UtcNow < timeoutAt)
            {
                uint count = 0;
                IntPtr pSources = NDIlib.NDIlib_find_get_current_sources(finder, ref count);
                if (count > 0 && pSources != IntPtr.Zero)
                {
                    int structSize = Marshal.SizeOf<NDIlib.NDIlib_source_t>();
                    var names = new string[count];
                    for (int i = 0; i < count; i++)
                    {
                        var srcPtr = pSources + i * structSize;
                        var src = Marshal.PtrToStructure<NDIlib.NDIlib_source_t>(srcPtr);
                        names[i] = Marshal.PtrToStringAnsi(src.p_ndi_name) ?? string.Empty;
                    }

                    result = names;
                    break;
                }

                System.Threading.Thread.Sleep(200);
            }

            return result;
        }
        finally
        {
            NDIlib.NDIlib_find_destroy(finder);
        }
    }

    public static NdiMetadataReceiver? CreateReceiverForSourceName(string nameContains)
    {
        var create = new NDIlib.NDIlib_find_create_t
        {
            show_local_sources = true,
            p_groups = IntPtr.Zero,
            p_extra_ips = IntPtr.Zero
        };

        IntPtr finder = NDIlib.NDIlib_find_create_v2(ref create);
        if (finder == IntPtr.Zero)
            return null;

        try
        {
            var timeoutAt = DateTime.UtcNow.AddSeconds(5);
            while (DateTime.UtcNow < timeoutAt)
            {
                uint count = 0;
                IntPtr pSources = NDIlib.NDIlib_find_get_current_sources(finder, ref count);
                if (count > 0 && pSources != IntPtr.Zero)
                {
                    int structSize = Marshal.SizeOf<NDIlib.NDIlib_source_t>();
                    for (int i = 0; i < count; i++)
                    {
                        var srcPtr = pSources + i * structSize;
                        var src = Marshal.PtrToStructure<NDIlib.NDIlib_source_t>(srcPtr);

                        string name = Marshal.PtrToStringAnsi(src.p_ndi_name) ?? string.Empty;
                        if (name.Contains(nameContains, StringComparison.OrdinalIgnoreCase))
                        {
                            return new NdiMetadataReceiver(src);
                        }
                    }
                }

                System.Threading.Thread.Sleep(200);
            }

            return null;
        }
        finally
        {
            NDIlib.NDIlib_find_destroy(finder);
        }
    }
}

