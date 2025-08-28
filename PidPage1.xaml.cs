using System;
using Microsoft.Maui.Controls;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

namespace MauiApp2.page
{
    public partial class PidPage1 : ContentPage, INotifyPropertyChanged
    {
        // 标志位：防止自动推荐过程中的事件循环
        private bool _isApplyingAutoRecommendation = false;

        // 过程模型选项
        public List<string> ProcessModels { get; } = new List<string>
        {
            "温度", "压力", "流量", "液位"
        };

        // 控制器类型选项
        public List<string> ControllerTypes { get; } = new List<string>
        {
            "PID", "PI",  "P"
        };

        // 整定方法选项
        public List<string> TuningMethods { get; } = new List<string>
        {
            "Ziegler-Nichols", "Cohen-Coon",
            "IMC", "LeastSquares", "CHR-无超调", "CHR-20%超调"
        };

        // 是否显示结果
        public bool ShowResults { get; set; } = false;

        // 自动推荐模式
        private bool _isAutoEnabled = false;
        public bool IsAutoEnabled
        {
            get => _isAutoEnabled;
            set
            {
                if (_isAutoEnabled != value)
                {
                    _isAutoEnabled = value;
                    OnPropertyChanged(nameof(IsAutoEnabled));

                    if (value) ApplyAutoRecommendation();
                    UpdateRecommendationText();
                }
            }
        }

        public PidPage1()
        {
            InitializeComponent();
            BindingContext = this;

            // 初始化选择器
            ModelPicker.ItemsSource = ProcessModels;
            ModelPicker.SelectedIndex = 0;

            PidtypePicker.ItemsSource = ControllerTypes;
            PidtypePicker.SelectedIndex = 0;

            TuningPicker.ItemsSource = TuningMethods;
            TuningPicker.SelectedIndex = 0;

            // 设置默认参数（温度模型）
            SetDefaultParameters("温度");

            // 事件绑定
            ModelPicker.SelectedIndexChanged += OnModelChanged;
            PidtypePicker.SelectedIndexChanged += OnControllerTypeChanged;
            TuningPicker.SelectedIndexChanged += OnTuningMethodChanged;
            IsAuto.CheckedChanged += OnAutoCheckChanged;

            // Android平台移除输入框下划线
            Device.BeginInvokeOnMainThread(async () =>
            {
                await Task.Delay(150);
                RemoveEntryUnderline();
                UpdateRecommendationText();
            });
        }

        #region UI辅助方法
        private void RemoveEntryUnderline()
        {
#if ANDROID
            RemoveUnderlineForEntry(LEntry);
            RemoveUnderlineForEntry(TEntry);
            RemoveUnderlineForEntry(KEntry);
            RemoveUnderlineForEntry(LambdaEntry);
            RemoveUnderlineForPicker(ModelPicker);
            RemoveUnderlineForPicker(TuningPicker);
            RemoveUnderlineForPicker(PidtypePicker);
#endif
        }

        private void RemoveUnderlineForEntry(Entry entry)
        {
#if ANDROID
            if (entry?.Handler?.PlatformView is Android.Widget.EditText editText)
            {
                editText.Background = null;
                editText.SetPadding(0, 0, 0, 0);
            }
#endif
        }

        private void RemoveUnderlineForPicker(Picker picker)
        {
#if ANDROID
            if (picker?.Handler?.PlatformView is Android.Widget.EditText editText)
            {
                editText.Background = null;
                editText.SetPadding(0, 0, 0, 0);
            }
#endif
        }
        #endregion

        #region 事件处理
        // 切换按钮点击事件处理
        private void OnToggleButtonClicked(object sender, EventArgs e)
        {
            var clickedButton = (Button)sender;

            // 重置所有按钮样式
            ProcessParamButton.Style = (Style)Resources["ToggleButtonStyle"];
            ModelParamButton.Style = (Style)Resources["ToggleButtonStyle"];

            // 设置当前按钮为激活状态
            clickedButton.Style = (Style)Resources["ActiveToggleButtonStyle"];

            // 切换内容可见性
            if (clickedButton == ProcessParamButton)
            {
                ProcessParamSection.IsVisible = true;
                ModelParamSection.IsVisible = false;
            }
            else
            {
                ProcessParamSection.IsVisible = false;
                ModelParamSection.IsVisible = true;
            }
        }



        // 过程模型变更
        private void OnModelChanged(object sender, EventArgs e)
        {
            string modelType = ModelPicker.SelectedItem?.ToString();
            SetDefaultParameters(modelType);
            if (IsAutoEnabled) ApplyAutoRecommendation();
            UpdateRecommendationText();
        }

        // 控制器类型变更
        private void OnControllerTypeChanged(object sender, EventArgs e)
        {
            // 用户手动更改时退出自动模式
            if (!_isApplyingAutoRecommendation && IsAutoEnabled)
                IsAutoEnabled = false;

            UpdateRecommendationText();
        }

        // 整定方法变更
        private void OnTuningMethodChanged(object sender, EventArgs e)
        {
            // 用户手动更改时退出自动模式
            if (!_isApplyingAutoRecommendation && IsAutoEnabled)
                IsAutoEnabled = false;

            UpdateRecommendationText();
        }

        // 自动模式变更
        private void OnAutoCheckChanged(object sender, CheckedChangedEventArgs e)
        {
            IsAutoEnabled = e.Value;
        }
        #endregion

        #region 自动推荐逻辑
        /// <summary>
        /// 应用自动推荐设置
        /// </summary>
        private void ApplyAutoRecommendation()
        {
            try
            {
                _isApplyingAutoRecommendation = true;

                string modelType = ModelPicker.SelectedItem?.ToString();

                // 根据模型类型推荐控制器类型
                string recommendedController = modelType switch
                {
                    "流量" or "液位" => "PI",  // 流量和液位推荐PI
                    _ => "PID"               // 其他推荐PID
                };

                // 根据模型类型推荐整定方法
                string recommendedTuning = modelType switch
                {
                    "温度" => "IMC",
                    "压力" => "Cohen-Coon",
                    "流量" => "CHR-无超调",
                    "液位" => "IMC",
                    _ => "Ziegler-Nichols"
                };

                // 设置控制器类型
                int controllerIndex = ControllerTypes.IndexOf(recommendedController);
                if (controllerIndex >= 0 && controllerIndex != PidtypePicker.SelectedIndex)
                    PidtypePicker.SelectedIndex = controllerIndex;

                // 设置整定方法
                int tuningIndex = TuningMethods.IndexOf(recommendedTuning);
                if (tuningIndex >= 0 && tuningIndex != TuningPicker.SelectedIndex)
                    TuningPicker.SelectedIndex = tuningIndex;
            }
            finally
            {
                _isApplyingAutoRecommendation = false;
            }
        }
        #endregion

        #region 推荐文本更新
        /// <summary>
        /// 更新推荐说明文本
        /// </summary>
        private void UpdateRecommendationText()
        {
            string modelType = ModelPicker.SelectedItem?.ToString();
            string controllerType = PidtypePicker.SelectedItem?.ToString();
            string tuningMethod = TuningPicker.SelectedItem?.ToString();

            // 模型描述
            string modelDesc = modelType switch
            {
                "温度" => "● 温度系统：大惯性系统，响应慢，滞后时间长。适用于加热炉、反应釜等温度控制场景。",
                "压力" => "● 压力系统：中等响应系统，稳定性要求高。适用于容器压力控制、管道压力调节。",
                "流量" => "● 流量系统：快速响应系统，噪声干扰大。适用于液体/气体流量控制。",
                "液位" => "● 液位系统：积分特性系统，需要防饱和处理。适用于水箱、储罐液位控制。",
                _ => ""
            };

            // 控制器类型建议
            string controllerSuggestion = modelType switch
            {
                "温度" or "压力" => "● 控制器建议：推荐使用PID控制（比例-积分-微分）以获得最佳性能",
                "流量" or "液位" => "● 控制器建议：推荐使用PI控制（比例-积分），避免微分项放大噪声",
                _ => ""
            };

            // 整定方法描述
            string tuningDesc = tuningMethod switch
            {
                "Ziegler-Nichols" => "● Ziegler-Nichols：经典整定方法，适用于大多数工业过程\n" +
                                     "  - PID: Kp=1.2*T/(K*L), Ti=2.0*L, Td=0.5*L\n" +
                                     "  - PI: Kp=0.9*T/(K*L), Ti=3.33*L",
                "Cohen-Coon" => "● Cohen-Coon：适用于带显著延迟的一阶系统\n" +
                                "  - PID: Kp=(1/K)*[(T/L)*(4/3+L/(4*T))], Ti=L*(32+6R)/(13+8R), Td=L*4/(11+2R)\n" +
                                "  - PI: Kp=(0.9/K)*(T/L)*(0.9+L/(12*T)), Ti=L*(30+3R)/(9+20R)",
                "IMC" => "● IMC (Internal Model Control)：鲁棒性好，需要λ参数\n" +
                         "  - PID: Kp=(T+0.5L)/(K*(λ+0.5L)), Ti=T+0.5L, Td=(T*L)/(2T+L)\n" +
                         "  - PI: Kp=T/(K*(λ+L)), Ti=T",
                _ => "● " + tuningMethod + "整定方法"
            };

            RecommendationText.Text = $"{modelDesc}\n{controllerSuggestion}\n{tuningDesc}";
        }

        /// <summary>
        /// 设置默认参数值
        /// </summary>
        private void SetDefaultParameters(string modelType)
        {
            switch (modelType)
            {
                case "温度":
                    LEntry.Text = "3.0";   // 延迟时间
                    TEntry.Text = "10.0";  // 时间常数
                    KEntry.Text = "1.0";   // 过程增益
                    LambdaEntry.Text = "3.0"; // IMC参数λ
                    break;
                case "压力":
                    LEntry.Text = "1.0";
                    TEntry.Text = "3.0";
                    KEntry.Text = "1.0";
                    LambdaEntry.Text = "3";
                    break;
                case "流量":
                    LEntry.Text = "0.8";
                    TEntry.Text = "2.0";
                    KEntry.Text = "1.0";
                    LambdaEntry.Text = "3.0";
                    break;
                case "液位":
                    LEntry.Text = "2.5";
                    TEntry.Text = "8.0";
                    KEntry.Text = "1.0";
                    LambdaEntry.Text = "3.0";
                    break;
            }
        }
        #endregion

        #region 核心整定逻辑
        /// <summary>
        /// "自动整定"按钮点击事件
        /// </summary>
        private void OnAutoTuneClicked(object sender, EventArgs e)
        {
            ShowResults = false;
            OnPropertyChanged(nameof(ShowResults));

            // 获取用户选择
            string modelType = ModelPicker.SelectedItem?.ToString();
            string controllerType = PidtypePicker.SelectedItem?.ToString();
            string tuningMethod = TuningPicker.SelectedItem?.ToString();

            // 验证输入参数
            if (!ValidateParameters()) return;

            // 解析参数值
            double L = double.Parse(LEntry.Text);
            double T = double.Parse(TEntry.Text);
            double K = double.Parse(KEntry.Text);
            double lambda = double.TryParse(LambdaEntry.Text, out double val) ? val : GetDefaultLambda(modelType);

            try
            {
                // 核心计算：根据控制器类型选择计算方法
                var (kp, ti, td) = CalculateParameters(
                    controllerType,
                    tuningMethod,
                    L, T, K, lambda
                );

                // 自动模式下的液位系统特殊处理
                if (IsAutoEnabled && modelType == "液位")
                {
                    td = 0; // 强制微分时间为0
                }

                // 验证结果合理性
                if (!ValidateResults(kp, ti, td, controllerType))
                {
                    DisplayAlert("计算结果", "整定参数超出合理范围，建议手动调整或检查输入", "确定");
                    return;
                }

                // 显示结果
                ShowTuningResults(kp, ti, td);
            }
            catch (Exception ex)
            {
                DisplayAlert("计算错误", $"自整定计算失败: {ex.Message}", "确定");
            }
        }

        /// <summary>
        /// 根据控制器类型选择计算方法
        /// </summary>
        private (double kp, double ti, double td) CalculateParameters(
            string controllerType,
            string tuningMethod,
            double L, double T, double K, double lambda)
        {
            // 路由到对应的控制器计算方法
            return controllerType switch
            {
                "P" => CalculateForPController(tuningMethod, L, T, K, lambda),
                "PI" => CalculateForPIController(tuningMethod, L, T, K, lambda),
                //"PD" => CalculateForPDController(tuningMethod, L, T, K, lambda),
                _ => CalculateForPIDController(tuningMethod, L, T, K, lambda) // 默认为PID
            };
        }

        #region P控制器计算
        private (double kp, double ti, double td) CalculateForPController(
            string tuningMethod, double L, double T, double K, double lambda)
        {
            // P控制器只有比例系数，其他参数为0
            return tuningMethod switch
            {
                "Ziegler-Nichols" => (0.3 * T / (K * L), 0, 0),//or？(0.5 * T / (K * L), 0, 0)
                "Cohen-Coon" => (T / (K * L) * (1 + (L / (3 * T))), 0, 0),
                "IMC" => (T / (K * (lambda + L)), 0, 0),// PID,PI 
                "LeastSquares" => (0.9 * T / (K * L), 0, 0),
                "CHR-无超调" => (0.3 * T / (K * L), 0, 0),
                "CHR-20%超调" => (0.7 * T / (K * L), 0, 0),
                _ => (0.5 * T / (K * L), 0, 0) // 默认方法
            };
        }
        #endregion

        #region PI控制器计算
        private (double kp, double ti, double td) CalculateForPIController(
            string tuningMethod, double L, double T, double K, double lambda)
        {
            // PI控制器没有微分项（Td=0）
            return tuningMethod switch
            {
                "Ziegler-Nichols" => (0.9 * T / (K * L), 3.33 * L, 0),
                "Cohen-Coon" => CohenCoonPI(L, T, K),
                "IMC" => ImcPI(L, T, K, lambda),
                "LeastSquares" => (0.6 * T / (K * L), 4.0 * L, 0),
                "CHR-无超调" => (0.35 * T / (K * L), 1.2 * T, 0),
                "CHR-20%超调" => (0.6 * T / (K * L), T, 0),
                _ => (0.9 * T / (K * L), 3.33 * L, 0) // 默认使用Z-N PI
            };
        }

        // Cohen-Coon PI专用计算
        private (double kp, double ti, double td) CohenCoonPI(double L, double T, double K)
        {
            if (L <= 0 || T <= 0 || K <= 0) return (0, 0, 0);
            double R = L / T;
            // double kp = (0.9 / K) * (T / L) * (0.9 + (L / (12 * T)));
            double kp = (1.0 / K) * (0.9 * (T / L) + 0.083333);
            double ti = L * (30 + 3 * R) / (9 + 20 * R);
            return (kp, ti, 0);
        }

        // IMC PI专用计算
        private (double kp, double ti, double td) ImcPI(double L, double T, double K, double lambda)
        {
            lambda = Math.Clamp(lambda, 0.5, 10.0);
            double kp = T / (K * (lambda + L));
            double ti = T;
            return (kp, ti, 0);
        }
        #endregion

        //#region PD控制器计算
        //private (double kp, double ti, double td) CalculateForPDController(
        //    string tuningMethod, double L, double T, double K, double lambda)
        //{
        //    // PD控制器没有积分项（Ti=0）
        //    return tuningMethod switch
        //    {
        //        "Ziegler-Nichols" => (0.8 * T / (K * L), 0, 0.12 * T),
        //        "Cohen-Coon" => (1.24 * T / (K * L), 0, 0.27 * L),
        //        "IMC" => ((T + 0.5 * L) / (K * (lambda + 0.5 * L)), 0, (T * L) / (2 * T + L)),//"IMC"推荐使用pi,pid
        //        _ => (0.8 * T / (K * L), 0, 0.12 * T) // 默认方法
        //    };
        //}
        //#endregion

        #region PID控制器计算
        private (double kp, double ti, double td) CalculateForPIDController(
            string tuningMethod, double L, double T, double K, double lambda)
        {
            // 完整PID计算
            return tuningMethod switch
            {
                "Ziegler-Nichols" => ZieglerNicholsPID(L, T, K),
                "Cohen-Coon" => CohenCoonPID(L, T, K),
                "IMC" => ImcPID(L, T, K, lambda),
                "LeastSquares" => LeastSquaresPID(L, T, K),
                "CHR-无超调" => ChrPID(L, T, K, "NoOvershoot"),
                "CHR-20%超调" => ChrPID(L, T, K, "20Overshoot"),
                _ => ZieglerNicholsPID(L, T, K) // 默认方法
            };
        }

        // Ziegler-Nichols PID计算
        private (double kp, double ti, double td) ZieglerNicholsPID(double L, double T, double K)
        {
            double kp = 1.2 * T / (K * L);
            double ti = 2.0 * L;
            double td = 0.5 * L;
            return (kp, ti, td);
        }

        // Cohen-Coon PID计算
        private (double kp, double ti, double td) CohenCoonPID(double L, double T, double K)
        {
            double R = L / T;
            double kp = (1.0 / K) * ((T / L) * (4.0 / 3.0 + L / (4.0 * T)));
            double ti = L * (32.0 + 6.0 * R) / (13.0 + 8.0 * R);
            double td = L * 4.0 / (11.0 + 2.0 * R);
            return (kp, ti, td);
        }

        // IMC PID计算
        private (double kp, double ti, double td) ImcPID(double L, double T, double K, double lambda)
        {
            lambda = Math.Clamp(lambda, 0.5, 10.0);
            double denominator = K * (lambda + 0.5 * L);
            denominator = Math.Abs(denominator) < 0.001 ? 0.001 : denominator;

            double kp = (T + 0.5 * L) / denominator;
            double ti = T + 0.5 * L;
            double divisor = 2 * T + L;
            double td = Math.Abs(divisor) < 0.001 ? 0 : (T * L) / divisor;
            return (kp, ti, td);
        }

        // 最小二乘整定
        private (double kp, double ti, double td) LeastSquaresPID(double L, double T, double K)
        {
            double kp = 0.9 * T / (K * L);
            double ti = L / 0.3;
            double td = 0.1 * L;
            return (kp, ti, td);
        }

        // CHR整定
        private (double kp, double ti, double td) ChrPID(double L, double T, double K, string mode)
        {
            return mode switch
            {
                "20Overshoot" => (0.95 * T / (K * L), 1.4 * T, 0.47 * L),
                _ => (0.6 * T / (K * L), T, 0.5 * L)
            };
        }
        #endregion
        #endregion

        #region 辅助方法
        /// <summary>
        /// 验证输入参数
        /// </summary>
        private bool ValidateParameters()
        {
            return ValidateInput(LEntry.Text, 0.01, 100, "延迟时间L") &&
                   ValidateInput(TEntry.Text, 0.1, 1000, "时间常数T") &&
                   ValidateInput(KEntry.Text, 0.01, 100, "过程增益K");
        }

        /// <summary>
        /// 验证单个输入值
        /// </summary>
        private bool ValidateInput(string value, double min, double max, string paramName)
        {
            if (!double.TryParse(value, out double num))
            {
                DisplayAlert("输入错误", $"{paramName} 必须为有效数值", "确定");
                return false;
            }

            if (num < min || num > max)
            {
                DisplayAlert("范围错误", $"{paramName} 应在 {min} 到 {max} 之间", "确定");
                return false;
            }

            return true;
        }

        /// <summary>
        /// 验证计算结果
        /// </summary>
        private bool ValidateResults(double kp, double ti, double td, string controllerType)
        {
            // 比例系数必须大于0
            if (kp <= 0) return false;

            // 根据控制器类型验证参数
            return controllerType switch
            {
                "PI" => ti > 0 && td == 0,    // PI：积分时间>0，微分时间=0
                "PD" => ti == 0 && td > 0,    // PD：积分时间=0，微分时间>0
                "P" => ti == 0 && td == 0,    // P：积分和微分时间=0
                _ => ti > 0 && td >= 0        // PID：积分时间>0，微分时间≥0
            };
        }

        /// <summary>
        /// 显示整定结果
        /// </summary>
        private void ShowTuningResults(double kp, double ti, double td)
        {
            KpResult.Text = $"{kp:F4}";
            TiResult.Text = $"{ti:F4}";
            TdResult.Text = $"{td:F4}";

            ShowResults = true;
            OnPropertyChanged(nameof(ShowResults));
        }

        /// <summary>
        /// 获取默认λ值
        /// </summary>
        private double GetDefaultLambda(string modelType)
        {
            return modelType switch
            {
                "温度" => 2.0,
                "压力" => 1.5,
                "流量" => 1.0,
                "液位" => 3.0,
                _ => 2.0
            };
        }
        #endregion
    }
}




// ================= 其他类保持不变 =================




// PID控制器科学增强版
public class PidController
{
    public double Kp { get; set; }
    public double Ti { get; set; }
    public double Td { get; set; }
    public double Setpoint { get; set; }
    public double OutputMin { get; set; } = 0;
    public double OutputMax { get; set; } = 100;

    private double _integral = 0;
    private double _prevError = 0;
    private double _prevMeasurement = 0;
    private double _derivativeFilter = 0; // 微分滤波器状态
    private const double FilterAlpha = 0.2; // 低通滤波系数

    ////专用于电机的变量
    //public bool UseIncremental { get; set; } = false; // 新增：使用增量式
    //// 新增增量式专用状态
    //private double _prevOutput;
    //private double _prev2Error;
    //public double Ki { get; set; }  // ✅ 新增
    //public double Kd { get; set; }  // ✅ 新增

    public PidController(double kp, double ti, double td, double ki = 0, double kd = 0)
    {
        Kp = kp;
        Ti = ti;
        Td = td;
        //Ki = ki;
        //Kd = kd;
    }

    public double Compute(double processValue, double dt)
    {
        //if (UseIncremental)
        //{
        //    return ComputeIncremental(processValue, dt);
        //}
        return ComputePositional(processValue, dt);

    }

    private double ComputePositional(double processValue, double dt)
    {
        double error = Setpoint - processValue;
        double proportional = Kp * error;

        // 积分项（带抗饱和和安全检查）
        if (Ti > 0 && Kp > 0.001)
        {
            _integral += error * dt;

            // 积分限幅（防止积分饱和）
            double maxIntegral = (OutputMax - proportional) * Ti / Kp;
            double minIntegral = (OutputMin - proportional) * Ti / Kp;
            _integral = Math.Clamp(_integral, minIntegral, maxIntegral);
        }
        else
        {
            _integral = 0; // 避免积分饱和
        }

        double integralTerm = (Ti > 0) ? (Kp / Ti) * _integral : 0;

        // 微分项（带低通滤波）
        double derivativeTerm = 0;
        if (Td > 0 && dt > 0)
        {
            double currentDerivative = (processValue - _prevMeasurement) / dt;

            // 一阶低通滤波
            _derivativeFilter = FilterAlpha * currentDerivative +
                              (1 - FilterAlpha) * _derivativeFilter;

            derivativeTerm = -Kp * Td * _derivativeFilter;
        }

        // 计算总输出
        double output = proportional + integralTerm + derivativeTerm;
        output = Math.Clamp(output, OutputMin, OutputMax);

        // 保存状态
        _prevError = error;
        _prevMeasurement = processValue;

        return output;
    }

    //private double ComputeIncremental(double processValue, double dt)
    //{
    //    double error = Setpoint - processValue;

    //    // 增量式PID公式
    //    double deltaP = Kp * (error - _prevError);
    //    double deltaI = Ki * error * dt;
    //    double deltaD = Kd * (error - 2 * _prevError + _prev2Error) / dt;

    //    double deltaOutput = deltaP + deltaI + deltaD;
    //    double output = _prevOutput + deltaOutput;

    //    // 输出限幅
    //    output = Math.Clamp(output, OutputMin, OutputMax);

    //    // 保存状态
    //    _prev2Error = _prevError;
    //    _prevError = error;
    //    _prevOutput = output;

    //    return output;
    //}

    public void Reset()
    {
        _integral = 0;
        _prevError = 0;
        _prevMeasurement = 0;
        _derivativeFilter = 0;
        // 增量式专用状态重置
        //_prevOutput = 0;
        //_prev2Error = 0;
    }
}

/// <summary>
/// PID 整定算法接口
/// </summary>
// PID 整定算法接口
public interface IPidTuner
{
    /// <summary>
    /// 根据过程参数（L：延迟时间，T：时间常数，K：静态增益）整定 PID 参数
    /// </summary>
    (double Kp, double Ti, double Td) Tune(double L, double T, double K = 1.0);
}

// Ziegler-Nichols 阶跃响应整定方法
public class ZieglerNicholsTuner : IPidTuner
{
    public (double Kp, double Ti, double Td) Tune(double L, double T, double K = 1.0)
    {
        double Kp = 1.2 * T / (K * L);
        double Ti = 2 * L;
        double Td = 0.5 * L;
        return (Kp, Ti, Td);
    }
}


// Cohen-Coon 整定方法（更适合带显著延迟的一阶系统）
public class CohenCoonTuner : IPidTuner//工业优化
{
    public (double Kp, double Ti, double Td) Tune(double L, double T, double K = 1.0)
    {
        double R = L / T;  // 计算L/T比值

        // 经典Cohen-Coon公式
        double Kp = (1.0 / K) * ((T / L) * (4.0 / 3.0 + (L) / (4.0 * T)));
        double Ti = L * (32.0 + 6.0 * R) / (13.0 + 8.0 * R);
        double Td = L * 4.0 / (11.0 + 2.0 * R);

        return (Kp, Ti, Td);
    }
}



// IMC (λ 整定) 方法：用户指定 lambda，适用于一阶延迟系统
// 增强的IMC Lambda整定器
public class ImcLambdaTuner : IPidTuner
{
    private double _lambda;

    public ImcLambdaTuner(double lambda)
    {
        _lambda = Math.Clamp(lambda, 0.5, 10.0);
    }

    public (double Kp, double Ti, double Td) Tune(double L, double T, double K = 1.0)
    {
        // 参数校验
        if (K <= 0) K = 1.0;

        double denominator = K * (_lambda + 0.5 * L);
        if (Math.Abs(denominator) < 0.001) denominator = 0.001; // 防除零

        double Kp = (T + 0.5 * L) / denominator;
        double Ti = T + 0.5 * L;

        // 防除零处理
        double divisor = 2 * T + L;
        double Td = (Math.Abs(divisor) < 0.001) ? 0 : (T * L) / divisor;

        return (Kp, Ti, Td);
    }
}


// 最小二乘拟合 + 经验整定（简化版）
public class LeastSquaresTuner : IPidTuner
{
    public (double Kp, double Ti, double Td) Tune(double L, double T, double K = 1.0)
    {
        // 简化拟合整定，适用于线性一阶系统估计后
        double Kp = 0.9 * T / (K * L);
        double Ti = L / 0.3;
        double Td = 0.1 * L;
        return (Kp, Ti, Td);
    }
}


// === CHR 整定相关定义 ===

// CHR 模式枚举：用于选择目标响应类型
public enum ChrMode
{
    PI_NoOvershoot,
    PID_NoOvershoot,
    PID_20Overshoot
}

// CHR 整定器
public class ChrTuner : IPidTuner
{
    private readonly ChrMode mode;

    public ChrTuner(ChrMode mode)
    {
        this.mode = mode;
    }

    public (double Kp, double Ti, double Td) Tune(double L, double T, double K = 1.0)
    {
        double Kp, Ti, Td;
        switch (mode)
        {
            case ChrMode.PI_NoOvershoot:
                Kp = 0.35 * T / (K * L);
                Ti = 1.2 * T;
                Td = 0;
                break;
            case ChrMode.PID_NoOvershoot:
                Kp = 0.6 * T / (K * L);
                Ti = T;
                Td = 0.5 * L;
                break;
            case ChrMode.PID_20Overshoot:
                Kp = 0.95 * T / (K * L);
                Ti = 1.4 * T;
                Td = 0.47 * L;
                break;
            default:
                throw new ArgumentException("不支持的 CHR 模式");
        }
        return (Kp, Ti, Td);
    }
}

// 新增电机专用整定器

/// <summary>
/// 电机速度环-ZN整定器
/// </summary>
public class MotorSpeedZNTuner : IPidTuner
{
    private readonly double _J;     // 转动惯量 (kg·m²)
    private readonly double _Kt;    // 转矩常数 (N·m/A)

    public MotorSpeedZNTuner(double J, double Kt)
    {
        _J = J;
        _Kt = Kt;
    }

    public (double Kp, double Ti, double Td) Tune(double L, double T, double K = 1.0)
    {
        // 电气时间常数 τ = L
        double tau = L;

        // Ziegler-Nichols改进公式
        double Kp = (0.8 * _J) / (_Kt * tau);
        double Ti = 4 * tau;

        return (Kp, Ti, 0); // 速度环通常不需要微分项
    }
}

/// <summary>
/// 电机速度环-IMC整定器
/// </summary>
public class MotorSpeedIMCTuner : IPidTuner
{
    private readonly double _J;     // 转动惯量 (kg·m²)
    private readonly double _Kt;    // 转矩常数 (N·m/A)
    private readonly double _lambda; // 闭环带宽时间常数

    public MotorSpeedIMCTuner(double J, double Kt, double lambda)
    {
        _J = J;
        _Kt = Kt;
        _lambda = Math.Max(lambda, 0.01); // 最小0.01s
    }

    public (double Kp, double Ti, double Td) Tune(double L, double T, double K = 1.0)
    {
        // IMC公式
        double Kp = _J / (_Kt * _lambda);
        double Ti = 4 * _lambda;

        return (Kp, Ti, 0); // 速度环通常不需要微分项
    }
}

/// <summary>
/// 电机电流环整定器
/// </summary>
public class MotorCurrentLoopTuner : IPidTuner
{
    public (double Kp, double Ti, double Td) Tune(double L, double T, double K = 1.0)
    {
        // 假设L=电感Ls, T=电阻Rs
        double Ls = L;
        double Rs = T;

        // 电流环带宽 = 5 * 速度环带宽 (假设速度环带宽50Hz)
        double f_bandwidth = 250; // Hz

        double Kp = Ls * 2 * Math.PI * f_bandwidth;
        double Ti = Rs / (Ls * Math.Pow(2 * Math.PI * f_bandwidth, 2));

        return (Kp, Ti, 0);
    }
}




// === 统一枚举 + 服务类封装 ===

// PID 整定方法枚举，用于统一选择
public enum PidMethod
{
    ZieglerNichols,
    CohenCoon,
    ImcLambda,
    LeastSquares,
    ChrPiNoOvershoot,
    ChrPidNoOvershoot,
    ChrPid20Overshoot,
    MotorSpeedZN,       // 电机速度-ZN
    MotorSpeedIMC,      // 电机速度-IMC
    MotorCurrentLoop    // 电机电流环
}

// 静态服务类：统一封装所有整定器
public static class PidService
{

    /// <summary>
    /// 安全整定PID参数（包含参数校验和特殊处理）
    /// </summary>
    public static (double Kp, double Ti, double Td) SafeAutoTune(
        double L, double T, double K,
        PidMethod method, double lambda,
        string modelType = "",
        double J = 0.02,    
        double Kt = 1.5) 
    {
        // 参数校验和边界处理
        L = Math.Clamp(L, 0.01, 100);
        T = Math.Clamp(T, 0.1, 1000);
        K = Math.Clamp(K, 0.01, 100);
        lambda = Math.Clamp(lambda, 0.5, 10);

        // 特殊模型处理
        //if (modelType == "液位")
        //{
        //    // 液位系统使用PI控制
        //    method = PidMethod.ImcLambda;
        //    var result = AutoTune(L, T, K, method, lambda);
        //    return (result.Kp, result.Ti, 0); // Td=0
        //}
        //if (modelType == "电机速度")
        //{
        //    // 电机速度控制使用增量式PI
        //    method = method == PidMethod.ImcLambda ? PidMethod.MotorSpeedIMC : method;
        //    var result = AutoTune(L, T, K, method, lambda, J, Kt);
        //    return (result.Kp, result.Ti, 0); // Td=0
        //}

        return AutoTune(L, T, K, method, lambda);
    }
    /// <summary>
    /// 自动整定 PID 参数（根据整定法选择合适算法）
    /// </summary>
    /// <param name="L">延迟时间</param>
    /// <param name="T">时间常数</param>
    /// <param name="K">过程增益（默认1）</param>
    /// <param name="method">整定方法</param>
    /// <param name="lambda">仅在 IMC 法中使用</param>
    public static (double Kp, double Ti, double Td) AutoTune(double L, double T, double K = 1.0, PidMethod method = PidMethod.ZieglerNichols, double lambda = 1.0, double J = 0.02,
        double Kt = 1.5) 
    {
        IPidTuner tuner = method switch
        {
            PidMethod.ZieglerNichols => new ZieglerNicholsTuner(),
            PidMethod.CohenCoon => new CohenCoonTuner(),
            PidMethod.ImcLambda => new ImcLambdaTuner(lambda),
            PidMethod.LeastSquares => new LeastSquaresTuner(),
            PidMethod.ChrPiNoOvershoot => new ChrTuner(ChrMode.PI_NoOvershoot),
            PidMethod.ChrPidNoOvershoot => new ChrTuner(ChrMode.PID_NoOvershoot),
            PidMethod.ChrPid20Overshoot => new ChrTuner(ChrMode.PID_20Overshoot),
            PidMethod.MotorSpeedZN => new MotorSpeedZNTuner(J, Kt),
            PidMethod.MotorSpeedIMC => new MotorSpeedIMCTuner(J, Kt, lambda),
            PidMethod.MotorCurrentLoop => new MotorCurrentLoopTuner(),
            _ => throw new ArgumentException("不支持的整定方法")
        };

        return tuner.Tune(L, T, K);
    }

    /// <summary>
    /// 自动整定并创建 PID 控制器实例
    /// </summary>
    public static PidController CreateController(double L, double T, double K = 1.0, PidMethod method = PidMethod.ZieglerNichols, double lambda = 1.0)
    {
        var (kp, ti, td) = AutoTune(L, T, K, method, lambda);
        return new PidController(kp, ti, td);
    }
}


/// <summary>
/// 一阶惯性 + 死区 + 噪声 的过程模型模拟器
/// 模拟工业被控对象（如温度炉、流量管道等）的响应行为
/// </summary>
public class FirstOrderProcessModel
{
    // === 参数属性 ===

    /// <summary>
    /// 增益 G，控制输出 MV 对 PV 的影响程度（单位：1 或其他线性比例）
    /// </summary>
    public double Gain { get; set; } = 1.0;

    /// <summary>
    /// 时间常数 T（单位：秒），越大表示过程越“慢”
    /// </summary>
    public double TimeConstant { get; set; } = 5.0;

    /// <summary>
    /// 死区时间 L（单位：秒），表示响应滞后时间；为 0 表示无死区
    /// </summary>
    public double DeadTime { get; set; } = 0.0;

    /// <summary>
    /// 噪声扰动幅度（单位：与 PV 同维度），用于模拟过程中的自然波动
    /// </summary>
    public double NoiseAmplitude { get; set; } = 0.2;

    // === 状态变量 ===

    /// <summary>
    /// 当前过程值 PV（Process Variable）
    /// </summary>
    public double PV { get; private set; } = 0;

    /// <summary>
    /// 当前控制输出值 MV（由 PID 输出）
    /// </summary>
    public double CurrentMV { get; private set; } = 0;

    private Queue<double> _delayBuffer = new(); // 死区缓存队列
                                                //private double _delayTimer = 0;             // 死区计时器
                                                // private readonly Random _rand = new();      // 随机扰动生成器
    private readonly Random _rand = new();
    private int _delaySteps = 0;


    /// <summary>
    /// 初始化模型，可指定初始 PV
    /// </summary>
    public FirstOrderProcessModel(double initialPV = 0)
    {
        PV = initialPV;
    }

    /// <summary>
    /// 重置模型（清空死区、设置初始 PV）
    /// </summary>
    public void Reset(double initialPV = 0)
    {
        PV = initialPV;
        // _delayTimer = 0;
        //  _delayBuffer.Clear();
        _delayBuffer.Clear();
        CurrentMV = 0;
    }

    /// <summary>
    /// 更新过程状态（每一步调用）
    /// </summary>
    /// <param name="mv">当前控制输出（控制量）</param>
    /// <param name="dt">时间步长（秒）</param>
    /// <returns>新的过程值 PV</returns>
    public double Update(double mv, double dt)
    {
        CurrentMV = mv;

        // 死区时间处理（使用循环队列）
        if (DeadTime > 0)
        {
            // 计算需要存储的步数
            _delaySteps = (int)Math.Ceiling(DeadTime / dt);
            _delaySteps = Math.Max(1, _delaySteps);

            // 确保队列大小合适
            while (_delayBuffer.Count >= _delaySteps)
                _delayBuffer.Dequeue();

            _delayBuffer.Enqueue(mv);

            if (_delayBuffer.Count < _delaySteps)
                return PV;

            mv = _delayBuffer.Dequeue();
        }

        // 一阶过程响应
        double dPV = ((-PV + Gain * mv) / TimeConstant) * dt;

        // 高斯噪声（更符合工业实际）
        double noise = NextGaussian(0, NoiseAmplitude / 2.0);

        // 更新过程值
        PV += dPV + noise;

        return PV;
    }

    // 高斯噪声生成器
    private double NextGaussian(double mean, double stdDev)
    {
        double u1 = 1.0 - _rand.NextDouble();
        double u2 = 1.0 - _rand.NextDouble();
        double randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) *
                               Math.Sin(2.0 * Math.PI * u2);
        return mean + stdDev * randStdNormal;
    }
}


