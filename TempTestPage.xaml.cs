using Microsoft.Maui.Graphics;
using System.Collections.ObjectModel;
using MauiApp2.page.Drawing;
using System.Collections.Generic;

namespace MauiApp2.page
{
    public partial class TempTestPage : ContentPage
    {
        // 热电偶类型映射字典
        private static readonly Dictionary<string, string> ThermoTypeMapping = new Dictionary<string, string>
        {
            {"K型 (镍铬-镍硅)", "K"},
            {"J型 (铁-康铜)", "J"},
            {"T型 (铜-康铜)", "T"},
            {"E型 (镍铬-康铜)", "E"},
            {"S型 (铂铑10-铂)", "S"},
            {"R型 (铂铑13-铂)", "R"},
            {"B型 (铂铑30-铂铑6)", "B"},
            {"N型 (镍铬硅-镍硅)", "N"}
        };

        // 补偿导线类型映射字典
        private static readonly Dictionary<string, string> CompWireTypeMapping = new Dictionary<string, string>
        {
            {"K型补偿导线", "K"},
            {"S型补偿导线", "S"},
            {"B型补偿导线", "B"},
            {"R型补偿导线", "R"},
            {"T型补偿导线", "T"},
            {"E型补偿导线", "E"},
            {"J型补偿导线", "J"},
            {"N型补偿导线", "N"},
            {"铜导线", "Cu"}
        };

        public static ObservableCollection<string> ThermoTypes { get; } = new()
        {
            "K型 (镍铬-镍硅)", "J型 (铁-康铜)", "T型 (铜-康铜)",
            "E型 (镍铬-康铜)", "S型 (铂铑10-铂)", "R型 (铂铑13-铂)",
            "B型 (铂铑30-铂铑6)", "N型 (镍铬硅-镍硅)"
        };

        // 补偿导线类型
        public static ObservableCollection<string> CompWireTypes { get; } = new()
        {
            "K型补偿导线", "S型补偿导线", "B型补偿导线",
            "R型补偿导线", "T型补偿导线", "E型补偿导线",
            "J型补偿导线", "N型补偿导线", "铜导线"
        };

        // 接线方式选项
        public static ObservableCollection<string> WiringTypes { get; } = new()
        {
            "正常连接","接线盒处极性接反", "仪表处极性接反", "两端极性接反"
        };

        public TempTestPage()
        {
            InitializeComponent();
            Calculate();
        }

        private void OnParameterChanged(object sender, EventArgs e)
        {
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(100), () =>
            {
                Calculate();
            });
        }

        private void OnCompensationChanged(object sender, CheckedChangedEventArgs e)
        {
            Calculate();
        }

        private void Calculate()
        {
            // 获取输入值
            double hotTemp = HotTempSlider.Value;
            double coldTemp1 = ColdTemp1Slider.Value;
            double coldTemp2 = ColdTemp2Slider.Value;
            bool isCompensated = CompensationCheckBox.IsChecked;

            // 使用映射字典获取热电偶类型代码
            string displayType = ThermoTypePicker.SelectedItem?.ToString() ?? "K型 (镍铬-镍硅)";
            string thermoType = ThermoTypeMapping.ContainsKey(displayType) ?
                                ThermoTypeMapping[displayType] : "K";

            // 获取补偿导线类型
            string compWireDisplay = CompWireTypePicker.SelectedItem?.ToString() ?? "K型补偿导线";
            string compWireType = CompWireTypeMapping.ContainsKey(compWireDisplay) ?
                                  CompWireTypeMapping[compWireDisplay] : "Cu";

            string wiringType = WiringTypePicker.SelectedItem?.ToString() ?? "接线盒处极性接反";

            // 计算0°C冷端参考下的EMF
            double E_hot_0 = SensorMath.Thermocouple_TempToMv(thermoType, hotTemp);
            double E_junc1_0 = SensorMath.Thermocouple_TempToMv(thermoType, coldTemp1);
            double E_junc2_0 = SensorMath.Thermocouple_TempToMv(thermoType, coldTemp2);

            // 1. 计算V1 (热电偶部分：热端到J1)
            double V1_calc = E_hot_0 - E_junc1_0;
            if (wiringType == "接线盒处极性接反" || wiringType == "两端极性接反")
            {
                V1_calc = -V1_calc;
            }

            // 2. 计算V2 (补偿导线部分：J1到J2)
            double V2_calc = 0;

            // 检查补偿导线是否正确
            bool isCorrectWire = compWireType == thermoType;

            if (compWireType != "Cu") // 补偿导线
            {
                // 使用用户选择的补偿导线类型计算
                double comp_E_junc1 = SensorMath.Thermocouple_TempToMv(compWireType, coldTemp1);
                double comp_E_junc2 = SensorMath.Thermocouple_TempToMv(compWireType, coldTemp2);

                V2_calc = comp_E_junc1 - comp_E_junc2;
            }
            else // 铜导线
            {
                V2_calc = 0;
            }

            // 处理极性接反
            if (wiringType == "两端极性接反")
            {
                V2_calc = -V2_calc;
            }

            // 计算仪表理论接收的总电压
            double V_meter_calculated = V1_calc + V2_calc;

            // 如果是仪表处极性接反，则总电压反向
            if (wiringType == "仪表处极性接反")
            {
                V_meter_calculated = -V_meter_calculated;
            }
            DiagramView.MeterVoltage = V_meter_calculated;//仪表显示电压（真实测量电压）

            // 计算测量温度 (根据补偿开关状态)
            double T_measured, T_uncompensated;
            bool PorN = true;
            if (isCompensated)
            {
                // 开启补偿：使用冷端补偿后的温度
                double measuredEMF_compensated = V_meter_calculated + E_junc2_0;
                if (measuredEMF_compensated<0) { PorN = false;  }
                measuredEMF_compensated = Math.Abs(measuredEMF_compensated);//如果为负数，修正为正数，只用来修正计算
                T_measured = SensorMath.Thermocouple_MvToTemp(thermoType, measuredEMF_compensated);
            }
            else
            {
                if (V_meter_calculated<0) { PorN = false; }
                V_meter_calculated = Math.Abs(V_meter_calculated);//如果为负数，修正为正数，只是用来显示
                // 未开启补偿：直接转换电压为温度
                T_measured = SensorMath.Thermocouple_MvToTemp(thermoType, V_meter_calculated);
            }

            // 计算无补偿温度（始终显示）
            T_uncompensated = SensorMath.Thermocouple_MvToTemp(thermoType, V_meter_calculated);


            // 更新UI显示
            if (!PorN)
            { MeasuredTempLabel.Text = $"{T_measured:F1}°C--修正"; }
           else { MeasuredTempLabel.Text = $"{T_measured:F1}°C"; }

            //UncompensatedTempLabel.Text = $"无补偿温度: {T_uncompensated:F1}°C";

            double errorValue = T_measured - hotTemp;
            double errorPercent = (hotTemp != 0) ? (errorValue / hotTemp * 100) : 0;
            ErrorLabel.Text = $"{(errorValue >= 0 ? "+" : "")}{errorValue:F1}°C ({errorPercent:F2}%)";

            // 更新DiagramView的属性
            DiagramView.E = E_hot_0;
            DiagramView.HotTemp = hotTemp;
            DiagramView.ColdTemp1 = coldTemp1;
            DiagramView.ColdTemp2 = coldTemp2;
            DiagramView.WiringType = wiringType;
            DiagramView.CompWireType = compWireDisplay; // 使用显示名称
            DiagramView.IsCorrectWire = isCorrectWire;
            DiagramView.E1 = V1_calc;
          

            DiagramView.Invalidate();
        }
    }
}