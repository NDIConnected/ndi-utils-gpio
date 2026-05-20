using System;

namespace GpioPanel;

internal sealed class NdiMetadataReceiver : IDisposable
{
    private IntPtr _recvInstance;

    public NdiMetadataReceiver(NDIlib.NDIlib_source_t source)
    {
        var namePtr = NDIlib.StringToUtf8("NDI GPIO Panel Receiver");
        var create = new NDIlib.NDIlib_recv_create_v3_t
        {
            source_to_connect_to = source,
            color_format = NDIlib.NDIlib_recv_color_format_e.NDIlib_recv_color_format_UYVY_BGRA,
            bandwidth = NDIlib.NDIlib_recv_bandwidth_e.NDIlib_recv_bandwidth_metadata_only,
            allow_video_fields = false,
            p_ndi_name = namePtr
        };

        _recvInstance = NDIlib.NDIlib_recv_create_v3(ref create);
        NDIlib.FreeUtf8(namePtr);

        if (_recvInstance == IntPtr.Zero)
            throw new InvalidOperationException("Failed to create NDI receiver instance.");
    }

    public void SendMetadata(string xml)
    {
        if (_recvInstance == IntPtr.Zero)
            throw new InvalidOperationException("Receiver is not initialized.");

        var dataPtr = NDIlib.StringToUtf8(xml);
        try
        {
            var frame = new NDIlib.NDIlib_metadata_frame_t
            {
                length = 0,
                timecode = NDIlib.NDIlib_send_timecode_synthesize,
                p_data = dataPtr
            };

            var ok = NDIlib.NDIlib_recv_send_metadata(_recvInstance, ref frame);
            // No direct logging here; caller can log if needed.
        }
        finally
        {
            NDIlib.FreeUtf8(dataPtr);
        }
    }

    public string? CaptureMetadata(uint timeoutMs)
    {
        if (_recvInstance == IntPtr.Zero)
            return null;

        var metadata = new NDIlib.NDIlib_metadata_frame_t();
        var frameType = NDIlib.NDIlib_recv_capture_v3(_recvInstance, IntPtr.Zero, IntPtr.Zero, ref metadata, timeoutMs);

        if (frameType == NDIlib.NDIlib_frame_type_e.NDIlib_frame_type_metadata)
        {
            try
            {
                return NDIlib.Utf8ToString(metadata.p_data, metadata.length);
            }
            finally
            {
                NDIlib.NDIlib_recv_free_metadata(_recvInstance, ref metadata);
            }
        }

        if (frameType == NDIlib.NDIlib_frame_type_e.NDIlib_frame_type_error)
            throw new InvalidOperationException("NDI receiver connection error.");

        return null;
    }

    public void Dispose()
    {
        if (_recvInstance != IntPtr.Zero)
        {
            NDIlib.NDIlib_recv_destroy(_recvInstance);
            _recvInstance = IntPtr.Zero;
        }
    }
}
