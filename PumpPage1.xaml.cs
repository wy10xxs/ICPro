using System;
using Microsoft.Maui.Controls;

namespace MauiApp2.page
{
    public partial class PumpPage1 : ContentPage
    {
        // 输入参数
        private double _flowRate = 100;         // m³/h
        private double _head = 20;              // m
        private double _density = 1000;         // kg/m³
        private double _pumpEfficiency = 75;    // %
        private double _motorEfficiency = 95;   // %
        private double _safetyFactor = 1.1;     // 安全系数
        private int _parallelFactor = 1;        // 并联系数 (整数)
        private double _inputMotorPower = 10;   // kW (用于反向计算)

        // 计算模式
        private bool _isPowerCalculationMode = true;

        public PumpPage1()
        {
            InitializeComponent();
            SetupInitialValues();
        }

        private void SetupInitialValues()
        {
            // 设置初始值
            FlowRateEntry.Text = _flowRate.ToString("F2");
            HeadEntry.Text = _head.ToString("F2");
            DensityEntry.Text = _density.ToString("F2");
            PumpEfficiencyEntry.Text = _pumpEfficiency.ToString("F2");
            MotorEfficiencyEntry.Text = _motorEfficiency.ToString("F2");
            SafetyFactorEntry.Text = _safetyFactor.ToString("F2");
            ParallelFactorEntry.Text = _parallelFactor.ToString();
            MotorPowerEntry.Text = _inputMotorPower.ToString("F2");

            // 默认显示功率计算模式
            SetCalculationMode(true);
        }

        private void OnCalculateClicked(object sender, EventArgs e)
        {
            if (_isPowerCalculationMode)
            {
                CalculatePower();
            }
            else
            {
                CalculateFlow();
            }
        }

        private void OnModeChanged(object sender, EventArgs e)
        {
            if (sender == PowerModeRadioButton)
            {
                SetCalculationMode(true);
            }
            else if (sender == FlowModeRadioButton)
            {
                SetCalculationMode(false);
            }
        }

        private void SetCalculationMode(bool isPowerMode)
        {
            _isPowerCalculationMode = isPowerMode;

            // 更新UI显示
            FlowInputGrid.IsVisible = isPowerMode;
            MotorPowerInputGrid.IsVisible = !isPowerMode;
            PowerResultsGrid.IsVisible = isPowerMode;
            FlowResultGrid.IsVisible = !isPowerMode;
        }

        private bool TryParseCommonInputs()
        {
            // 尝试解析通用输入
            bool success = double.TryParse(HeadEntry.Text, out _head)
                          && double.TryParse(DensityEntry.Text, out _density)
                          && double.TryParse(PumpEfficiencyEntry.Text, out _pumpEfficiency)
                          && double.TryParse(MotorEfficiencyEntry.Text, out _motorEfficiency)
                          && double.TryParse(SafetyFactorEntry.Text, out _safetyFactor);

            // 验证范围
            if (success)
            {
                _pumpEfficiency = Math.Clamp(_pumpEfficiency, 10, 95);
                _motorEfficiency = Math.Clamp(_motorEfficiency, 80, 98);
                _safetyFactor = Math.Clamp(_safetyFactor, 1.0, 1.5);
            }

            return success;
        }

        private bool ValidateParallelFactor()
        {
            // 解析并验证并联系数
            if (!int.TryParse(ParallelFactorEntry.Text, out int factor))
            {
                DisplayAlert("输入错误", "并联系数必须是整数", "确定");
                return false;
            }

            if (factor < 1 || factor > 4)
            {
                DisplayAlert("输入错误", "并联系数必须在1-4范围内", "确定");
                return false;
            }

            _parallelFactor = factor;
            return true;
        }

        private void CalculatePower()
        {
            // 解析通用输入
            if (!TryParseCommonInputs())
            {
                DisplayAlert("输入错误", "请输入有效的通用参数值", "确定");
                return;
            }

            // 验证并联系数
            if (!ValidateParallelFactor())
            {
                return;
            }

            // 解析流量输入
            if (!double.TryParse(FlowRateEntry.Text, out _flowRate))
            {
                DisplayAlert("输入错误", "请输入有效的流量值", "确定");
                return;
            }

            // 验证输入有效性
            if (_pumpEfficiency <= 0 || _motorEfficiency <= 0 ||
                _density <= 0 || _flowRate <= 0 || _head <= 0)
            {
                DisplayAlert("输入错误", "参数值必须大于零", "确定");
                return;
            }

            // 转换为计算所需单位
            double flowRateM3s = _flowRate / 3600;  // m³/h → m³/s
            double pumpEfficiencyDecimal = _pumpEfficiency / 100.0;
            double motorEfficiencyDecimal = _motorEfficiency / 100.0;

            // 计算轴功率 (kW)
            double shaftPower = (_density * 9.8 * flowRateM3s * _head) /
                              (pumpEfficiencyDecimal * 1000);

            // 计算电机功率 (kW)
            double motorPower = (shaftPower * _safetyFactor) /
                              (_parallelFactor * motorEfficiencyDecimal);

            // 更新结果
            ShaftPowerLabel.Text = shaftPower.ToString("F2");
            MotorPowerLabel.Text = motorPower.ToString("F2");
        }

        private void CalculateFlow()
        {
            // 解析通用输入
            if (!TryParseCommonInputs())
            {
                DisplayAlert("输入错误", "请输入有效的通用参数值", "确定");
                return;
            }

            // 验证并联系数
            if (!ValidateParallelFactor())
            {
                return;
            }

            // 解析电机功率输入
            if (!double.TryParse(MotorPowerEntry.Text, out _inputMotorPower))
            {
                DisplayAlert("输入错误", "请输入有效的电机功率值", "确定");
                return;
            }

            // 验证输入有效性
            if (_pumpEfficiency <= 0 || _motorEfficiency <= 0 ||
                _density <= 0 || _head <= 0 || _inputMotorPower <= 0)
            {
                DisplayAlert("输入错误", "参数值必须大于零", "确定");
                return;
            }

            // 转换为计算所需单位
            double pumpEfficiencyDecimal = _pumpEfficiency / 100.0;
            double motorEfficiencyDecimal = _motorEfficiency / 100.0;

            // 计算轴功率 (kW)
            double shaftPower = _inputMotorPower * _parallelFactor *
                              motorEfficiencyDecimal / _safetyFactor;

            // 计算流量 (m³/s)
            double flowRateM3s = (shaftPower * pumpEfficiencyDecimal * 1000) /
                               (_density * 9.8 * _head);

            // 转换为 m³/h
            double flowRateM3h = flowRateM3s * 3600;

            // 更新结果
            ShaftPowerLabel.Text = shaftPower.ToString("F2");
            CalculatedFlowLabel.Text = flowRateM3h.ToString("F2");
        }


        // 在PumpPage1.xaml.cs中添加

        // 显示帮助文档
        private async void OnHelpClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new HelpPage());
        }
    }
}