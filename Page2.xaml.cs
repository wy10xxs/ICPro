using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

namespace MauiApp2.page
{
    public partial class Page2 : ContentPage, INotifyPropertyChanged
    {
        // 绑定气体列表，用于 CollectionView 显示
        public ObservableCollection<Gas> Gases { get; } = new();

        // 通过DllImport调用CoolProp库中的PropsSI函数计算物性
        [DllImport("libCoolProp.so", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        public static extern double PropsSI(string output, string name1, double value1, string name2, double value2, string fluid);

        public Page2()
        {
            InitializeComponent();
            BindingContext = this;
            InitializeGasList();
        }

        /// <summary>
        /// 初始化气体列表，包含气体在CoolProp中的名称及显示名称，同时初始体积分数为0
        /// </summary>
        private void InitializeGasList()
        {
            var gases = new List<Gas>
            {
                new Gas(1, "Air", "干空气"),
                new Gas(2, "Nitrogen", "氮气"),
                new Gas(3, "Oxygen", "氧气"),
                new Gas(4, "Helium", "氦气"),
                new Gas(5, "Hydrogen", "氢气"),
                new Gas(6, "Argon", "氩气"),
                new Gas(7, "CarbonMonoxide", "一氧化碳"),
                new Gas(8, "CarbonDioxide", "二氧化碳"),
                new Gas(9, "HydrogenSulfide", "硫化氢"),
                new Gas(10, "Ammonia", "氨气"),
                new Gas(11, "Methane", "甲烷"),
                new Gas(12, "Ethane", "乙烷"),
                new Gas(13, "Propane", "丙烷"),
                new Gas(14, "nButane", "正丁烷"),
                new Gas(15, "IsoButane", "异丁烷"),
                new Gas(16, "Ethylene", "乙烯"),
                new Gas(17, "Propylene", "丙烯"),
                new Gas(18, "Butene", "丁烯")
            };

            foreach (var gas in gases)
            {
                Gases.Add(gas);
            }
        }

        /// <summary>
        /// “开始计算”按钮点击事件，校验输入后进行计算
        /// </summary>
        private async void OnCalculateClicked(object sender, EventArgs e)
        {
            try
            {
                if (!ValidateInputs(out double tempC, out double pressureMPa, out double humidity))
                    return;

                await CalculateProperties(tempC, pressureMPa, humidity);
            }
            catch (Exception ex)
            {
                await DisplayAlert("错误", $"计算失败: {ex.Message}", "确定");
            }
        }

        /// <summary>
        /// 校验温度、压力、湿度和气体体积分数输入
        /// 温度（单位°C）、压力（单位MPa）、湿度（0-100%）均应合法，
        /// 同时所有气体的体积分数之和必须为100%
        /// </summary>
        private bool ValidateInputs(out double temp, out double pressure, out double humidity)
        {
            temp = pressure = humidity = 0;

            if (!double.TryParse(TemperatureEntry.Text, out temp))
            {
                DisplayAlert("错误", "无效的温度输入", "确定");
                return false;
            }

            if (!double.TryParse(PressureEntry.Text, out pressure) || pressure <= 0)
            {
                DisplayAlert("错误", "压力必须大于0", "确定");
                return false;
            }

            if (!double.TryParse(HumidityEntry.Text, out humidity) || humidity < 0 || humidity > 100)
            {
                DisplayAlert("错误", "湿度应在0-100之间", "确定");
                return false;
            }

            // 检查所有气体的体积分数之和是否为100%
            if (Gases.Sum(g => g.Volume) != 100)
            {
                DisplayAlert("错误", "体积分数总和必须为100%", "确定");
                return false;
            }

            return true;
        }

        /// <summary>
        /// 根据输入的温度（°C）、压力（MPa）和相对湿度（%）计算混合气体的物性
        /// 包括混合密度、混合粘度、等熵指数和压缩因子
        /// </summary>
        private double pWaterVapor = 0; // 水蒸气分压
        private async Task CalculateProperties(double tempC, double pressureMPa, double humidity)
        {
            // 单位转换
            double tempK = tempC + 273.15;         // 温度转换为K
            double pressurePa = pressureMPa * 1e6;   // 压力转换为Pa
            double humidityRatio = humidity / 100;   // 湿度转换为0-1之间
            
            // 计算水蒸气的物性（若湿度大于0，则计算水的物性作为水蒸气的近似）
            GasProperties waterProps = new GasProperties();
            if (humidityRatio > 0)
            {
                double psat_Pa = PropsSI("P", "T", tempK, "Q", 1, "Water");// 饱和蒸汽压（单位：Pa）   
                pWaterVapor = humidityRatio * psat_Pa; // 水蒸气分压=相对湿度*饱和蒸汽压

                waterProps = await GetGasProperties("Water", tempK, pWaterVapor);
               // Console.WriteLine($"tempK: {tempK}, psat: {psat_Pa}, pWaterVapor: {pWaterVapor}");

            }

            // 对于每个干气体，调用 CoolProp 计算各自的物性
            foreach (var gas in Gases)
            {
                var props = await GetGasProperties(gas.Name, tempK, pressurePa);
                gas.UpdateProperties(props);
            }

            // 计算混合物的属性
            // 第一步：计算水蒸气体积分数 yv
            // 否则视为0，不参与混合物计算
            //double yv = humidityRatio;
            double yv = pWaterVapor / pressurePa;
            // 第二步：干气体体积分数 yd = 1 - yv
            double yd = 1 - yv;

            // 初始化混合物属性累加器
            // 初始化混合物属性累加器（按体积分数加权）
            double mixtureDensity = 0;
            double mixtureViscosity = 0;
            double mixtureIsentropicExponent = 0;
            double mixtureCompressibilityFactor = 0;
            double mixtureEnthalpy = 0;
            double mixtureEntropy = 0;
            double mixtureSpeedOfSound = 0;
            double mixtureMolecularWeight = 0;
            double mixtureGasConstant = 0;

            foreach (var gas in Gases)
            {
                double fraction = (gas.Volume / 100) * yd;
                mixtureDensity += fraction * gas.Density;
                mixtureViscosity += fraction * gas.Viscosity;
                mixtureIsentropicExponent += fraction * gas.IsentropicExponent;
                mixtureCompressibilityFactor += fraction * gas.CompressibilityFactor;
                  mixtureEnthalpy += fraction * gas.Enthalpy;
                mixtureEntropy += fraction * gas.Entropy; 
                mixtureMolecularWeight += fraction * gas.MolecularWeight;
                mixtureGasConstant += fraction * gas.GasConstant;
            }

            // 累加水蒸气贡献
            mixtureDensity += yv * waterProps.Density;
            mixtureViscosity += yv * waterProps.Viscosity;
            mixtureIsentropicExponent += yv * waterProps.IsentropicExponent;
            mixtureCompressibilityFactor += yv * waterProps.CompressibilityFactor;
            mixtureEnthalpy += yv * waterProps.Enthalpy;
            mixtureEntropy += yv * waterProps.Entropy;
            mixtureMolecularWeight += yv * waterProps.MolecularWeight;
            mixtureGasConstant += yv * waterProps.GasConstant;

            // 更新 UI 显示计算结果
            UpdateResults(new MixtureProperties
            {
                Density = mixtureDensity,
                Viscosity = mixtureViscosity,
                IsentropicExponent = mixtureIsentropicExponent,
                CompressibilityFactor = mixtureCompressibilityFactor,
                 Enthalpy = mixtureEnthalpy,
                Entropy = mixtureEntropy,
                SpeedOfSound = mixtureSpeedOfSound,
                MolecularWeight = mixtureMolecularWeight,
                GasConstant = mixtureGasConstant
            });
        }

        /// <summary>
        /// 异步调用 CoolProp 计算单一气体（或水）的物性，包括：
        /// - 密度 (D)
        /// - 动力粘度 (VISCOSITY)（单位转换为 mPa·s）
        /// - 比热 (Cpmass, Cvmass) 并计算等熵指数 γ = Cp/Cv
        /// - 压缩因子 (Z)
        /// - 比焓 (Hmass)
        /// - 比熵 (Smass)
        /// - 分子量 (MOLARMASS)
        /// - 气体常数 (GAS_CONSTANT)
        /// </summary>
        private async Task<GasProperties> GetGasProperties(string fluid, double tempK, double pressurePa)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // 对于水直接使用 "Water"，其他气体使用 HEOS 前缀
                    string fluidName = fluid.Equals("Water", StringComparison.OrdinalIgnoreCase)
                                        ? "Water" : "HEOS::" + fluid;
                    Console.WriteLine($"Using fluid name: {fluidName} for T={tempK}, P={pressurePa}");

                    double density = PropsSI("D", "T", tempK, "P", pressurePa, fluidName);
                    double viscosity = PropsSI("VISCOSITY", "T", tempK, "P", pressurePa, fluidName) * 1000;
                    double cp = PropsSI("Cpmass", "T", tempK, "P", pressurePa, fluidName);
                    double cv = PropsSI("Cvmass", "T", tempK, "P", pressurePa, fluidName);
                    double gamma = (Math.Abs(cv) < 1e-6) ? 1.0 : cp / cv;
                    double compressibility = PropsSI("Z", "T", tempK, "P", pressurePa, fluidName);


                    double enthalpy = PropsSI("Hmass", "T", tempK, "P", pressurePa, fluidName);
                    double entropy = PropsSI("Smass", "T", tempK, "P", pressurePa, fluidName);
                    double speedOfSound = PropsSI("A", "T", tempK, "P", pressurePa, fluidName);
                    double molecularWeight = PropsSI("MOLARMASS", "T", tempK, "P", pressurePa, fluidName);
                    double gasConstant = PropsSI("GAS_CONSTANT", "T", tempK, "P", pressurePa, fluidName);

                    // 检查各项是否有效（NaN 或 Infinity），并对特定流体做 fallback
                    bool invalidViscosity = double.IsNaN(viscosity) || double.IsInfinity(viscosity);
                    bool invalidCp = double.IsNaN(cp) || double.IsInfinity(cp);
                    bool invalidCv = double.IsNaN(cv) || double.IsInfinity(cv);
                    bool invalidGamma = double.IsNaN(gamma) || double.IsInfinity(gamma);
                    bool invalidCompressibility = double.IsNaN(compressibility) || double.IsInfinity(compressibility);
                    // 检查新增属性是否有效，若无效则赋予默认值（默认值仅供参考）
                

                     if (fluid.Equals("CarbonMonoxide", StringComparison.OrdinalIgnoreCase) && invalidViscosity)
                    {
                        Console.WriteLine("CarbonMonoxide viscosity fallback triggered.");
                        viscosity = 0.017;
                    }
                    else if (fluid.Equals("Ethylene", StringComparison.OrdinalIgnoreCase) && invalidViscosity)
                    {
                        Console.WriteLine("Ethylene viscosity fallback triggered.");
                        viscosity = 0.010;
                    }
                    else if (fluid.Equals("Butene", StringComparison.OrdinalIgnoreCase) && invalidViscosity)
                    {
                        Console.WriteLine("Butene viscosity fallback triggered.");
                        viscosity = 0.009;
                    }

                    Console.WriteLine($"{fluidName}: D={density}, Viscosity={viscosity}, Cp={cp}, Cv={cv}, Gamma={gamma}, Z={compressibility},, H={enthalpy}, S={entropy}, A={speedOfSound}, MW={molecularWeight}, R={gasConstant}");

                    return new GasProperties
                    {
                        Density = density,
                        Viscosity = viscosity,
                        IsentropicExponent = gamma,
                        CompressibilityFactor = compressibility,
                        Enthalpy = enthalpy,
                        Entropy = entropy,
                        SpeedOfSound = speedOfSound,
                        MolecularWeight = molecularWeight,
                        GasConstant = gasConstant
                    };
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"查询 {fluid} 失败: {ex}");
                    return new GasProperties();
                }
            });
        }

        /// <summary>
        /// 将计算得到的混合物属性更新到界面对应的 Label 上
        /// </summary>
        private void UpdateResults(MixtureProperties mixture)
        {
            DensityLabel.Text = mixture.Density.ToString("F6");
            ViscosityLabel.Text = mixture.Viscosity.ToString("F6");
            IsentropicLabel.Text = mixture.IsentropicExponent.ToString("F6");
            CompressibilityLabel.Text = mixture.CompressibilityFactor.ToString("F6");
            EnthalpyLabel.Text = mixture.Enthalpy.ToString("F6");
            EntropyLabel.Text = mixture.Entropy.ToString("F6");
            MolecularWeightLabel.Text = mixture.MolecularWeight.ToString("F6");
            GasConstantLabel.Text = mixture.GasConstant.ToString("F6");
        }

        public event PropertyChangedEventHandler PropertyChanged;
             protected override void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// 气体类，用于绑定到前端 CollectionView 显示
    /// 包含 CoolProp 中使用的名称、显示名称、体积分数以及计算得到的物性参数
    /// </summary>
    public class Gas : INotifyPropertyChanged
    {
        public int Index { get; }
        public string Name { get; }   // CoolProp 调用时使用的名称
        public string Name1 { get; }  // 显示名称

        private double _volume;
        /// <summary>
        /// 体积分数，输入范围 0-100，所有气体体积分数总和必须为 100%
        /// </summary>
        public double Volume
        {
            get => _volume;
            set
            {
                if (SetField(ref _volume, value))
                    OnPropertyChanged(nameof(Volume));
            }
        }

        public double Density { get; set; }
        public double Viscosity { get; set; }
        public double IsentropicExponent { get; set; }
        public double CompressibilityFactor { get; set; }
        public double ThermalConductivity { get; set; }
        public double Enthalpy { get; set; }
        public double Entropy { get; set; }
        public double MolecularWeight { get; set; }
        public double GasConstant { get; set; }

        public Gas(int index, string name, string name1)
        {
            Index = index;
            Name = name;
            Name1 = name1;
            Volume = 0; // 默认体积分数初始化为 0
        }

        /// <summary>
        /// 更新当前气体的物性参数
        /// </summary>
        public void UpdateProperties(GasProperties props)
        {
            Density = props.Density;
            Viscosity = props.Viscosity;
            IsentropicExponent = props.IsentropicExponent;
            CompressibilityFactor = props.CompressibilityFactor;
            ThermalConductivity = props.ThermalConductivity;
            Enthalpy = props.Enthalpy;
            Entropy = props.Entropy; 
            MolecularWeight = props.MolecularWeight;
            GasConstant = props.GasConstant;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        protected bool SetField<T>(ref T field, T value, [CallerMemberName] string propertyName = "")
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }

    /// <summary>
    /// 定义单一气体的物性参数结构
    /// </summary>
    public class GasProperties
    {
        public double Density { get; set; }                // 密度 (kg/m³)
        public double Viscosity { get; set; }              // 动力粘度 (mPa·s)
        public double IsentropicExponent { get; set; }      // 等熵指数 (Cp/Cv)
        public double CompressibilityFactor { get; set; }   // 压缩因子 (Z)
        public double ThermalConductivity { get; set; }     // 热导率 (W/m·K)
        public double Enthalpy { get; set; }                // 比焓 (J/kg)
        public double Entropy { get; set; }                 // 比熵 (J/kg·K)
        public double SpeedOfSound { get; set; }            // 声速 (m/s)
        public double MolecularWeight { get; set; }         // 分子量 (kg/mol)
        public double GasConstant { get; set; }             // 气体常数 (J/kg·K)
    }

    /// <summary>
    /// 定义混合气体的整体物性参数结构
    /// </summary>
    public class MixtureProperties
    {
        public double Density { get; set; }
        public double Viscosity { get; set; }
        public double IsentropicExponent { get; set; }
        public double CompressibilityFactor { get; set; }
        public double ThermalConductivity { get; set; }
        public double Enthalpy { get; set; }
        public double Entropy { get; set; }
        public double SpeedOfSound { get; set; }
        public double MolecularWeight { get; set; }
        public double GasConstant { get; set; }
    }
}
