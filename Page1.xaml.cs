using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Maui.Controls;


namespace MauiApp2.page;

public partial class Page1 : ContentPage
{
    // 流体名单
    public static string[] fluids =
    {
        "R236EA","R116","DiethylEther","MDM","n-Nonane","EthyleneOxide","p-Xylene",
        "Ethylene","CycloHexane","R1234ze(E)","SES36","R40","D5","R134a","DimethylCarbonate",
        "n-Decane","D4","Krypton","CarbonDioxide","Propylene","R245ca","SulfurHexafluoride",
        "R114","Cyclopentane","R23","IsoButene","n-Heptane","n-Undecane","Isohexane",
        "n-Propane","R32","R41","MethylLinoleate","OrthoDeuterium","Argon","HFE143m",
        "Dichloroethane","R141b","HeavyWater","CarbonylSulfide","n-Butane","MethylStearate",
        "Ethane","Ethanol","MM","Neopentane","R227EA","R152A","Methanol","R13I1",
        "NitrousOxide","R22","m-Xylene","MD4M","ParaDeuterium","Neon","RC318",
        "IsoButane","MD3M","Methane","HydrogenSulfide","Propyne","R123","R236FA",
        "Fluorine","SulfurDioxide","R115","Deuterium","1-Butene","R124","R161",
        "EthylBenzene","D6","R13","n-Pentane","cis-2-Butene","ParaHydrogen","R113",
        "R507A","R404A","CarbonMonoxide","R21","R1243zf","MethylOleate","R365MFC",
        "Acetone","MethylLinolenate","n-Hexane","OrthoHydrogen","Ammonia","Benzene",
        "Air","Oxygen","n-Octane","R125","R245fa","R407C","MethylPalmitate",
        "DimethylEther","R14","HydrogenChloride","R11","MD2M","R12","Isopentane",
        "R1234yf","Xenon","Novec649","R143a","R1233zd(E)","o-Xylene","R218","R410A",
        "Hydrogen","Water","R142b","Toluene","Helium","trans-2-Butene","CycloPropane",
        "R1336MZZE","Nitrogen","R1234ze(Z)","n-Dodecane"
    };
    public Page1()
	{
        InitializeComponent();
    
        LoadFluids();
    }

    private void LoadFluids()
    {
        FluidPicker.Items.Clear();
        //foreach (var fluid in fluids)
        //{
        //    FluidPicker.Items.Add(_showChinese ? GetChineseName(fluid) : fluid);
        //}
        foreach (var fluid in fluids)
        {
            FluidPicker.Items.Add(fluid);
        }
    }
    private void OnQueryClicked(object sender, EventArgs e)
    {
        string? selectedFluid = FluidPicker.SelectedItem as string;
        //string? selectedFluid = GetSelectedEnglishName();
        if (string.IsNullOrEmpty(selectedFluid))
        {
            DisplayAlert("错误", "请选择一个流体", "确定");

            //ResultLabel.Text = "请选择一个流体";
            return;
        }

        // 获取前端用户输入的 温度 (°C) 和 压力 (MPa)
        if (!double.TryParse(TemperatureEntry.Text, out double tempCelsius) ||
            !double.TryParse(PressureEntry.Text, out double pressureMPa))
        {

            DisplayAlert("错误", "请输入有效的温度 (°C) 和压力 (MPa", "确定");
            //ResultLabel.Text = "请输入有效的温度 (°C) 和压力 (MPa)";
            return;
        }

        // **转换单位**
        double tempKelvin = tempCelsius + 273.15;  // °C → K
        double pressurePa = pressureMPa * 1e6;     // MPa → Pa

        // 物性参数映射：英文 -> 中文
        var propertyMap = new Dictionary<string, (string Name, string Unit)>()
{
    // 基础热力学参数
    { "T", ("温度", "°C") },
    { "P", ("压力", "MPa") },
    { "D", ("密度", "kg/m?") },
    { "Q", ("相态质量", "") },       // 0=液相, 1=气相
    { "H", ("比焓", "kJ/kg") },
    { "S", ("比熵", "kJ/(kg·K)") },
    { "U", ("比内能", "kJ/kg") },
    { "A", ("声速", "m/s") },
    { "G", ("等熵指数", "") },      // 也称绝热指数
  
    
    
    // 热容相关
    { "C", ("定压比热容", "kJ/(kg·K)") },
    { "CVMASS", ("定容比热容", "kJ/(kg·K)") },
    { "CP0MASS", ("理想气体定压比热容", "kJ/(kg·K)") },
    
    // 输运性质
    { "VISCOSITY", ("动力粘度", "mPa·s") },
    { "CONDUCTIVITY", ("热导率", "W/(m·K)") },
    { "PRANDTL", ("普朗特数", "") },
    { "SURFACE_TENSION", ("表面张力", "N/m") },
    
    // 状态方程参数
    { "Z", ("压缩因子", "") },
    { "ACENTRIC", ("偏心因子", "") },
    { "DIPOLE_MOMENT", ("偶极矩", "C·m") },
    
    // 相变相关
    { "PCRIT", ("临界压力Pc", "Pa") },
    { "TCRIT", ("临界温度", "°C") },
    { "RHOCRIT", ("临界密度", "kg/m?") },
    { "PTRIPLE", ("三相点压力", "kPa") },
    { "TTRIPLE", ("三相点温度", "°C") },
  
    // 衍生参数
    { "F", ("亥姆霍兹自由能", "kJ/kg") },
    { "GIBBS", ("吉布斯自由能", "kJ/kg") },
    { "HELMHOLTZMASS", ("质量亥姆霍兹自由能", "kJ/kg") },
    
    // 传输扩展
    { "ISOTHERMAL_COMPRESSIBILITY", ("等温压缩率", "1/MPa") },
    { "VOLUME_EXPANSION_COEFFICIENT", ("体积膨胀系数", "1/K") },
    { "JT", ("焦耳-汤姆逊系数", "K/MPa") },
    
    // 特殊属性
    { "M", ("摩尔质量", "g/mol") },
    { "PHASE", ("相态", "") },       // 返回状态代码
    { "GAS_CONSTANT", ("气体常数", "J/(kg·K)") },
    { "FH", ("燃料热值", "MJ/kg") },
    { "ODP", ("臭氧消耗潜势", "") },
    { "GWP20", ("20年全球变暖潜势", "") },
    { "GWP100", ("100年全球变暖潜势", "") },
    
    // 混合物参数
    { "FRACTION", ("摩尔分数", "") },
    { "Dmolar", ("摩尔密度", "mol/m?") },
    { "HMOLAR", ("摩尔焓", "kJ/mol") },
    
    // 电学性质
    { "DIELECTRIC_CONSTANT", ("介电常数", "") },
    { "ELECTRICAL_CONDUCTIVITY", ("电导率", "S/m") },
    
    // 特殊传输
    { "IONIZATION_POTENTIAL", ("电离电势", "eV") },
    { "MELTING_LINE", ("熔点曲线斜率", "MPa/K") }
};
        // 清空旧结果
        ResultLayout.Children.Clear();

        // 创建标题行
        var titleRow = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
        {
            new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
            new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
            new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
        }
        };

        titleRow.Add(new Label
        {
            Text = "属性名称",
            FontAttributes = FontAttributes.Bold,
            HorizontalOptions = LayoutOptions.Start
        }, 0, 0);

        titleRow.Add(new Label
        {
            Text = "数值",
            FontAttributes = FontAttributes.Bold,
            HorizontalOptions = LayoutOptions.Center
        }, 1, 0);

        titleRow.Add(new Label
        {
            Text = "单位",
            FontAttributes = FontAttributes.Bold,
            HorizontalOptions = LayoutOptions.End
        }, 2, 0);

        ResultLayout.Children.Add(titleRow);

        // 生成属性行
        foreach (var prop in propertyMap)
        {
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            }
            };

            try
            {
                double value = CoolPropInterop.PropsSI(prop.Key, "T", tempKelvin, "P", pressurePa, selectedFluid);
                double P_sat = CoolPropInterop.PropsSI("P", "T", tempKelvin, "Q", 0, selectedFluid); // 单位：Pa
                double T_sat = CoolPropInterop.PropsSI("P", "T", pressurePa, "Q", 0, selectedFluid);
                // 单位转换
                if (prop.Key == "T") value -= 273.15;
                if (prop.Key == "P") value /= 1e6;
                //  { "P", ("饱和蒸汽压Pv", "Pa") },
                //   { "T", ("饱和温度", "°C") },

                grid.Add(new Label
                {
                    Text = $"饱和蒸汽压Pv={P_sat:F4} Pa\n" +
                    $"饱和温度={T_sat:F4} ℃",
                    TextColor = Color.FromArgb("#1A237E"),
                    HorizontalOptions = LayoutOptions.Start
                }, 0, 0);

                grid.Add(new Label
                {
                    Text = prop.Value.Name,
                    TextColor = Color.FromArgb("#1A237E"),
                    HorizontalOptions = LayoutOptions.Start
                }, 0, 0);

                grid.Add(new Label
                {
                    Text = value.ToString("F3"),
                    TextColor = Color.FromArgb("#1A237E"),
                    HorizontalOptions = LayoutOptions.Center
                }, 1, 0);

                grid.Add(new Label
                {
                    Text = prop.Value.Unit,
                    TextColor = Color.FromArgb("#7986CB"),
                    HorizontalOptions = LayoutOptions.End
                }, 2, 0);
            }
            catch (Exception ex)
            {
                grid.Add(new Label
                {
                    Text = $"计算失败: {ex.Message}",
                    TextColor = Colors.Red,
                    HorizontalOptions = LayoutOptions.Center
                }, 0, 2);
            }

            ResultLayout.Children.Add(grid);
        }

        // 自动显示更多按钮
        MoreButton.IsVisible = true;
        ResultContainer.MaximumHeightRequest = 200; // 初始显示高度
    }

    private void OnMoreClicked(object sender, EventArgs e)
    {
        if (ResultContainer.MaximumHeightRequest < 1000)
        {
            // 展开全部内容
            ResultContainer.MaximumHeightRequest = 1000;
            MoreButton.Text = "收起属性 ▲";
        }
        else
        {
            // 恢复初始高度
            ResultContainer.MaximumHeightRequest = 200;
            MoreButton.Text = "显示全部属性 ▼";
        }
    }

    public static class CoolPropInterop
    {
        [DllImport("libCoolProp.so", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
        public static extern double PropsSI(string output, string name1, double value1, string name2, double value2, string fluid);
    }


}