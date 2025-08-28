using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Maui;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Plugin.BLE;
using Plugin.BLE.Abstractions;
using Plugin.BLE.Abstractions.Contracts;
using Plugin.BLE.Abstractions.EventArgs;
using Plugin.BLE.Abstractions.Exceptions;

namespace MauiApp2.page
{
    public partial class HartToolPage : ContentPage
    {
        private HartBleManager _bleManager;
        private bool _isScanning;
        private DeviceWrapper _selectedDevice;
        private bool _isInitialized;
        private bool _isDisposed;

        public HartToolPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            if (_isDisposed) return;

            try
            {
                // 异步初始化，避免阻塞UI
                if (!_isInitialized)
                {
                    await InitializeBleManager();
                    _isInitialized = true;
                }
                else
                {
                    UpdateUiState();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"页面出现错误: {ex.Message}");
                await DisplayAlert("初始化错误", $"蓝牙初始化失败: {ex.Message}", "确定");
            }
        }

        protected override async void OnDisappearing()
        {
            base.OnDisappearing();
            await CleanupBleManager();
        }

        private async Task InitializeBleManager()
        {
            if (_bleManager != null || _isDisposed) return;

            try
            {
                // 在主线程创建BLE管理器
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    _bleManager = new HartBleManager();

                    // 设置事件处理
                    _bleManager.OnError += HandleBleError;
                    _bleManager.OnConnected += HandleDeviceConnected;
                    _bleManager.OnDisconnected += HandleDeviceDisconnected;
                    _bleManager.OnScanStateChanged += HandleScanStateChanged;
                    _bleManager.OnDeviceDiscovered += HandleDeviceDiscovered;

                    // 设置设备列表数据源
                    DeviceListView.ItemsSource = _bleManager.DiscoveredDevices;
                });

                UpdateUiState();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"BLE管理器初始化失败: {ex}");
                await DisplayAlert("错误", $"蓝牙初始化失败: {ex.Message}", "确定");
            }
        }

        private async Task CleanupBleManager()
        {
            if (_bleManager == null || _isDisposed) return;

            try
            {
                // 1. 停止扫描
                _bleManager.StopScan();

                // 2. 断开连接
                if (_bleManager.IsConnected)
                {
                    await _bleManager.DisconnectAsync();
                }

                // 3. 移除事件处理
                _bleManager.OnError -= HandleBleError;
                _bleManager.OnConnected -= HandleDeviceConnected;
                _bleManager.OnDisconnected -= HandleDeviceDisconnected;
                _bleManager.OnScanStateChanged -= HandleScanStateChanged;
                _bleManager.OnDeviceDiscovered -= HandleDeviceDiscovered;

                // 4. 释放资源
                _bleManager.Dispose();
                _bleManager = null;

                // 5. 清理设备列表
                DeviceListView.ItemsSource = null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"清理错误: {ex.Message}");
            }
            finally
            {
                _isDisposed = true;
            }
        }

        private void HandleBleError(string errorMessage)
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await DisplayAlert("蓝牙错误", errorMessage, "确定");
                UpdateUiState();
            });
        }

        private void HandleDeviceConnected(IDevice device)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                StatusIndicator.BackgroundColor = Colors.Green;
                StatusLabel.Text = $"已连接: {device?.Name ?? "未知设备"}";
                UpdateUiState();
            });
        }

        private void HandleDeviceDisconnected()
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                StatusIndicator.BackgroundColor = Colors.Red;
                StatusLabel.Text = "未连接";
                UpdateUiState();
            });
        }

        private void HandleScanStateChanged(bool isScanning)
        {
            _isScanning = isScanning;
            MainThread.BeginInvokeOnMainThread(UpdateUiState);
        }

        private void HandleDeviceDiscovered(DeviceWrapper device)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (_bleManager != null && !_isDisposed)
                {
                    DeviceCountLabel.Text = $"发现设备: {_bleManager.DiscoveredDevices.Count}";
                }
            });
        }

        private async void OnScanButtonClicked(object sender, EventArgs e)
        {
            if (_bleManager == null || _isDisposed)
            {
                await DisplayAlert("错误", "蓝牙未初始化", "确定");
                return;
            }

            if (_isScanning)
            {
                _bleManager.StopScan();
                return;
            }

            // 检查位置权限
            if (!await CheckAndRequestLocationPermission())
            {
                await DisplayAlert("权限提示", "需要位置权限来扫描蓝牙设备", "确定");
                return;
            }

            // 清除旧设备列表
            _bleManager.DiscoveredDevices.Clear();
            _selectedDevice = null;
            DeviceCountLabel.Text = "发现设备: 0";

            // 开始扫描
            await _bleManager.StartScanAsync();
        }

        private async Task<bool> CheckAndRequestLocationPermission()
        {
            try
            {
                var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();

                if (status == PermissionStatus.Granted)
                    return true;

                status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

                return status == PermissionStatus.Granted;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"权限检查错误: {ex.Message}");
                return false;
            }
        }

        private async void OnConnectDisconnectButtonClicked(object sender, EventArgs e)
        {
            if (_bleManager == null || _isDisposed) return;

            if (_bleManager.IsConnected)
            {
                await _bleManager.DisconnectAsync();
            }
            else
            {
                if (_selectedDevice != null)
                {
                    _bleManager.StopScan();

                    // ======= 新增: 读取协议 =======
                    string protocolInfo = await _bleManager.IdentifyDeviceProtocolAsync(_selectedDevice.Device);
                    await DisplayAlert("设备协议", protocolInfo, "确定");

                    // ======= 再决定是否连接 =======
                    await _bleManager.ConnectAsync(_selectedDevice.Device);
                }
                else
                {
                    await DisplayAlert("提示", "请先选择要连接的设备", "确定");
                }
            }

            

           
        }

        private void OnDeviceSelected(object sender, SelectionChangedEventArgs e)
        {
            if (e.CurrentSelection == null || e.CurrentSelection.Count == 0)
            {
                _selectedDevice = null;
                return;
            }

            // 获取当前选中的设备
            _selectedDevice = e.CurrentSelection.First() as DeviceWrapper;
            UpdateUiState();
        }

        private void OnDeviceTapped(object sender, EventArgs e)
        {
            if (sender is Frame frame && frame.BindingContext is DeviceWrapper tappedDevice)
            {
                foreach (var device in _bleManager.DiscoveredDevices)
                    device.IsSelected = device == tappedDevice;

                _selectedDevice = tappedDevice;
                UpdateUiState();
            }
        }



        private void UpdateUiState()
        {
            try
            {
                if (_bleManager == null || _isDisposed)
                {
                    // 未初始化状态
                    ScanButton.Text = "扫描设备";
                    ScanButton.BackgroundColor = Colors.Gray;
                    ConnectDisconnectButton.IsEnabled = false;
                    ConnectDisconnectButton.BackgroundColor = Colors.Gray;
                    StatusIndicator.BackgroundColor = Colors.LightGray;
                    StatusLabel.Text = "未初始化";
                    return;
                }

                // 更新扫描按钮状态
                ScanButton.Text = _isScanning ? "停止扫描" : "扫描设备";
                ScanButton.BackgroundColor = _isScanning ? Colors.Orange : Colors.RoyalBlue;

                // 获取当前连接状态
                var isConnected = _bleManager.IsConnected;
                var hasSelection = _selectedDevice != null;

                // 更新连接/断开按钮状态
                if (isConnected)
                {
                    ConnectDisconnectButton.Text = "断开设备";
                    ConnectDisconnectButton.BackgroundColor = Colors.Crimson;
                    ConnectDisconnectButton.IsEnabled = true;
                }
                else
                {
                    ConnectDisconnectButton.Text = "连接设备";
                    ConnectDisconnectButton.BackgroundColor = hasSelection ? Colors.LimeGreen : Colors.LightGray;
                    ConnectDisconnectButton.IsEnabled = hasSelection;
                }

                // 更新状态指示器
                StatusIndicator.BackgroundColor = isConnected ? Colors.Green : Colors.Red;

                // 更新状态文本
                StatusLabel.Text = isConnected ?
                    $"已连接: {_bleManager.ConnectedDevice?.Name ?? "未知设备"}" :
                    "未连接";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UI状态更新错误: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// 简化的设备包装类
    /// </summary>
    public class DeviceWrapper : INotifyPropertyChanged
    {
        public IDevice Device { get; }

        public Guid Id => Device?.Id ?? Guid.Empty;
        public string Name => Device?.Name ?? "未知设备";
        public int Rssi => Device?.Rssi ?? -100;
        public DeviceState State => Device?.State ?? DeviceState.Disconnected;

        public Color StateColor => State switch
        {
            DeviceState.Connected => Colors.Green,
            DeviceState.Connecting => Colors.Orange,
            _ => Colors.Red
        };

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged(nameof(IsSelected));
                }
            }
        }

        public DeviceWrapper(IDevice device)
        {
            Device = device;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    //选中颜色转换
    public class BoolToColorConverter : IValueConverter
    {
        public Color SelectedColor { get; set; } = Colors.LightSkyBlue;
        public Color DefaultColor { get; set; } = Colors.White;

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isSelected)
                return isSelected ? SelectedColor : DefaultColor;
            return DefaultColor;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }


    /// <summary>
    /// 优化的蓝牙管理器 - 彻底解决卡退问题
    /// </summary>
    public class HartBleManager : IDisposable
    {
        private readonly IAdapter _adapter;
        private CancellationTokenSource _scanCts;
        private bool _disposed;
        private bool _isScanning;
        private readonly SemaphoreSlim _scanLock = new(1, 1);
        private readonly SemaphoreSlim _connectLock = new(1, 1);

        // 设备发现集合
        public ObservableCollection<DeviceWrapper> DiscoveredDevices { get; } = new();

        // 当前连接设备
        public IDevice ConnectedDevice { get; private set; }

        // 连接状态
        public bool IsConnected => ConnectedDevice?.State == DeviceState.Connected;

        // 事件定义
        public event Action<string> OnError;
        public event Action<IDevice> OnConnected;
        public event Action OnDisconnected;
        public event Action<bool> OnScanStateChanged;
        public event Action<DeviceWrapper> OnDeviceDiscovered;

        public HartBleManager()
        {
            try
            {
                // 初始化BLE适配器
                _adapter = CrossBluetoothLE.Current.Adapter;

                // 设置适配器参数
                _adapter.ScanTimeout = 30000; // 30秒超时
                _adapter.ScanMode = ScanMode.LowLatency;

                // 注册事件处理
                _adapter.DeviceDiscovered += Adapter_DeviceDiscovered;
                _adapter.DeviceConnected += Adapter_DeviceConnected;
                _adapter.DeviceDisconnected += Adapter_DeviceDisconnected;
                _adapter.ScanTimeoutElapsed += Adapter_ScanTimeoutElapsed;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"BLE管理器初始化失败: {ex}");
                OnError?.Invoke($"初始化失败: {ex.Message}");
            }
        }

        #region 适配器事件处理
        //发现设备
        private void Adapter_DeviceDiscovered(object sender, DeviceEventArgs e)
        {
            if (e.Device == null || _disposed) return;

            try
            {
                // 确保在主线程更新集合
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (_disposed) return;

                    // 避免重复添加
                    if (!DiscoveredDevices.Any(d => d.Id == e.Device.Id))
                    {
                        var deviceWrapper = new DeviceWrapper(e.Device);
                        DiscoveredDevices.Add(deviceWrapper);
                        OnDeviceDiscovered?.Invoke(deviceWrapper);
                    }
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"设备添加失败: {ex.Message}");
                OnError?.Invoke($"设备添加失败: {ex.Message}");
            }
        }
        //连接设备
        private void Adapter_DeviceConnected(object sender, DeviceEventArgs e)
        {
            if (_disposed) return;

            ConnectedDevice = e.Device;
            OnConnected?.Invoke(e.Device);
        }
        //断开连接
        private void Adapter_DeviceDisconnected(object sender, DeviceEventArgs e)
        {
            if (_disposed) return;

            if (e.Device == ConnectedDevice)
            {
                ConnectedDevice = null;
                OnDisconnected?.Invoke();
            }
        }
        //扫描
        private void Adapter_ScanTimeoutElapsed(object sender, EventArgs e)
        {
            StopScan();
        }
        #endregion

        #region 扫描操作
        /// <summary>
        /// 安全开始蓝牙扫描
        /// </summary>
        public async Task StartScanAsync()
        {
            if (_disposed) return;

            // 使用锁防止重复扫描
            if (!await _scanLock.WaitAsync(0))
            {
                Debug.WriteLine("扫描操作正在进行中");
                return;
            }

            try
            {
                if (_isScanning || _disposed) return;

                // 检查蓝牙状态
                if (CrossBluetoothLE.Current.State != BluetoothState.On)
                {
                    OnError?.Invoke("蓝牙未启用，请打开系统蓝牙设置");
                    return;
                }

                _isScanning = true;
                OnScanStateChanged?.Invoke(true);

                // 准备取消令牌
                _scanCts?.Dispose();
                _scanCts = new CancellationTokenSource();

                // 清空设备列表
                MainThread.BeginInvokeOnMainThread(DiscoveredDevices.Clear);

                // 开始扫描
                await Task.Run(() => _adapter.StartScanningForDevicesAsync());
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"扫描失败: {ex}");
                OnError?.Invoke($"扫描失败: {ex.Message}");
                StopScan();
            }
            finally
            {
                _scanLock.Release();
            }
        }

        /// <summary>
        /// 停止蓝牙扫描
        /// </summary>
        public void StopScan()
        {
            if (!_isScanning || _disposed) return;

            try
            {
                _isScanning = false;

                // 取消扫描操作
                _scanCts?.Cancel();

                // 停止适配器扫描
                _adapter.StopScanningForDevicesAsync();

                OnScanStateChanged?.Invoke(false);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"停止扫描错误: {ex.Message}");
            }
        }
        #endregion

        #region 连接管理
        /// <summary>
        /// 安全连接到指定设备
        /// </summary>
        public async Task ConnectAsync(IDevice device)
        {
            if (device == null || _disposed)
            {
                OnError?.Invoke("设备无效");
                return;
            }

            if (IsConnected)
            {
                OnError?.Invoke("已连接其他设备");
                return;
            }

            // 使用锁防止重复连接
            if (!await _connectLock.WaitAsync(0))
            {
                Debug.WriteLine("连接操作正在进行中");
                return;
            }

            try
            {
                // 设置连接参数
                var connectParams = new ConnectParameters(
                    autoConnect: false,
                    forceBleTransport: true
                );

                // 设置连接超时
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));

                // 开始连接
                await _adapter.ConnectToDeviceAsync(device, connectParams, cts.Token);
            }
            catch (DeviceConnectionException ex)
            {
                Debug.WriteLine($"连接失败: {ex}");
                OnError?.Invoke($"连接失败: {ex.Message}");
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine("连接超时");
                OnError?.Invoke("连接超时");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"连接错误: {ex}");
                OnError?.Invoke($"连接错误: {ex.Message}");
            }
            finally
            {
                _connectLock.Release();
            }
        }

        /// <summary>
        /// 断开当前连接
        /// </summary>
        public async Task DisconnectAsync()
        {
            if (ConnectedDevice == null || _disposed) return;

            try
            {
                await _adapter.DisconnectDeviceAsync(ConnectedDevice);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"断开连接失败: {ex}");
                OnError?.Invoke($"断开连接失败: {ex.Message}");
            }
        }
        // 新增：尝试配对并连接
        public async Task<bool> TryPairAndConnectAsync(IDevice device)
        {
            if (device == null || _disposed)
                return false;

            try
            {
#if ANDROID
if (device is Plugin.BLE.Android.Device androidDevice)
{
    var nativeDevice = androidDevice.NativeDevice; // 这是 Android.Bluetooth.BluetoothDevice
    bool bondInitiated = nativeDevice.CreateBond();  // 发起配对
    Debug.WriteLine($"CreateBond 返回：{bondInitiated}");
}
#endif
                // 等待几秒以确保配对流程完成
                await Task.Delay(3000);

                // 尝试连接
                await ConnectAsync(device);
                return IsConnected;
            }
            catch (Exception ex)
            {
                OnError?.Invoke($"配对或连接失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 读取设备服务 UUID 并判断协议类型
        /// </summary>
        public async Task<string> IdentifyDeviceProtocolAsync(IDevice device)
        {
            if (device == null)
                return "未选择设备";

            try
            {
                var services = await device.GetServicesAsync();
                if (services == null || !services.Any())
                    return "未读取到服务";

                var serviceUuids = services.Select(s => s.Id.ToString()).ToList();
                Debug.WriteLine($"读取到的服务 UUID: {string.Join(", ", serviceUuids)}");

                // 判断协议
                if (serviceUuids.Any(u => u.Equals("49535343-FE7D-4AE5-8FA9-9FAFD205E455", StringComparison.OrdinalIgnoreCase)))
                    return "检测到 HART BLE 协议";

                if (serviceUuids.Any(u => u.StartsWith("6E400001", StringComparison.OrdinalIgnoreCase)))
                    return "检测到 Nordic UART 协议";

                if (serviceUuids.Any(u => u.StartsWith("0000FFE0", StringComparison.OrdinalIgnoreCase)))
                    return "检测到 TI UART 协议";

                if (serviceUuids.Any(u => u.StartsWith("180A", StringComparison.OrdinalIgnoreCase)))
                    return "检测到标准 Device Information 服务";

                // 其他未知协议
                return $"未知协议，服务 UUID: {string.Join(", ", serviceUuids)}";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"读取服务失败: {ex}");
                return $"读取失败: {ex.Message}";
            }
        }





        #endregion

        #region 资源清理
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                // 停止扫描
                StopScan();

                // 断开连接
                if (IsConnected)
                {
                    _ = DisconnectAsync();
                }

                // 取消令牌
                _scanCts?.Cancel();
                _scanCts?.Dispose();

                // 释放锁
                _scanLock?.Dispose();
                _connectLock?.Dispose();

                // 移除事件处理
                if (_adapter != null)
                {
                    _adapter.DeviceDiscovered -= Adapter_DeviceDiscovered;
                    _adapter.DeviceConnected -= Adapter_DeviceConnected;
                    _adapter.DeviceDisconnected -= Adapter_DeviceDisconnected;
                    _adapter.ScanTimeoutElapsed -= Adapter_ScanTimeoutElapsed;
                }
            }

            _disposed = true;
        }

        ~HartBleManager()
        {
            Dispose(false);
        }
        #endregion
    }


    

}








/// <summary>
/// 蓝牙管理器 - 专为 Android 12+ 设计
/// </summary>
//public class HartBleManager : IDisposable
//{
//    private readonly IAdapter _adapter;
//    private CancellationTokenSource _scanCts;
//    private bool _disposed;
//    private bool _isScanning;

//    // 设备发现集合
//    public ObservableCollection<IDevice> DiscoveredDevices { get; } = new();

//    // 当前连接设备
//    public IDevice ConnectedDevice { get; private set; }

//    // 连接状态
//    public bool IsConnected => ConnectedDevice?.State == DeviceState.Connected;

//    // 事件定义
//    public event Action<string> OnError;
//    public event Action<IDevice> OnConnected;
//    public event Action OnDisconnected;
//    public event Action<bool> OnScanStateChanged; // true=开始扫描, false=停止扫描
//    public event Action<IDevice> OnDeviceDiscovered;

//    public HartBleManager()
//    {
//        // 初始化BLE适配器
//        _adapter = CrossBluetoothLE.Current.Adapter;

//        // 设置适配器参数
//        _adapter.ScanMode = ScanMode.Balanced;
//        _adapter.ScanTimeout = 30000; // 30秒超时

//        // 注册事件处理
//        _adapter.DeviceDiscovered += Adapter_DeviceDiscovered;
//        _adapter.DeviceConnected += Adapter_DeviceConnected;
//        _adapter.DeviceDisconnected += Adapter_DeviceDisconnected;
//        _adapter.DeviceConnectionLost += Adapter_DeviceConnectionLost;
//        _adapter.ScanTimeoutElapsed += Adapter_ScanTimeoutElapsed;
//    }

//    #region 适配器事件处理
//    private void Adapter_DeviceDiscovered(object sender, DeviceEventArgs e)
//    {
//        if (e.Device == null || string.IsNullOrEmpty(e.Device.Name))
//            return;

//        // 确保设备未重复添加
//        if (DiscoveredDevices.Any(d => d.Id == e.Device.Id))
//            return;

//        MainThread.BeginInvokeOnMainThread(() =>
//        {
//            try
//            {
//                DiscoveredDevices.Add(e.Device);
//                OnDeviceDiscovered?.Invoke(e.Device);
//            }
//            catch (Exception ex)
//            {
//                OnError?.Invoke($"设备添加失败: {ex.Message}");
//            }
//        });
//    }

//    private void Adapter_DeviceConnected(object sender, DeviceEventArgs e)
//    {
//        ConnectedDevice = e.Device;
//        OnConnected?.Invoke(e.Device);
//    }

//    private void Adapter_DeviceDisconnected(object sender, DeviceEventArgs e)
//    {
//        if (e.Device == ConnectedDevice)
//        {
//            ConnectedDevice = null;
//            OnDisconnected?.Invoke();
//        }
//    }

//    private void Adapter_DeviceConnectionLost(object sender, DeviceErrorEventArgs e)
//    {
//        OnError?.Invoke($"连接丢失: {e.Device.Name} - {e.ErrorMessage}");
//        Adapter_DeviceDisconnected(sender, new DeviceEventArgs { Device = e.Device });
//    }

//    private void Adapter_ScanTimeoutElapsed(object sender, EventArgs e)
//    {
//        StopScan();
//    }
//    #endregion

//    #region 权限管理
//    /// <summary>
//    /// 确保蓝牙所需权限已授予
//    /// </summary>
//    public async Task<bool> EnsureBlePermissionsAsync()
//    {
//        if (DeviceInfo.Platform != DevicePlatform.Android)
//            return true;

//        var locationStatus = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
//        if (locationStatus != PermissionStatus.Granted)
//        {
//            locationStatus = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
//            if (locationStatus != PermissionStatus.Granted)
//            {
//                OnError?.Invoke("请授权位置权限");
//                return false;
//            }
//        }

//        // 提醒用户在系统设置中打开 BLUETOOTH_SCAN / CONNECT 权限
//        return true;
//    }

//    #endregion

//    #region 扫描操作
//    /// <summary>
//    /// 开始蓝牙扫描
//    /// </summary>
//    public async Task StartScanAsync()
//    {
//        if (_isScanning) return;

//        // 检查权限
//        if (!await EnsureBlePermissionsAsync())
//            return;

//        // 检查蓝牙状态
//        if (CrossBluetoothLE.Current.State != BluetoothState.On)
//        {
//            OnError?.Invoke("蓝牙未启用");
//            return;
//        }

//        try
//        {
//            _isScanning = true;
//            OnScanStateChanged?.Invoke(true);

//            // 准备取消令牌
//            _scanCts?.Dispose();
//            _scanCts = new CancellationTokenSource();

//            // 清空设备列表
//            DiscoveredDevices.Clear();

//            // 开始扫描
//            await _adapter.StartScanningForDevicesAsync(cancellationToken: _scanCts.Token);


//        }
//        catch (OperationCanceledException)
//        {
//            // 扫描被取消，正常退出
//        }
//        catch (Exception ex)
//        {
//            OnError?.Invoke($"扫描失败: {ex.Message}");
//            StopScan();
//        }
//    }

//    /// <summary>
//    /// 停止蓝牙扫描
//    /// </summary>
//    public void StopScan()
//    {
//        if (!_isScanning) return;

//        try
//        {
//            // 取消扫描操作
//            _scanCts?.Cancel();

//            // 停止适配器扫描
//            _adapter.StopScanningForDevicesAsync();
//        }
//        catch (Exception ex)
//        {
//            Debug.WriteLine($"停止扫描错误: {ex.Message}");
//        }
//        finally
//        {
//            _isScanning = false;
//            OnScanStateChanged?.Invoke(false);
//        }
//    }
//    #endregion

//    #region 连接管理
//    /// <summary>
//    /// 连接到指定设备
//    /// </summary>
//    public async Task ConnectAsync(IDevice device)
//    {
//        if (device == null)
//        {
//            OnError?.Invoke("设备无效");
//            return;
//        }

//        if (IsConnected)
//        {
//            OnError?.Invoke("已连接其他设备");
//            return;
//        }

//        try
//        {
//            // 停止扫描以节省资源
//            StopScan();

//            // 设置连接参数
//            var connectParams = new ConnectParameters(
//                autoConnect: false,
//                forceBleTransport: true
//            );

//            // 设置连接超时
//            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));

//            // 开始连接
//            await _adapter.ConnectToDeviceAsync(device, connectParams, cts.Token);
//        }
//        catch (DeviceConnectionException ex)
//        {
//            OnError?.Invoke($"连接失败: {ex.Message}");
//        }
//        catch (OperationCanceledException)
//        {
//            OnError?.Invoke("连接超时");
//        }
//        catch (Exception ex)
//        {
//            OnError?.Invoke($"连接错误: {ex.Message}");
//        }
//    }

//    /// <summary>
//    /// 断开当前连接
//    /// </summary>
//    public async Task DisconnectAsync()
//    {
//        if (ConnectedDevice == null) return;

//        try
//        {
//            await _adapter.DisconnectDeviceAsync(ConnectedDevice);
//        }
//        catch (Exception ex)
//        {
//            OnError?.Invoke($"断开连接失败: {ex.Message}");
//        }
//    }
//    #endregion

//    #region 资源清理
//    public void Dispose()
//    {
//        Dispose(true);
//        GC.SuppressFinalize(this);
//    }

//    protected virtual void Dispose(bool disposing)
//    {
//        if (_disposed) return;

//        if (disposing)
//        {
//            // 停止扫描
//            StopScan();

//            // 断开连接
//            if (IsConnected)
//            {
//                _ = DisconnectAsync();
//            }

//            // 取消令牌
//            _scanCts?.Cancel();
//            _scanCts?.Dispose();

//            // 移除事件处理
//            if (_adapter != null)
//            {
//                _adapter.DeviceDiscovered -= Adapter_DeviceDiscovered;
//                _adapter.DeviceConnected -= Adapter_DeviceConnected;
//                _adapter.DeviceDisconnected -= Adapter_DeviceDisconnected;
//                _adapter.DeviceConnectionLost -= Adapter_DeviceConnectionLost;
//                _adapter.ScanTimeoutElapsed -= Adapter_ScanTimeoutElapsed;
//            }
//        }

//        _disposed = true;
//    }

//    ~HartBleManager()
//    {
//        Dispose(false);
//    }
//    #endregion
//}

