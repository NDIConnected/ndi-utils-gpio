using System;
using System.Runtime.InteropServices;
using System.Text;

namespace GpioPanel;

internal static class NDIlib
{
    private const string NDI_DLL = "Processing.NDI.Lib.x64.dll";

    internal const long NDIlib_send_timecode_synthesize = long.MaxValue;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    internal struct NDIlib_send_create_t
    {
        public IntPtr p_ndi_name;
        public IntPtr p_groups;
        [MarshalAs(UnmanagedType.I1)]
        public bool clock_video;
        [MarshalAs(UnmanagedType.I1)]
        public bool clock_audio;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NDIlib_metadata_frame_t
    {
        public int length;
        public long timecode;
        public IntPtr p_data;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    internal struct NDIlib_source_t
    {
        public IntPtr p_ndi_name;
        public IntPtr p_url_address;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NDIlib_find_create_t
    {
        [MarshalAs(UnmanagedType.I1)]
        public bool show_local_sources;
        public IntPtr p_groups;
        public IntPtr p_extra_ips;
    }

    internal enum NDIlib_recv_bandwidth_e
    {
        NDIlib_recv_bandwidth_metadata_only = -10,
        NDIlib_recv_bandwidth_audio_only = 10,
        NDIlib_recv_bandwidth_lowest = 0,
        NDIlib_recv_bandwidth_highest = 100
    }

    internal enum NDIlib_recv_color_format_e
    {
        NDIlib_recv_color_format_BGRX_BGRA = 0,
        NDIlib_recv_color_format_UYVY_BGRA = 1,
        NDIlib_recv_color_format_RGBX_RGBA = 2,
        NDIlib_recv_color_format_UYVY_RGBA = 3,
        NDIlib_recv_color_format_fastest = 100,
        NDIlib_recv_color_format_best = 101
    }

    internal enum NDIlib_frame_type_e
    {
        NDIlib_frame_type_none = 0,
        NDIlib_frame_type_video = 1,
        NDIlib_frame_type_audio = 2,
        NDIlib_frame_type_metadata = 3,
        NDIlib_frame_type_error = 4,
        NDIlib_frame_type_status_change = 100,
        NDIlib_frame_type_source_change = 101
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NDIlib_recv_create_v3_t
    {
        public NDIlib_source_t source_to_connect_to;
        public NDIlib_recv_color_format_e color_format;
        public NDIlib_recv_bandwidth_e bandwidth;
        [MarshalAs(UnmanagedType.I1)]
        public bool allow_video_fields;
        public IntPtr p_ndi_recv_name;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    internal struct NDIlib_send_advertiser_create_t
    {
        public IntPtr p_url_address;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    internal struct NDIlib_recv_advertiser_create_t
    {
        public IntPtr p_url_address;
    }

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static extern bool NDIlib_initialize();

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void NDIlib_destroy();

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr NDIlib_send_create(ref NDIlib_send_create_t createSettings);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void NDIlib_send_destroy(IntPtr p_instance);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void NDIlib_send_send_metadata(IntPtr p_instance, ref NDIlib_metadata_frame_t metadata);

    // Find API
    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr NDIlib_find_create_v2(ref NDIlib_find_create_t createSettings);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void NDIlib_find_destroy(IntPtr p_instance);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr NDIlib_find_get_current_sources(IntPtr p_instance, ref uint no_sources);

    // Receive API
    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr NDIlib_recv_create_v3(ref NDIlib_recv_create_v3_t createSettings);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void NDIlib_recv_destroy(IntPtr p_instance);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern NDIlib_frame_type_e NDIlib_recv_capture_v3(
        IntPtr p_instance,
        IntPtr p_video_data,
        IntPtr p_audio_data,
        ref NDIlib_metadata_frame_t p_metadata,
        uint timeout_in_ms);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void NDIlib_recv_free_metadata(IntPtr p_instance, ref NDIlib_metadata_frame_t p_metadata);

    // Send-side capture of metadata coming from receivers.
    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern NDIlib_frame_type_e NDIlib_send_capture(
        IntPtr p_instance,
        ref NDIlib_metadata_frame_t p_metadata,
        uint timeout_in_ms);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void NDIlib_send_free_metadata(IntPtr p_instance, ref NDIlib_metadata_frame_t p_metadata);

    // Receiver sending metadata upstream to the connected sender.
    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static extern bool NDIlib_recv_send_metadata(
        IntPtr p_instance,
        ref NDIlib_metadata_frame_t p_metadata);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static extern bool NDIlib_recv_get_source_name(IntPtr p_instance, out IntPtr p_source_name);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void NDIlib_recv_free_string(IntPtr p_instance, IntPtr p_string);

    // Discovery Server advertisers (local sender/receiver registration only)
    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr NDIlib_send_advertiser_create(ref NDIlib_send_advertiser_create_t createSettings);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr NDIlib_send_advertiser_create(IntPtr createSettings);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void NDIlib_send_advertiser_destroy(IntPtr p_instance);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static extern bool NDIlib_send_advertiser_add_sender(IntPtr p_instance, IntPtr p_sender, [MarshalAs(UnmanagedType.I1)] bool allow_monitoring);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static extern bool NDIlib_send_advertiser_del_sender(IntPtr p_instance, IntPtr p_sender);

    // Recv advertiser
    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr NDIlib_recv_advertiser_create(ref NDIlib_recv_advertiser_create_t createSettings);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr NDIlib_recv_advertiser_create(IntPtr createSettings);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void NDIlib_recv_advertiser_destroy(IntPtr p_instance);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static extern bool NDIlib_recv_advertiser_add_receiver(
        IntPtr p_instance,
        IntPtr p_receiver,
        [MarshalAs(UnmanagedType.I1)] bool allow_controlling,
        [MarshalAs(UnmanagedType.I1)] bool allow_monitoring,
        IntPtr p_input_group_name);

    [DllImport(NDI_DLL, CallingConvention = CallingConvention.Cdecl)]
    [return: MarshalAs(UnmanagedType.I1)]
    internal static extern bool NDIlib_recv_advertiser_del_receiver(IntPtr p_instance, IntPtr p_receiver);

    internal static string PtrToUtf8(IntPtr ptr) =>
        ptr == IntPtr.Zero ? string.Empty : Marshal.PtrToStringUTF8(ptr) ?? string.Empty;

    internal static IntPtr StringToUtf8(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return IntPtr.Zero;

        var bytes = Encoding.UTF8.GetBytes(text + "\0");
        var ptr = Marshal.AllocHGlobal(bytes.Length);
        Marshal.Copy(bytes, 0, ptr, bytes.Length);
        return ptr;
    }

    internal static void FreeUtf8(IntPtr ptr)
    {
        if (ptr != IntPtr.Zero)
            Marshal.FreeHGlobal(ptr);
    }

    internal static string Utf8ToString(IntPtr ptr, int length)
    {
        if (ptr == IntPtr.Zero)
            return string.Empty;

        if (length <= 0)
            return Marshal.PtrToStringUTF8(ptr) ?? string.Empty;

        var copyLength = length;
        var buffer = new byte[copyLength];
        Marshal.Copy(ptr, buffer, 0, copyLength);

        // Some NDI implementations include the trailing null in length; strip it if present.
        if (copyLength > 0 && buffer[copyLength - 1] == 0)
            copyLength--;

        return copyLength > 0
            ? Encoding.UTF8.GetString(buffer, 0, copyLength)
            : string.Empty;
    }
}
