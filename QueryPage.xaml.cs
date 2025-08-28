using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Maui.Controls;

namespace MauiApp2.page
{
    public partial class QueryPage : ContentPage
    {
        // 添加中文名称字典
        private Dictionary<string, string> _chineseNameMap = [];
        private bool _showChinese = false;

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

        public QueryPage()
        {
            InitializeComponent();
            InitializeChineseNames();
            LoadFluids();
        }
        private void InitializeChineseNames()
        {
            // 示例中英文对照（需补充完整）
            _chineseNameMap = new Dictionary<string, string>
{
    { "R236EA", "六氟丙烷" },
    { "R116", "六氟乙烷" },
    { "DiethylEther", "乙醚" },
    { "MDM", "八甲基环四硅氧烷" },
    { "n-Nonane", "正壬烷" },
    { "EthyleneOxide", "环氧乙烷" },
    { "p-Xylene", "对二甲苯" },
    { "Ethylene", "乙烯" },
    { "CycloHexane", "环己烷" },
    { "R1234ze(E)", "R1234ze(E)制冷剂" },
    { "SES36", "SES36制冷剂" },
    { "R40", "氯甲烷" },
    { "D5", "十甲基环五硅氧烷" },
    { "R134a", "1,1,1,2-四氟乙烷" },
    { "DimethylCarbonate", "碳酸二甲酯" },
    { "n-Decane", "正癸烷" },
    { "D4", "八甲基环四硅氧烷" },
    { "Krypton", "氪气" },
    { "CarbonDioxide", "二氧化碳" },
    { "Propylene", "丙烯" },
    { "R245ca", "R245ca制冷剂" },
    { "SulfurHexafluoride", "六氟化硫" },
    { "R114", "R114制冷剂" },
    { "Cyclopentane", "环戊烷" },
    { "R23", "R23制冷剂" },
    { "IsoButene", "异丁烯" },
    { "n-Heptane", "正庚烷" },
    { "n-Undecane", "正十一烷" },
    { "Isohexane", "异己烷" },
    { "n-Propane", "正丙烷" },
    { "R32", "R32制冷剂" },
    { "R41", "R41制冷剂" },
    { "MethylLinoleate", "亚油酸甲酯" },
    { "OrthoDeuterium", "正氘" },
    { "Argon", "氩气" },
    { "HFE143m", "HFE143m制冷剂" },
    { "Dichloroethane", "二氯乙烷" },
    { "R141b", "R141b制冷剂" },
    { "HeavyWater", "重水" },
    { "CarbonylSulfide", "硫化羰" },
    { "n-Butane", "正丁烷" },
    { "MethylStearate", "硬脂酸甲酯" },
    { "Ethane", "乙烷" },
    { "Ethanol", "乙醇" },
    { "MM", "六甲基二硅氧烷" },
    { "Neopentane", "新戊烷" },
    { "R227EA", "R227EA制冷剂" },
    { "R152A", "R152A制冷剂" },
    { "Methanol", "甲醇" },
    { "R13I1", "R13I1制冷剂" },
    { "NitrousOxide", "一氧化二氮" },
    { "R22", "R22制冷剂" },
    { "m-Xylene", "间二甲苯" },
    { "MD4M", "十甲基环四硅氧烷" },
    { "ParaDeuterium", "仲氘" },
    { "Neon", "氖气" },
    { "RC318", "八氟环丁烷" },
    { "IsoButane", "异丁烷" },
    { "MD3M", "六甲基环三硅氧烷" },
    { "Methane", "甲烷" },
    { "HydrogenSulfide", "硫化氢" },
    { "Propyne", "丙炔" },
    { "R123", "R123制冷剂" },
    { "R236FA", "R236FA制冷剂" },
    { "Fluorine", "氟气" },
    { "SulfurDioxide", "二氧化硫" },
    { "R115", "R115制冷剂" },
    { "Deuterium", "氘气" },
    { "1-Butene", "1-丁烯" },
    { "R124", "R124制冷剂" },
    { "R161", "R161制冷剂" },
    { "EthylBenzene", "乙苯" },
    { "D6", "十二甲基环六硅氧烷" },
    { "R13", "R13制冷剂" },
    { "n-Pentane", "正戊烷" },
    { "cis-2-Butene", "顺式-2-丁烯" },
    { "ParaHydrogen", "仲氢" },
    { "R113", "R113制冷剂" },
    { "R507A", "R507A制冷剂" },
    { "R404A", "R404A制冷剂" },
    { "CarbonMonoxide", "一氧化碳" },
    { "R21", "R21制冷剂" },
    { "R1243zf", "R1243zf制冷剂" },
    { "MethylOleate", "油酸甲酯" },
    { "R365MFC", "R365MFC制冷剂" },
    { "Acetone", "丙酮" },
    { "MethylLinolenate", "亚麻酸甲酯" },
    { "n-Hexane", "正己烷" },
    { "OrthoHydrogen", "正氢" },
    { "Ammonia", "氨" },
    { "Benzene", "苯" },
    { "Air", "空气" },
    { "Oxygen", "氧气" },
    { "n-Octane", "正辛烷" },
    { "R125", "R125制冷剂" },
    { "R245fa", "R245fa制冷剂" },
    { "R407C", "R407C制冷剂" },
    { "MethylPalmitate", "棕榈酸甲酯" },
    { "DimethylEther", "二甲醚" },
    { "R14", "R14制冷剂" },
    { "HydrogenChloride", "氯化氢" },
    { "R11", "R11制冷剂" },
    { "MD2M", "四甲基二硅氧烷" },
    { "R12", "R12制冷剂" },
    { "Isopentane", "异戊烷" },
    { "R1234yf", "R1234yf制冷剂" },
    { "Xenon", "氙气" },
    { "Novec649", "Novec649绝缘液" },
    { "R143a", "R143a制冷剂" },
    { "R1233zd(E)", "R1233zd(E)制冷剂" },
    { "o-Xylene", "邻二甲苯" },
    { "R218", "R218制冷剂" },
    { "R410A", "R410A制冷剂" },
    { "Hydrogen", "氢气" },
    { "Water", "水" },
    { "R142b", "R142b制冷剂" },
    { "Toluene", "甲苯" },
    { "Helium", "氦气" },
    { "trans-2-Butene", "反式-2-丁烯" },
    { "CycloPropane", "环丙烷" },
    { "R1336MZZE", "R1336MZZE制冷剂" },
    { "Nitrogen", "氮气" },
    { "R1234ze(Z)", "R1234ze(Z)制冷剂" },
    { "n-Dodecane", "正十二烷" }
};
        }
        /// <summary>
        /// 加载流体列表到 FluidPicker，中文模式下显示中文名称，但查询时使用英文
        /// </summary>
        private void LoadFluids()
        {
            FluidPicker.Items.Clear();
            foreach (var fluid in fluids)
            {
                // 同时显示英文和中文
                string displayName = $"{fluid} ({GetChineseName(fluid)})";
                FluidPicker.Items.Add(displayName);
            }
        }
        /// <summary>
        /// 获取流体对应的中文名称
        /// </summary>

        private string GetChineseName(string englishName)
        {
            return _chineseNameMap.TryGetValue(englishName, out var name)
                   ? name
                   : englishName; // 无对应中文时显示英文
        }


        /// <summary>
        /// 返回选中的流体的英文名称
        /// </summary>
        private string? GetSelectedEnglishName()
        {
            if (FluidPicker.SelectedIndex == -1) return null;

            // 直接返回数组中的英文名称
            return fluids[FluidPicker.SelectedIndex];
        }


        private void OnQueryClicked(object sender, EventArgs e)
        {
            //string? selectedFluid = FluidPicker.SelectedItem as string;
            string? selectedFluid = GetSelectedEnglishName();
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
    { "PHASE", ("相态", "") },       // 返回状态代码
    { "Q", ("相态质量", "") },       // 0=液相, 1=气相
    { "D", ("密度", "kg/m³") },
    { "H", ("比焓", "J/kg") },//
    { "S", ("比熵", "J/(kg·K)") },//
    { "U", ("比内能", "J/kg") },//
    { "A", ("声速", "m/s") },
    { "ISENTROPIC_EXPANSION_COEFFICIENT", ("等熵(绝热)指数γ", "") },      // 也称绝热指数
    
    // 热容相关
    { "C", ("定压比热容", "J/(kg·K)") },//
    { "CVMASS", ("定容比热容", "J/(kg·K)") },//
    { "CP0MASS", ("理想气体定压比热容", "J/(kg·K)") },//
    
    // 输运性质
    { "VISCOSITY", ("动力粘度", "Pa·s") },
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
    { "RHOCRIT", ("临界密度", "kg/m³") },
    { "PTRIPLE", ("三相点压力", "kPa") },
    { "TTRIPLE", ("三相点温度", "°C") },
    
    // 衍生参数
    //{ "F", ("亥姆霍兹自由能", "kJ/kg") },
    //{ "GIBBS", ("吉布斯自由能", "kJ/kg") },
    //{ "HELMHOLTZMASS", ("质量亥姆霍兹自由能", "kJ/kg") },
    
    // 传输扩展
    { "ISOTHERMAL_COMPRESSIBILITY", ("等温压缩率", "1/MPa") },
    { "VOLUME_EXPANSION_COEFFICIENT", ("体积膨胀系数", "1/K") },
    { "JT", ("焦耳-汤姆逊系数", "K/MPa") },
    
    // 特殊属性
    { "M", ("摩尔质量M", "g/mol") },//
    { "GAS_CONSTANT", ("气体常数", "J/(mol·K)") },//
    { "FH", ("燃料热值", "MJ/kg") },
    //{ "ODP", ("臭氧消耗潜势", "") },
    //{ "GWP20", ("20年全球变暖潜势", "") },
    //{ "GWP100", ("100年全球变暖潜势", "") },
    
    // 混合物参数
    { "FRACTION", ("摩尔分数", "") },
    { "Dmolar", ("摩尔密度", "mol/m³") },
    { "HMOLAR", ("摩尔比焓", "J/mol") },
    
    // 电学性质
    { "DIELECTRIC_CONSTANT", ("介电常数", "") },
    { "ELECTRICAL_CONDUCTIVITY", ("电导率", "S/m") },
    
    // 特殊传输
    //{ "IONIZATION_POTENTIAL", ("电离电势", "eV") },
    //{ "MELTING_LINE", ("熔点曲线斜率", "MPa/K") }
};

            // 相态映射字典
            var phaseMap = new Dictionary<int, string>
{
    { 0, "未知相态" },
    { 1, "单相液体" },
    { 2, "单相气体" },
    { 3, "超临界状态" },
    { 4, "饱和液体" },
    { 5, "饱和气体" },
    { 6, "两相状态" },
    { 7, "固体" },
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
            // 计算并添加饱和属性（只显示一次）
            try
            {
                double P_sat = CoolPropInterop.PropsSI("P", "T", tempKelvin, "Q", 0, selectedFluid);
                double T_sat = CoolPropInterop.PropsSI("T", "P", pressurePa, "Q", 0, selectedFluid);
                double P_sat_kPa = P_sat / 1000;
                double T_sat_C = T_sat - 273.15;

                // 创建饱和属性行
                var satGrid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            }
                };

                satGrid.Add(new Label
                {
                    Text = "饱和蒸汽压Pv",
                    TextColor = Color.FromArgb("#1A237E"),
                    HorizontalOptions = LayoutOptions.Start
                }, 0, 0);

                satGrid.Add(new Label
                {
                    Text = P_sat_kPa.ToString("F4"),
                    TextColor = Color.FromArgb("#1A237E"),
                    HorizontalOptions = LayoutOptions.Center
                }, 1, 0);

                satGrid.Add(new Label
                {
                    Text = "kPa",
                    TextColor = Color.FromArgb("#7986CB"),
                    HorizontalOptions = LayoutOptions.End
                }, 2, 0);

                ResultLayout.Children.Add(satGrid);

                // 创建饱和温度行
                var tempSatGrid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            }
                };

                tempSatGrid.Add(new Label
                {
                    Text = "饱和温度",
                    TextColor = Color.FromArgb("#1A237E"),
                    HorizontalOptions = LayoutOptions.Start
                }, 0, 0);

                tempSatGrid.Add(new Label
                {
                    Text = T_sat_C.ToString("F4"),
                    TextColor = Color.FromArgb("#1A237E"),
                    HorizontalOptions = LayoutOptions.Center
                }, 1, 0);

                tempSatGrid.Add(new Label
                {
                    Text = "°C",
                    TextColor = Color.FromArgb("#7986CB"),
                    HorizontalOptions = LayoutOptions.End
                }, 2, 0);

                ResultLayout.Children.Add(tempSatGrid);
            }
            catch (Exception satEx)
            {
                // 添加错误信息行
                var errorGrid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            }
                };

                errorGrid.Add(new Label
                {
                    Text = $"饱和属性计算失败: {satEx.Message}",
                    TextColor = Colors.Red,
                    HorizontalOptions = LayoutOptions.Center
                }, 0, 3);

                ResultLayout.Children.Add(errorGrid);
            }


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

                    // 单位转换
                    if (prop.Key == "T") value -= 273.15;
                    if (prop.Key == "P") value /= 1e6;
                   // if (prop.Key == "H" || prop.Key == "S") value /= 1000; // J/kg → kJ/kg or kJ/(kg·K)
                    if (prop.Key == "M") value *= 1000;              // kg/mol → g/mol

                    string unitText = prop.Value.Unit; // 默认单位

                    // 特殊处理 PHASE 显示单位文本
                    if (prop.Key == "PHASE")
                    {
                        int phaseCode = (int)value;
                        unitText = phaseMap.TryGetValue(phaseCode, out var phaseName) ? phaseName : "未知相态";
                    }

                    grid.Add(new Label
                    {
                        Text = prop.Value.Name,
                        TextColor = Color.FromArgb("#1A237E"),
                        HorizontalOptions = LayoutOptions.Start
                    }, 0, 0);

                    grid.Add(new Label
                    {
                        Text = value.ToString("F6"),
                        TextColor = Color.FromArgb("#1A237E"),
                        HorizontalOptions = LayoutOptions.Center
                    }, 1, 0);

                    grid.Add(new Label
                    {
                        //Text = prop.Value.Unit,
                        Text = unitText,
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

        }

        

        public static class CoolPropInterop
        {
            [DllImport("libCoolProp.so", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
            public static extern double PropsSI(string output, string name1, double value1, string name2, double value2, string fluid);
        }



    }
}
