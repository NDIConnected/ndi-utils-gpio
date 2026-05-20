using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;

namespace GpioPanel;

public partial class MainWindow : Window
{
    private IntPtr _ndiSendInstance = IntPtr.Zero;
    private NdiDiscoveryAdvertiser? _discoveryAdvertiser;
    private NdiMetadataReceiver? _receiver;
    private CancellationTokenSource? _receiverCts;
    private Task? _receiverTask;
    private CancellationTokenSource? _senderCts;
    private Task? _senderTask;

    private readonly bool[] _channelStates = new bool[8]; // local toggle state
    private readonly bool[] _ledStates = new bool[8];     // remote LED state
    private readonly StringBuilder _logBuilder = new();

    private const string DeviceId = "gpio_panel_1";

    public MainWindow()
    {
        InitializeComponent();
        UpdateConnectionUi();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (!NDIlib.NDIlib_initialize())
        {
            MessageBox.Show(
                "Failed to initialize NDI library.\nPlease ensure NDI runtime is installed.",
                "NDI Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            StartSenderButton.IsEnabled = false;
            RefreshSourcesButton.IsEnabled = false;
            ConnectReceiverButton.IsEnabled = false;
            return;
        }

        string? discoveryUrl = DiscoveryServerUrlTextBox.Text.Trim();
        if (string.IsNullOrEmpty(discoveryUrl))
            discoveryUrl = null;

        _discoveryAdvertiser = new NdiDiscoveryAdvertiser(discoveryUrl);
        DiscoveryServerUrlTextBox.IsEnabled = false;

        SenderStatusTextBlock.Text = "NDI ready. Enter a name and click Start Sender.";
        UpdateConnectionUi();
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        try
        {
            StopReceiver();
            StopSender();
        }
        finally
        {
            _discoveryAdvertiser?.Dispose();
            _discoveryAdvertiser = null;
            NDIlib.NDIlib_destroy();
        }
    }

    private void StartSenderButton_Click(object sender, RoutedEventArgs e)
    {
        if (_ndiSendInstance == IntPtr.Zero)
        {
            StartSender();
        }
        else
        {
            StopSender();
        }
    }

    private void StartSender()
    {
        string name = SenderNameTextBox.Text.Trim();
        if (string.IsNullOrEmpty(name))
            name = "NDI GPIO Panel";

        var namePtr = NDIlib.StringToUtf8(name);
        var create = new NDIlib.NDIlib_send_create_t
        {
            p_ndi_name = namePtr,
            p_groups = IntPtr.Zero,
            clock_audio = false,
            clock_video = false
        };

        _ndiSendInstance = NDIlib.NDIlib_send_create(ref create);
        NDIlib.FreeUtf8(namePtr);

        if (_ndiSendInstance == IntPtr.Zero)
        {
            MessageBox.Show("Failed to create NDI sender instance.", "NDI Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
            SetStartButtonActiveState(false);
            return;
        }

        StartSenderButton.Content = "Stop Sender";
        SenderStatusTextBlock.Text = $"Source live on the network: \"{name}\". Remote clients can connect to you.";
        SenderNameTextBox.IsEnabled = false;
        SetStartButtonActiveState(true);
        UpdateConnectionUi();

        if (_discoveryAdvertiser?.RegisterSender(_ndiSendInstance) == true)
            AppendLog("Sender registered on Discovery Server (monitor).");
        else if (_discoveryAdvertiser != null)
            AppendLog("Discovery Server: sender not registered (is the NDI Discovery Server running?).");

        // Start metadata capture loop for messages coming from receivers.
        _senderCts = new CancellationTokenSource();
        _senderTask = Task.Run(() => SenderLoopAsync(_senderCts.Token));
    }

    private void StopSender()
    {
        _senderCts?.Cancel();
        try
        {
            _senderTask?.Wait(500);
        }
        catch
        {
            // ignore
        }

        _senderCts?.Dispose();
        _senderCts = null;
        _senderTask = null;

        if (_ndiSendInstance != IntPtr.Zero)
        {
            _discoveryAdvertiser?.UnregisterSender(_ndiSendInstance);
            NDIlib.NDIlib_send_destroy(_ndiSendInstance);
            _ndiSendInstance = IntPtr.Zero;
        }

        StartSenderButton.Content = "Start Sender";
        SenderStatusTextBlock.Text = "Source not published.";
        SenderNameTextBox.IsEnabled = true;
        SetStartButtonActiveState(false);
        UpdateConnectionUi();
    }

    private async void RefreshSourcesButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshSourcesButton.IsEnabled = false;
        try
        {
            var names = await Task.Run(NdiSourceSelector.GetSourceNames);
            SourcesComboBox.ItemsSource = names;
            if (names.Length > 0)
            {
                SourcesComboBox.SelectedIndex = 0;
                ReceiverStatusTextBlock.Text = $"Found {names.Length} source(s). Select one and click Connect.";
            }
            else
            {
                ReceiverStatusTextBlock.Text = "No NDI sources found on the network.";
            }
        }
        finally
        {
            RefreshSourcesButton.IsEnabled = true;
        }
    }

    private async void ConnectReceiverButton_Click(object sender, RoutedEventArgs e)
    {
        if (_receiver == null)
        {
            string? sourceName = SourcesComboBox.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(sourceName))
            {
                MessageBox.Show("Please select an NDI source.", "NDI",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            ConnectReceiverButton.IsEnabled = false;
            try
            {
                var receiver = await Task.Run(() =>
                    NdiSourceSelector.CreateReceiverForSourceName(sourceName!));

                if (receiver == null)
                {
                    MessageBox.Show(
                        $"Could not create NDI receiver for source \"{sourceName}\".",
                        "NDI", MessageBoxButton.OK, MessageBoxImage.Error);
                    SetConnectButtonActiveState(false);
                    return;
                }

                _receiver = receiver;
                _receiver.StatusMessage += OnReceiverStatusMessage;
                if (_discoveryAdvertiser?.RegisterReceiver(_receiver.Instance) == true)
                    AppendLog("Receiver registered on Discovery Server (control + monitor).");
                else if (_discoveryAdvertiser != null)
                    AppendLog("Discovery Server: receiver not registered (is the NDI Discovery Server running?).");
                _receiverCts = new CancellationTokenSource();
                _receiverTask = Task.Run(() => ReceiverLoopAsync(_receiverCts.Token));

                ConnectReceiverButton.Content = "Disconnect";
                ReceiverStatusTextBlock.Text = $"Connected to \"{sourceName}\". LEDs show remote state; Fire sends upstream when Sender is off.";
                SetConnectButtonActiveState(true);
                UpdateConnectionUi();
            }
            finally
            {
                ConnectReceiverButton.IsEnabled = true;
            }
        }
        else
        {
            ConnectReceiverButton.IsEnabled = false;
            try
            {
                StopReceiver();
            }
            finally
            {
                ConnectReceiverButton.IsEnabled = true;
            }
        }
    }

    private void StopReceiver()
    {
        _receiverCts?.Cancel();
        try
        {
            _receiverTask?.Wait(500);
        }
        catch
        {
            // ignore
        }

        _receiverCts?.Dispose();
        _receiverCts = null;
        _receiverTask = null;

        if (_receiver != null)
        {
            _discoveryAdvertiser?.UnregisterReceiver(_receiver.Instance);
            _receiver.StatusMessage -= OnReceiverStatusMessage;
            _receiver.Dispose();
            _receiver = null;
        }

        ConnectReceiverButton.Content = "Connect";
        ReceiverStatusTextBlock.Text = "Not connected. Refresh the list and choose a source.";
        SetConnectButtonActiveState(false);
        UpdateConnectionUi();
    }

    private async Task ReceiverLoopAsync(CancellationToken cancellationToken)
    {
        if (_receiver == null)
            return;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                string? xml = _receiver.CaptureMetadata(1000);
                if (xml == null)
                    continue;

                var updates = GpioMetadataParser.ParseGpioStates(xml, msg => AppendLog($"RX receiver parse: {msg}"));
                if (updates.Count == 0)
                {
                    AppendLog("RX receiver: parsed 0 GPIO updates.");
                    continue;
                }

                ApplyGpioUpdates(updates);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                AppendLog($"Receiver error: {ex.Message}");
                await Task.Delay(500, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task SenderLoopAsync(CancellationToken cancellationToken)
    {
        if (_ndiSendInstance == IntPtr.Zero)
            return;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var metadata = new NDIlib.NDIlib_metadata_frame_t();
                var frameType = NDIlib.NDIlib_send_capture(_ndiSendInstance, ref metadata, 1000);

                if (frameType == NDIlib.NDIlib_frame_type_e.NDIlib_frame_type_metadata)
                {
                    try
                    {
                        string xml = NDIlib.Utf8ToString(metadata.p_data, metadata.length);
                        AppendLog($"RX on sender: {xml}");

                        var updates = GpioMetadataParser.ParseGpioStates(xml, msg => AppendLog($"RX sender parse: {msg}"));
                        if (updates.Count == 0)
                        {
                            AppendLog("RX sender: parsed 0 GPIO updates.");
                            continue;
                        }

                        ApplyGpioUpdates(updates);
                    }
                    finally
                    {
                        NDIlib.NDIlib_send_free_metadata(_ndiSendInstance, ref metadata);
                    }
                }
                else if (frameType == NDIlib.NDIlib_frame_type_e.NDIlib_frame_type_error)
                {
                    AppendLog("Sender metadata capture error (frame_type=error).");
                    await Task.Delay(500, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                AppendLog($"Sender loop error: {ex.Message}");
                await Task.Delay(500, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private void ChannelButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn)
            return;

        int idx = ButtonIndexFromName(btn.Name);
        if (idx < 0)
            return;

        bool toggleMode = GetToggleMode(idx);
        if (!toggleMode)
            return; // momentary handled in mouse events

        _channelStates[idx] = !_channelStates[idx];
        UpdateButtonVisual(idx);
        SendGpioCommand(idx, _channelStates[idx]);
    }

    private void ChannelButton_PreviewMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is not Button btn)
            return;

        int idx = ButtonIndexFromName(btn.Name);
        if (idx < 0)
            return;

        bool toggleMode = GetToggleMode(idx);
        if (toggleMode)
            return;

        _channelStates[idx] = true;
        UpdateButtonVisual(idx);
        SendGpioCommand(idx, true);
    }

    private void ChannelButton_PreviewMouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is not Button btn)
            return;

        int idx = ButtonIndexFromName(btn.Name);
        if (idx < 0)
            return;

        bool toggleMode = GetToggleMode(idx);
        if (toggleMode)
            return;

        _channelStates[idx] = false;
        UpdateButtonVisual(idx);
        SendGpioCommand(idx, false);
    }

    private bool GetToggleMode(int idx) =>
        idx switch
        {
            0 => ToggleMode1.IsChecked == true,
            1 => ToggleMode2.IsChecked == true,
            2 => ToggleMode3.IsChecked == true,
            3 => ToggleMode4.IsChecked == true,
            4 => ToggleMode5.IsChecked == true,
            5 => ToggleMode6.IsChecked == true,
            6 => ToggleMode7.IsChecked == true,
            7 => ToggleMode8.IsChecked == true,
            _ => false
        };

    private int ButtonIndexFromName(string name)
    {
        if (!name.StartsWith("Button", StringComparison.OrdinalIgnoreCase))
            return -1;

        if (int.TryParse(name["Button".Length..], out int idx) && idx is >= 1 and <= 8)
            return idx - 1;

        return -1;
    }

    private int ChannelIndexFromId(string id)
    {
        string normalized = id.Trim();
        if (normalized.StartsWith("GPO_", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(normalized["GPO_".Length..], out int idx1) && idx1 is >= 1 and <= 8)
            return idx1 - 1;

        if (normalized.StartsWith("button_", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(normalized["button_".Length..], out int idx2) && idx2 is >= 1 and <= 8)
            return idx2 - 1;

        return -1;
    }

    private void SendGpioCommand(int channelIndex, bool stateOn)
    {
        string id = $"GPO_{channelIndex + 1}";
        string state = stateOn ? "on" : "off";
        int value = stateOn ? 1 : 0;

        string xml = GpioMetadataBuilder.BuildSingleChannel(DeviceId, id, state, value);

        if (_ndiSendInstance != IntPtr.Zero)
        {
            var dataPtr = NDIlib.StringToUtf8(xml);

            var frame = new NDIlib.NDIlib_metadata_frame_t
            {
                length = 0,
                timecode = NDIlib.NDIlib_send_timecode_synthesize,
                p_data = dataPtr
            };

            NDIlib.NDIlib_send_send_metadata(_ndiSendInstance, ref frame);
            NDIlib.FreeUtf8(dataPtr);
            AppendLog($"TX via sender: {id} -> {state}");
        }
        else if (_receiver != null)
        {
            try
            {
                _receiver.SendMetadata(xml);
                AppendLog($"TX via receiver (upstream): {id} -> {state}");
            }
            catch (Exception ex)
            {
                AppendLog($"ERROR sending via receiver: {ex.Message}");
            }
        }
        else
        {
            string hint = ModeTabControl.SelectedIndex == 0
                ? "Start the Sender on the Sender tab before using Fire."
                : "Connect to a source on the Receiver tab before using Fire.";
            MessageBox.Show(hint, "NDI GPIO Panel",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

    }

    private void UpdateLedVisual(int index)
    {
        bool state = _ledStates[index];
        var brush = state ? Brushes.LimeGreen : Brushes.DarkGray;

        Border? led = index switch
        {
            0 => Led1,
            1 => Led2,
            2 => Led3,
            3 => Led4,
            4 => Led5,
            5 => Led6,
            6 => Led7,
            7 => Led8,
            _ => null
        };

        if (led != null)
            led.Background = brush;
    }

    private void ApplyGpioUpdates(System.Collections.Generic.IEnumerable<(string ChannelId, bool StateOn)> updates)
    {
        Dispatcher.Invoke(() =>
        {
            foreach (var (id, state) in updates)
            {
                int idx = ChannelIndexFromId(id);
                if (idx < 0 || idx >= 8)
                {
                    AppendLog($"RX update ignored (unknown id): {id}");
                    continue;
                }

                _ledStates[idx] = state;
                UpdateLedVisual(idx);
                AppendLog($"RX update applied: {id} -> {(state ? "ON" : "OFF")}");
            }
        });
    }

    private Button? GetChannelButton(int index) =>
        index switch
        {
            0 => Button1,
            1 => Button2,
            2 => Button3,
            3 => Button4,
            4 => Button5,
            5 => Button6,
            6 => Button7,
            7 => Button8,
            _ => null
        };

    private void UpdateButtonVisual(int index)
    {
        Button? button = GetChannelButton(index);
        if (button == null)
            return;

        bool isActive = _channelStates[index];
        var brush = (Brush)FindResource(isActive ? "ButtonActiveBrush" : "ButtonBaseBrush");
        button.Background = brush;
    }

    private void AppendLog(string line)
    {
        _logBuilder.AppendLine(line);
        Dispatcher.Invoke(() =>
        {
            LogTextBox.Text = _logBuilder.ToString();
            LogTextBox.ScrollToEnd();
        });
    }

    private void SetStartButtonActiveState(bool isActive)
    {
        var brush = (Brush)FindResource(isActive ? "ButtonActiveBrush" : "ButtonBaseBrush");
        StartSenderButton.Background = brush;
    }

    private void SetConnectButtonActiveState(bool isActive)
    {
        var brush = (Brush)FindResource(isActive ? "ButtonActiveBrush" : "ButtonBaseBrush");
        ConnectReceiverButton.Background = brush;
    }

    private void UpdateConnectionUi()
    {
        bool senderActive = _ndiSendInstance != IntPtr.Zero;
        bool receiverActive = _receiver != null;
        bool onSenderTab = ModeTabControl.SelectedIndex == 0;
        bool canSend = onSenderTab ? senderActive : receiverActive;

        for (int i = 0; i < 8; i++)
        {
            Button? button = GetChannelButton(i);
            if (button != null)
                button.IsEnabled = canSend;
        }

        if (onSenderTab)
        {
            if (senderActive)
            {
                TransmissionModeTextBlock.Text =
                    "Command routing: via Sender (local source). Fire buttons are enabled on this tab.";
                TransmissionModeTextBlock.Foreground = new SolidColorBrush(Color.FromRgb(0x7E, 0xB8, 0x7E));
            }
            else
            {
                TransmissionModeTextBlock.Text =
                    "Command routing: inactive — click Start Sender on this tab to enable Fire.";
                TransmissionModeTextBlock.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xB7, 0x4D));
            }
        }
        else if (senderActive)
        {
            TransmissionModeTextBlock.Text =
                "Sender is still running — switch to the Sender tab to send commands (Sender has priority).";
            TransmissionModeTextBlock.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xB7, 0x4D));
        }
        else if (receiverActive)
        {
            TransmissionModeTextBlock.Text =
                "Command routing: via Receiver (remote source). Fire buttons are enabled on this tab.";
            TransmissionModeTextBlock.Foreground = new SolidColorBrush(Color.FromRgb(0x7E, 0xB8, 0x7E));
        }
        else
        {
            TransmissionModeTextBlock.Text =
                "Command routing: inactive — refresh sources and click Connect on this tab.";
            TransmissionModeTextBlock.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xB7, 0x4D));
        }
    }

    private void ModeTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
            return;

        UpdateConnectionUi();
    }

    private void SenderNameTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
    }

    private void OnReceiverStatusMessage(string msg) => AppendLog(msg);

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
            return;

        if (e.ClickCount == 2)
        {
            ToggleWindowState();
        }
        else
        {
            DragMove();
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeRestoreButton_Click(object sender, RoutedEventArgs e) => ToggleWindowState();

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void ToggleWindowState()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }
}
