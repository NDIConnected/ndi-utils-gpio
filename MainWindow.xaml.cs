using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace GpioPanel;

public partial class MainWindow : Window
{
    private const int ChannelCount = 8;
    private const int MaxLogLines = 1000;
    private const string DeviceId = "gpio_panel_1";

    private IntPtr _ndiSendInstance = IntPtr.Zero;
    private NdiDiscoveryAdvertiser? _discoveryAdvertiser;
    private NdiMetadataReceiver? _receiver;
    private CancellationTokenSource? _receiverCts;
    private Task? _receiverTask;
    private CancellationTokenSource? _senderCts;
    private Task? _senderTask;
    private bool _ndiReady;
    private bool _refreshing;
    private bool _connecting;

    private readonly bool[] _channelStates = new bool[ChannelCount]; // local output state
    private readonly bool[] _ledStates = new bool[ChannelCount];     // remote LED state
    private readonly Button[] _fireButtons = new Button[ChannelCount];
    private readonly CheckBox[] _latchToggles = new CheckBox[ChannelCount];
    private readonly Border[] _leds = new Border[ChannelCount];
    private readonly Border[] _channelCards = new Border[ChannelCount];

    private readonly Queue<string> _logLines = new();

    private static readonly Brush LedOffBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x2A, 0x2A, 0x2E)));
    private static readonly Brush LedOffBorderBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x4A, 0x4A, 0x50)));
    private static readonly Brush LedOnBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x3F, 0xE0, 0x5A)));
    private static readonly Brush LedOnBorderBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x2E, 0xB0, 0x45)));
    private static readonly Brush CardLitBorderBrush = Freeze(new SolidColorBrush(Color.FromArgb(0x99, 0x3F, 0xB9, 0x50)));

    public MainWindow()
    {
        InitializeComponent();
        BuildChannelPads();

        var version = Assembly.GetExecutingAssembly().GetName().Version;
        if (version != null)
            VersionTextBlock.Text = $"v{version.Major}.{version.Minor}.{version.Build}";

        UpdateConnectionUi();
    }

    private static Brush Freeze(Brush brush)
    {
        brush.Freeze();
        return brush;
    }

    // ------------------------------------------------------------------
    // Window lifecycle
    // ------------------------------------------------------------------

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (!NDIlib.NDIlib_initialize())
        {
            SenderStatusTextBlock.Text = "NDI runtime not available — install the NDI runtime and restart.";
            SenderStatusTextBlock.Foreground = (Brush)FindResource("WarningBrush");
            ReceiverStatusTextBlock.Text = SenderStatusTextBlock.Text;
            ReceiverStatusTextBlock.Foreground = SenderStatusTextBlock.Foreground;
            MessageBox.Show(this,
                "Failed to initialize NDI library.\nPlease ensure NDI runtime is installed.",
                "NDI Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            UpdateConnectionUi();
            return;
        }

        _ndiReady = true;
        SenderStatusTextBlock.Text = "NDI ready. Enter a name and click Start Sender.";
        AppendLog("NDI initialized.");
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
            if (_ndiReady)
                NDIlib.NDIlib_destroy();
        }
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        bool maximized = WindowState == WindowState.Maximized;
        // A WindowStyle=None window overhangs the screen by the resize frame when maximized.
        RootBorder.BorderThickness = maximized ? new Thickness(7) : new Thickness(1);
        RootBorder.BorderBrush = maximized ? Brushes.Transparent : new SolidColorBrush(Color.FromRgb(0x2A, 0x2A, 0x2E));
        MaximizeGlyph.Data = Geometry.Parse(maximized
            ? "M 2.5 0.5 H 9.5 V 7.5 M 0.5 2.5 H 7.5 V 9.5 H 0.5 Z"
            : "M 0.5 0.5 H 9.5 V 9.5 H 0.5 Z");
    }

    private void Window_Deactivated(object? sender, EventArgs e) => ReleaseAllMomentary();

    // ------------------------------------------------------------------
    // Channel pads
    // ------------------------------------------------------------------

    private void BuildChannelPads()
    {
        var padStyle = (Style)FindResource("PadButtonStyle");
        var switchStyle = (Style)FindResource("SwitchStyle");
        var cardStyle = (Style)FindResource("ChannelCardStyle");

        for (int i = 0; i < ChannelCount; i++)
        {
            int idx = i;

            var number = new TextBlock
            {
                Text = (i + 1).ToString(),
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("TextPrimaryBrush"),
                VerticalAlignment = VerticalAlignment.Center
            };
            var id = new TextBlock
            {
                Text = $"GPO_{i + 1}",
                FontSize = 11,
                Foreground = (Brush)FindResource("TextMutedBrush"),
                Margin = new Thickness(8, 3, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            var led = new Border
            {
                Width = 12,
                Height = 12,
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            _leds[i] = led;

            var header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(id, 1);
            Grid.SetColumn(led, 2);
            header.Children.Add(number);
            header.Children.Add(id);
            header.Children.Add(led);

            var fire = new Button
            {
                Content = "FIRE",
                Style = padStyle,
                Tag = idx,
                Margin = new Thickness(0, 10, 0, 0),
                ToolTip = $"Send GPO_{i + 1} (key {i + 1})"
            };
            fire.Click += ChannelButton_Click;
            fire.PreviewMouseLeftButtonDown += ChannelButton_PreviewMouseDown;
            fire.PreviewMouseLeftButtonUp += ChannelButton_PreviewMouseUp;
            fire.LostMouseCapture += ChannelButton_LostMouseCapture;
            _fireButtons[i] = fire;

            var latch = new CheckBox
            {
                Content = "Latch",
                Style = switchStyle,
                Margin = new Thickness(0, 10, 0, 0),
                ToolTip = "Off: momentary (on while held). On: each press toggles the output."
            };
            latch.Checked += (_, _) => OnLatchModeChanged(idx);
            latch.Unchecked += (_, _) => OnLatchModeChanged(idx);
            _latchToggles[i] = latch;

            var body = new StackPanel();
            body.Children.Add(header);
            body.Children.Add(fire);
            body.Children.Add(latch);

            var card = new Border { Style = cardStyle, Child = body };
            _channelCards[i] = card;
            ChannelsGrid.Children.Add(card);

            UpdateLedVisual(i);
            UpdateButtonVisual(i);
        }
    }

    private static int IndexOf(object sender) =>
        sender is FrameworkElement { Tag: int idx } && idx is >= 0 and < ChannelCount ? idx : -1;

    private bool GetToggleMode(int idx) => _latchToggles[idx].IsChecked == true;

    private bool CanSend => _fireButtons[0].IsEnabled;

    private void ChannelButton_Click(object sender, RoutedEventArgs e)
    {
        int idx = IndexOf(sender);
        if (idx < 0 || !GetToggleMode(idx))
            return; // momentary handled in mouse events

        SetChannelState(idx, !_channelStates[idx]);
    }

    private void ChannelButton_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        int idx = IndexOf(sender);
        if (idx < 0 || GetToggleMode(idx))
            return;

        SetChannelState(idx, true);
    }

    private void ChannelButton_PreviewMouseUp(object sender, MouseButtonEventArgs e) => ReleaseMomentary(IndexOf(sender));

    // Fires when the mouse is released outside the button, so a momentary output never sticks on.
    private void ChannelButton_LostMouseCapture(object sender, MouseEventArgs e) => ReleaseMomentary(IndexOf(sender));

    private void ReleaseMomentary(int idx)
    {
        if (idx < 0 || GetToggleMode(idx) || !_channelStates[idx])
            return;

        SetChannelState(idx, false);
    }

    private void ReleaseAllMomentary()
    {
        for (int i = 0; i < ChannelCount; i++)
            ReleaseMomentary(i);
    }

    private void OnLatchModeChanged(int idx)
    {
        // Switching mode while the output is on: turn it off so the remote side is not left latched.
        if (_channelStates[idx])
            SetChannelState(idx, false);
    }

    private void SetChannelState(int idx, bool on)
    {
        _channelStates[idx] = on;
        UpdateButtonVisual(idx);
        SendGpioCommand(idx, on);
    }

    private void UpdateButtonVisual(int index)
    {
        bool isActive = _channelStates[index];
        var button = _fireButtons[index];
        button.Background = (Brush)FindResource(isActive ? "ButtonActiveBrush" : "ButtonBaseBrush");
        button.Content = isActive ? "ON" : "FIRE";
        button.Foreground = isActive ? Brushes.White : (Brush)FindResource("TextPrimaryBrush");
    }

    private void UpdateLedVisual(int index)
    {
        bool on = _ledStates[index];
        var led = _leds[index];
        led.Background = on ? LedOnBrush : LedOffBrush;
        led.BorderBrush = on ? LedOnBorderBrush : LedOffBorderBrush;
        led.Effect = on
            ? new DropShadowEffect { Color = Color.FromRgb(0x3F, 0xE0, 0x5A), BlurRadius = 12, ShadowDepth = 0, Opacity = 0.9 }
            : null;
        led.ToolTip = $"Remote state: {(on ? "ON" : "OFF")}";
        _channelCards[index].BorderBrush = on ? CardLitBorderBrush : (Brush)FindResource("LineBrush");
    }

    // ------------------------------------------------------------------
    // Keyboard shortcuts: 1–8 (top row or numpad)
    // ------------------------------------------------------------------

    private static int ChannelFromKey(Key key) => key switch
    {
        >= Key.D1 and <= Key.D8 => key - Key.D1,
        >= Key.NumPad1 and <= Key.NumPad8 => key - Key.NumPad1,
        _ => -1
    };

    private static bool IsTyping => Keyboard.FocusedElement is TextBox { IsReadOnly: false } or ComboBox or ComboBoxItem;

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (IsTyping || Keyboard.Modifiers != ModifierKeys.None)
            return;

        int idx = ChannelFromKey(e.Key);
        if (idx < 0)
            return;

        e.Handled = true;
        if (e.IsRepeat || !CanSend)
            return;

        if (GetToggleMode(idx))
            SetChannelState(idx, !_channelStates[idx]);
        else if (!_channelStates[idx])
            SetChannelState(idx, true);
    }

    private void Window_PreviewKeyUp(object sender, KeyEventArgs e)
    {
        int idx = ChannelFromKey(e.Key);
        if (idx < 0)
            return;

        ReleaseMomentary(idx);
    }

    // ------------------------------------------------------------------
    // Sender
    // ------------------------------------------------------------------

    private void StartSenderButton_Click(object sender, RoutedEventArgs e)
    {
        if (_ndiSendInstance == IntPtr.Zero)
            StartSender();
        else
            StopSender();
    }

    private void SenderNameTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && _ndiSendInstance == IntPtr.Zero && StartSenderButton.IsEnabled)
        {
            StartSender();
            e.Handled = true;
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
            MessageBox.Show(this, "Failed to create NDI sender instance.", "NDI Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
            UpdateConnectionUi();
            return;
        }

        SenderStatusTextBlock.Text = $"Live on the network as \"{name}\". Remote clients can connect to you.";
        AppendLog($"Sender started: \"{name}\".");

        var advertiser = EnsureAdvertiser();
        if (advertiser.RegisterSender(_ndiSendInstance))
            AppendLog("Sender registered on Discovery Server (monitor).");
        else if (!advertiser.IsSupported)
            AppendLog("Discovery Server: advertiser API not available in this NDI runtime (update the NDI runtime).");
        else
            AppendLog("Discovery Server: sender not registered (is the NDI Discovery Server running?).");

        // Start metadata capture loop for messages coming from receivers.
        _senderCts = new CancellationTokenSource();
        _senderTask = Task.Run(() => SenderLoopAsync(_senderCts.Token));

        UpdateConnectionUi();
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
            AppendLog("Sender stopped.");
            SenderStatusTextBlock.Text = "Source not published.";
        }

        ReleaseAdvertiserIfIdle();
        UpdateConnectionUi();
    }

    private async Task SenderLoopAsync(CancellationToken cancellationToken)
    {
        IntPtr sendInstance = _ndiSendInstance;
        if (sendInstance == IntPtr.Zero)
            return;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var metadata = new NDIlib.NDIlib_metadata_frame_t();
                var frameType = NDIlib.NDIlib_send_capture(sendInstance, ref metadata, 1000);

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
                        NDIlib.NDIlib_send_free_metadata(sendInstance, ref metadata);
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

    // ------------------------------------------------------------------
    // Receiver
    // ------------------------------------------------------------------

    private async void RefreshSourcesButton_Click(object sender, RoutedEventArgs e)
    {
        _refreshing = true;
        RefreshSourcesButton.IsEnabled = false;
        RefreshSourcesButton.Content = "Searching…";
        ReceiverStatusTextBlock.Text = "Searching the network for NDI sources…";
        try
        {
            var previous = SourcesComboBox.SelectedItem as string;
            var names = await Task.Run(NdiSourceSelector.GetSourceNames);
            SourcesComboBox.ItemsSource = names;
            if (names.Length > 0)
            {
                int keep = previous == null ? -1 : Array.IndexOf(names, previous);
                SourcesComboBox.SelectedIndex = keep >= 0 ? keep : 0;
                ReceiverStatusTextBlock.Text = $"Found {names.Length} source(s). Select one and click Connect.";
            }
            else
            {
                ReceiverStatusTextBlock.Text = "No NDI sources found on the network.";
            }
        }
        finally
        {
            _refreshing = false;
            RefreshSourcesButton.Content = "Refresh";
            UpdateConnectionUi();
        }
    }

    private async void ConnectReceiverButton_Click(object sender, RoutedEventArgs e)
    {
        if (_receiver != null)
        {
            StopReceiver();
            return;
        }

        string? sourceName = SourcesComboBox.SelectedItem as string;
        if (string.IsNullOrWhiteSpace(sourceName))
        {
            ReceiverStatusTextBlock.Text = "Select a source first (click Refresh to search the network).";
            return;
        }

        _connecting = true;
        ConnectReceiverButton.IsEnabled = false;
        ConnectReceiverButton.Content = "Connecting…";
        try
        {
            var receiver = await Task.Run(() => NdiSourceSelector.CreateReceiverForSourceName(sourceName));

            if (receiver == null)
            {
                ReceiverStatusTextBlock.Text = $"Could not connect to \"{sourceName}\".";
                AppendLog($"ERROR: could not create NDI receiver for \"{sourceName}\".");
                return;
            }

            _receiver = receiver;
            _receiver.StatusMessage += OnReceiverStatusMessage;
            AppendLog($"Receiver connected to \"{sourceName}\".");

            var advertiser = EnsureAdvertiser();
            if (advertiser.RegisterReceiver(_receiver.Instance))
                AppendLog("Receiver registered on Discovery Server (control + monitor).");
            else if (!advertiser.IsSupported)
                AppendLog("Discovery Server: advertiser API not available in this NDI runtime (update the NDI runtime).");
            else
                AppendLog("Discovery Server: receiver not registered (is the NDI Discovery Server running?).");

            _receiverCts = new CancellationTokenSource();
            _receiverTask = Task.Run(() => ReceiverLoopAsync(_receiverCts.Token));

            ReceiverStatusTextBlock.Text = $"Connected to \"{sourceName}\". LEDs show remote state.";
        }
        finally
        {
            _connecting = false;
            UpdateConnectionUi();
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
            AppendLog("Receiver disconnected.");
            ReceiverStatusTextBlock.Text = "Not connected. Refresh the list and choose a source.";

            for (int i = 0; i < ChannelCount; i++)
            {
                _ledStates[i] = false;
                UpdateLedVisual(i);
            }
        }

        ReleaseAdvertiserIfIdle();
        UpdateConnectionUi();
    }

    private async Task ReceiverLoopAsync(CancellationToken cancellationToken)
    {
        var receiver = _receiver;
        if (receiver == null)
            return;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                string? xml = receiver.CaptureMetadata(1000);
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

    private void OnReceiverStatusMessage(string msg) => AppendLog(msg);

    // ------------------------------------------------------------------
    // Discovery Server advertiser (created on demand so the URL stays editable while idle)
    // ------------------------------------------------------------------

    private NdiDiscoveryAdvertiser EnsureAdvertiser()
    {
        if (_discoveryAdvertiser == null)
        {
            string url = DiscoveryServerUrlTextBox.Text.Trim();
            _discoveryAdvertiser = new NdiDiscoveryAdvertiser(string.IsNullOrEmpty(url) ? null : url);
        }

        return _discoveryAdvertiser;
    }

    private void ReleaseAdvertiserIfIdle()
    {
        if (_ndiSendInstance != IntPtr.Zero || _receiver != null)
            return;

        _discoveryAdvertiser?.Dispose();
        _discoveryAdvertiser = null;
    }

    // ------------------------------------------------------------------
    // GPIO TX / RX
    // ------------------------------------------------------------------

    private static int ChannelIndexFromId(string id)
    {
        string normalized = id.Trim();
        if (normalized.StartsWith("GPO_", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(normalized["GPO_".Length..], out int idx1) && idx1 is >= 1 and <= ChannelCount)
            return idx1 - 1;

        if (normalized.StartsWith("button_", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(normalized["button_".Length..], out int idx2) && idx2 is >= 1 and <= ChannelCount)
            return idx2 - 1;

        return -1;
    }

    private void SendGpioCommand(int channelIndex, bool stateOn)
    {
        string id = $"GPO_{channelIndex + 1}";
        string state = stateOn ? "on" : "off";
        int value = stateOn ? 1 : 0;

        string xml = GpioMetadataBuilder.BuildSingleChannel(DeviceId, id, state, value);
        bool onSenderTab = ModeTabControl.SelectedIndex == 0;

        if (onSenderTab && _ndiSendInstance != IntPtr.Zero)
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
        else if (!onSenderTab && _receiver != null)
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
            AppendLog($"TX skipped ({id} -> {state}): no active route on this tab.");
        }
    }

    private void ApplyGpioUpdates(IEnumerable<(string ChannelId, bool StateOn)> updates)
    {
        Dispatcher.InvokeAsync(() =>
        {
            foreach (var (id, state) in updates)
            {
                int idx = ChannelIndexFromId(id);
                if (idx < 0)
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

    // ------------------------------------------------------------------
    // Connection state UI
    // ------------------------------------------------------------------

    private void UpdateConnectionUi()
    {
        bool senderActive = _ndiSendInstance != IntPtr.Zero;
        bool receiverActive = _receiver != null;
        bool onSenderTab = ModeTabControl.SelectedIndex == 0;
        bool canSend = onSenderTab ? senderActive : receiverActive;

        foreach (var button in _fireButtons)
            button.IsEnabled = canSend;

        // Action buttons
        StartSenderButton.IsEnabled = _ndiReady;
        StartSenderButton.Content = senderActive ? "Stop Sender" : "Start Sender";
        StartSenderButton.Background = (Brush)FindResource(senderActive ? "ButtonBaseBrush" : "AccentBrush");
        SenderNameTextBox.IsEnabled = !senderActive;

        RefreshSourcesButton.IsEnabled = _ndiReady && !_refreshing;
        ConnectReceiverButton.IsEnabled = _ndiReady && !_connecting && (receiverActive || SourcesComboBox.SelectedItem != null);
        if (!_connecting)
            ConnectReceiverButton.Content = receiverActive ? "Disconnect" : "Connect";
        ConnectReceiverButton.Background = (Brush)FindResource(receiverActive ? "ButtonBaseBrush" : "AccentBrush");
        SourcesComboBox.IsEnabled = _ndiReady && !receiverActive;

        bool idle = !senderActive && !receiverActive;
        DiscoveryServerUrlTextBox.IsEnabled = idle;
        DiscoveryHintTextBlock.Text = idle
            ? "Optional · host or host:5959"
            : "Locked while Sender or Receiver is active";

        // Status indicators
        var success = (Brush)FindResource("SuccessBrush");
        var idleDot = (Brush)FindResource("IdleDotBrush");
        SenderPillDot.Fill = SenderTabDot.Fill = senderActive ? success : idleDot;
        ReceiverPillDot.Fill = ReceiverTabDot.Fill = receiverActive ? success : idleDot;
        SenderPillText.Text = senderActive ? "Sender live" : "Sender off";
        ReceiverPillText.Text = receiverActive ? "Receiver connected" : "Receiver off";

        // Routing banner
        if (!_ndiReady)
            SetRouting(false, "NDI runtime not available.");
        else if (onSenderTab && senderActive)
            SetRouting(true, "Routing via Sender (local source) — outputs are live.");
        else if (onSenderTab)
            SetRouting(false, "Sender is stopped — click Start Sender to enable the outputs.");
        else if (senderActive)
            SetRouting(false, "Sender is still running — switch to the Sender tab to fire (Sender has priority).");
        else if (receiverActive)
            SetRouting(true, "Routing via Receiver (upstream to remote source) — outputs are live.");
        else
            SetRouting(false, "Not connected — refresh sources and click Connect to enable the outputs.");
    }

    private void SetRouting(bool live, string text)
    {
        Color c = (Color)FindResource(live ? "SuccessColor" : "WarningColor");
        RoutingBanner.Background = new SolidColorBrush(Color.FromArgb(0x1F, c.R, c.G, c.B));
        RoutingBanner.BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, c.R, c.G, c.B));
        RoutingDot.Fill = new SolidColorBrush(c);
        TransmissionModeTextBlock.Text = text;
    }

    private void ModeTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Also raised (bubbled) by the sources ComboBox, which affects the Connect button state.
        if (IsLoaded)
            UpdateConnectionUi();
    }

    // ------------------------------------------------------------------
    // Log
    // ------------------------------------------------------------------

    private void AppendLog(string line)
    {
        string stamped = $"{DateTime.Now:HH:mm:ss.fff}  {line}";
        Dispatcher.InvokeAsync(() =>
        {
            _logLines.Enqueue(stamped);
            if (_logLines.Count > MaxLogLines + 200)
            {
                while (_logLines.Count > MaxLogLines)
                    _logLines.Dequeue();
                LogTextBox.Text = string.Join(Environment.NewLine, _logLines) + Environment.NewLine;
            }
            else
            {
                LogTextBox.AppendText(stamped + Environment.NewLine);
            }

            LogTextBox.ScrollToEnd();
        });
    }

    private void ClearLogButton_Click(object sender, RoutedEventArgs e)
    {
        _logLines.Clear();
        LogTextBox.Clear();
    }

    private void CopyLogButton_Click(object sender, RoutedEventArgs e)
    {
        if (LogTextBox.Text.Length == 0)
            return;

        try
        {
            Clipboard.SetText(LogTextBox.Text);
        }
        catch (Exception ex)
        {
            AppendLog($"Copy failed: {ex.Message}");
        }
    }

    // ------------------------------------------------------------------
    // Title bar
    // ------------------------------------------------------------------

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeRestoreButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
