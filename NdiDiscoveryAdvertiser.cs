using System;

namespace GpioPanel;

/// <summary>
/// Registers local NDI sender/receiver instances with the NDI Discovery Server
/// (monitor + connection control). Does not discover remote devices.
/// </summary>
internal sealed class NdiDiscoveryAdvertiser : IDisposable
{
    private readonly object _sync = new();
    private IntPtr _urlPtr;
    private IntPtr _sendAdvertiser;
    private IntPtr _recvAdvertiser;

    public NdiDiscoveryAdvertiser(string? discoveryServerUrl)
    {
        string? url = string.IsNullOrWhiteSpace(discoveryServerUrl) ? null : discoveryServerUrl.Trim();
        _urlPtr = NDIlib.StringToUtf8(url);
    }

    public bool RegisterSender(IntPtr sendInstance)
    {
        if (sendInstance == IntPtr.Zero)
            return false;

        lock (_sync)
        {
            EnsureSendAdvertiser();
            if (_sendAdvertiser == IntPtr.Zero)
                return false;

            return NDIlib.NDIlib_send_advertiser_add_sender(_sendAdvertiser, sendInstance, true);
        }
    }

    public void UnregisterSender(IntPtr sendInstance)
    {
        if (sendInstance == IntPtr.Zero)
            return;

        lock (_sync)
        {
            if (_sendAdvertiser != IntPtr.Zero)
                NDIlib.NDIlib_send_advertiser_del_sender(_sendAdvertiser, sendInstance);
        }
    }

    public bool RegisterReceiver(IntPtr recvInstance, string inputGroupName = "GPIO Panel")
    {
        if (recvInstance == IntPtr.Zero)
            return false;

        lock (_sync)
        {
            EnsureRecvAdvertiser();
            if (_recvAdvertiser == IntPtr.Zero)
                return false;

            IntPtr groupPtr = NDIlib.StringToUtf8(inputGroupName);
            try
            {
                return NDIlib.NDIlib_recv_advertiser_add_receiver(
                    _recvAdvertiser, recvInstance, allow_controlling: true, allow_monitoring: true, groupPtr);
            }
            finally
            {
                NDIlib.FreeUtf8(groupPtr);
            }
        }
    }

    public void UnregisterReceiver(IntPtr recvInstance)
    {
        if (recvInstance == IntPtr.Zero)
            return;

        lock (_sync)
        {
            if (_recvAdvertiser != IntPtr.Zero)
                NDIlib.NDIlib_recv_advertiser_del_receiver(_recvAdvertiser, recvInstance);
        }
    }

    public bool SendAdvertiserActive
    {
        get { lock (_sync) return _sendAdvertiser != IntPtr.Zero; }
    }

    public bool RecvAdvertiserActive
    {
        get { lock (_sync) return _recvAdvertiser != IntPtr.Zero; }
    }

    /// <summary>
    /// False when the installed NDI runtime predates the advertiser API (entry points missing).
    /// </summary>
    public bool IsSupported { get; private set; } = true;

    private void EnsureSendAdvertiser()
    {
        if (_sendAdvertiser != IntPtr.Zero || !IsSupported)
            return;

        try
        {
            var create = new NDIlib.NDIlib_send_advertiser_create_t { p_url_address = _urlPtr };
            _sendAdvertiser = NDIlib.NDIlib_send_advertiser_create(ref create);
        }
        catch (EntryPointNotFoundException)
        {
            IsSupported = false;
        }
    }

    private void EnsureRecvAdvertiser()
    {
        if (_recvAdvertiser != IntPtr.Zero || !IsSupported)
            return;

        try
        {
            var create = new NDIlib.NDIlib_recv_advertiser_create_t { p_url_address = _urlPtr };
            _recvAdvertiser = NDIlib.NDIlib_recv_advertiser_create(ref create);
        }
        catch (EntryPointNotFoundException)
        {
            IsSupported = false;
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_sendAdvertiser != IntPtr.Zero)
            {
                NDIlib.NDIlib_send_advertiser_destroy(_sendAdvertiser);
                _sendAdvertiser = IntPtr.Zero;
            }

            if (_recvAdvertiser != IntPtr.Zero)
            {
                NDIlib.NDIlib_recv_advertiser_destroy(_recvAdvertiser);
                _recvAdvertiser = IntPtr.Zero;
            }

            NDIlib.FreeUtf8(_urlPtr);
            _urlPtr = IntPtr.Zero;
        }
    }
}
