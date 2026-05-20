using System;

namespace GpioPanel;

internal sealed class NdiMetadataReceiver : IDisposable
{
    private IntPtr _recvInstance;

    public IntPtr Instance => _recvInstance;

    public event Action<string>? StatusMessage;

    public NdiMetadataReceiver(NDIlib.NDIlib_source_t source)
    {
        var namePtr = NDIlib.StringToUtf8("NDI GPIO Panel Receiver");
        var create = new NDIlib.NDIlib_recv_create_v3_t
        {
            source_to_connect_to = source,
            color_format = NDIlib.NDIlib_recv_color_format_e.NDIlib_recv_color_format_UYVY_BGRA,
            bandwidth = NDIlib.NDIlib_recv_bandwidth_e.NDIlib_recv_bandwidth_metadata_only,
            allow_video_fields = false,
            p_ndi_recv_name = namePtr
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

            NDIlib.NDIlib_recv_send_metadata(_recvInstance, ref frame);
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

        switch (frameType)
        {
            case NDIlib.NDIlib_frame_type_e.NDIlib_frame_type_metadata:
                try
                {
                    return NDIlib.Utf8ToString(metadata.p_data, metadata.length);
                }
                finally
                {
                    NDIlib.NDIlib_recv_free_metadata(_recvInstance, ref metadata);
                }

            case NDIlib.NDIlib_frame_type_e.NDIlib_frame_type_status_change:
                StatusMessage?.Invoke("Receiver status changed.");
                return null;

            case NDIlib.NDIlib_frame_type_e.NDIlib_frame_type_source_change:
                ReportConnectedSource();
                return null;

            case NDIlib.NDIlib_frame_type_e.NDIlib_frame_type_error:
                throw new InvalidOperationException("NDI receiver connection error.");

            default:
                return null;
        }
    }

    private void ReportConnectedSource()
    {
        if (_recvInstance == IntPtr.Zero)
            return;

        if (!NDIlib.NDIlib_recv_get_source_name(_recvInstance, out IntPtr sourceNamePtr))
            return;

        try
        {
            string name = NDIlib.PtrToUtf8(sourceNamePtr);
            StatusMessage?.Invoke(string.IsNullOrEmpty(name)
                ? "Receiver disconnected from source."
                : $"Receiver source: \"{name}\".");
        }
        finally
        {
            if (sourceNamePtr != IntPtr.Zero)
                NDIlib.NDIlib_recv_free_string(_recvInstance, sourceNamePtr);
        }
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
