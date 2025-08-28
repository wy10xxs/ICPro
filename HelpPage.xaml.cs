using Microsoft.Maui.Controls;

namespace MauiApp2.page
{
    public partial class HelpPage : ContentPage
    {
        public HelpPage()
        {
            InitializeComponent();
            LoadHelpContent();
        }

        private void LoadHelpContent()
        {
            var htmlSource = new HtmlWebViewSource();

            // 嵌入HTML内容
            htmlSource.Html = @"
            <!DOCTYPE html>
<html lang=""zh-CN"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>泵参数指导说明</title>
    <style>
        * {
            margin: 0;
            padding: 0;
            box-sizing: border-box;
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
        }
        
        body {
            background: linear-gradient(135deg, #1a2980, #26d0ce);
            color: #333;
            min-height: 100vh;
            padding: 20px;
        }
        
        .container {
            max-width: 1200px;
            margin: 0 auto;
        }
        
        header {
            text-align: center;
            padding: 30px 0;
            margin-bottom: 30px;
        }
        
        h1 {
            font-size: 2.5rem;
            color: white;
            text-shadow: 0 2px 4px rgba(0,0,0,0.3);
            margin-bottom: 10px;
        }
        
        .subtitle {
            font-size: 1.2rem;
            color: #e0f7fa;
            max-width: 800px;
            margin: 0 auto;
        }
        
        .cards-container {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(350px, 1fr));
            gap: 25px;
            margin-bottom: 40px;
        }
        
        .card {
            background: white;
            border-radius: 15px;
            overflow: hidden;
            box-shadow: 0 10px 20px rgba(0,0,0,0.15);
            transition: transform 0.3s ease, box-shadow 0.3s ease;
        }
        
        .card:hover {
            transform: translateY(-10px);
            box-shadow: 0 15px 30px rgba(0,0,0,0.2);
        }
        
        .card-header {
            background: #2c3e50;
            color: white;
            padding: 20px;
            font-size: 1.4rem;
            font-weight: bold;
        }
        
        .card-content {
            padding: 25px;
            line-height: 1.8;
        }
        
        .card-content ul {
            padding-left: 25px;
            margin: 15px 0;
        }
        
        .card-content li {
            margin-bottom: 10px;
        }
        
        .card-content p {
            margin-bottom: 15px;
        }
        
        .highlight {
            background: #e3f2fd;
            padding: 15px;
            border-radius: 8px;
            margin: 15px 0;
            border-left: 4px solid #2196f3;
        }
        
        .note {
            background: #fff8e1;
            padding: 15px;
            border-radius: 8px;
            margin: 15px 0;
            border-left: 4px solid #ffc107;
        }
        
        .warning {
            background: #ffebee;
            padding: 15px;
            border-radius: 8px;
            margin: 15px 0;
            border-left: 4px solid #f44336;
        }
        
        .pump-types {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
            gap: 15px;
            margin-top: 20px;
        }
        
        .pump-type {
            background: #f5f5f5;
            padding: 15px;
            border-radius: 8px;
        }
        
        .pump-type h3 {
            color: #1a237e;
            margin-bottom: 10px;
            font-size: 1.2rem;
        }
        
        .diagram {
            text-align: center;
            margin: 25px 0;
        }
        
        .diagram img {
            max-width: 100%;
            border-radius: 8px;
            box-shadow: 0 5px 15px rgba(0,0,0,0.1);
        }
        
        .caption {
            text-align: center;
            font-style: italic;
            color: #666;
            margin-top: 10px;
        }
        
        footer {
            text-align: center;
            padding: 30px 0;
            color: white;
            font-size: 0.9rem;
        }
        
        @media (max-width: 768px) {
            .cards-container {
                grid-template-columns: 1fr;
            }
            
            h1 {
                font-size: 2rem;
            }
        }
    </style>
</head>
<body>
    <div class=""container"">
        <header>
            <h1>泵参数工程指导手册</h1>
            <p class=""subtitle"">本手册提供各类泵的效率系数、安全系数及工程应用参考值，帮助工程师正确选择和配置泵系统</p>
        </header>
        
        <div class=""cards-container"">
            <div class=""card"">
                <div class=""card-header"">泵效率参考</div>
                <div class=""card-content"">
                    <p>泵效率是指泵将机械能转化为流体能量的效率，是选择泵的重要参数。</p>
                    
                    <div class=""pump-types"">
                        <div class=""pump-type"">
                            <h3>离心泵</h3>
                            <p><strong>效率范围:</strong> 70%-85%</p>
                            <p><strong>应用:</strong> 清水输送、冷却系统</p>
                        </div>
                        <div class=""pump-type"">
                            <h3>容积泵</h3>
                            <p><strong>效率范围:</strong> 80%-90%</p>
                            <p><strong>应用:</strong> 高粘度流体、计量应用</p>
                        </div>
                        <div class=""pump-type"">
                            <h3>轴流泵</h3>
                            <p><strong>效率范围:</strong> 75%-85%</p>
                            <p><strong>应用:</strong> 大流量低扬程场景</p>
                        </div>
                        <div class=""pump-type"">
                            <h3>混流泵</h3>
                            <p><strong>效率范围:</strong> 80%-90%</p>
                            <p><strong>应用:</strong> 灌溉、排水系统</p>
                        </div>
                    </div>
                    
                    <div class=""highlight"">
                        <p><strong>工程常用值:</strong> 75%-85%</p>
                        <p>对于大多数工业应用，泵效率在此范围内可提供最佳性价比。</p>
                    </div>
                    
                    <div class=""note"">
                        <p><strong>效率提升建议:</strong></p>
                        <ul>
                            <li>定期维护和清洁泵系统</li>
                            <li>确保泵在最佳效率点(BEP)附近运行</li>
                            <li>使用变频驱动器匹配负载需求</li>
                            <li>优化管道系统减少摩擦损失</li>
                        </ul>
                    </div>
                </div>
            </div>
            
            <div class=""card"">
                <div class=""card-header"">电机效率参考</div>
                <div class=""card-content"">
                    <p>电机效率直接影响整个泵系统的能耗和运行成本。</p>
                    
                    <ul>
                        <li><strong>标准电机(IE1):</strong> 85%-90%</li>
                        <li><strong>高效电机(IE2):</strong> 88%-92%</li>
                        <li><strong>超高效电机(IE3):</strong> 90%-95%</li>
                        <li><strong>永磁电机:</strong> 92%-97%</li>
                    </ul>
                    
                   
                    
                    <div class=""highlight"">
                        <p><strong>工程常用值:</strong> 90%-95%</p>
                        <p>对于连续运行的泵系统，推荐使用IE3或更高效率等级的电机。</p>
                    </div>
                    
                    <div class=""note"">
                        <p><strong>选择建议:</strong></p>
                        <ul>
                            <li>对于年运行时间超过2000小时的系统，优先选用IE3电机</li>
                            <li>考虑电机的负载率，避免""大马拉小车""</li>
                            <li>高温环境应选择更高绝缘等级的电机</li>
                        </ul>
                    </div>
                </div>
            </div>
            
            <div class=""card"">
                <div class=""card-header"">安全系数参考</div>
                <div class=""card-content"">
                    <p>安全系数用于考虑系统不确定性，确保泵在极端工况下仍能可靠运行。</p>
                    
                    <ul>
                        <li><strong>一般应用:</strong> 1.1-1.2 (办公室空调、生活供水)</li>
                        <li><strong>有波动工况:</strong> 1.2-1.3 (工业生产、水处理)</li>
                        <li><strong>关键应用:</strong> 1.3-1.5 (消防系统、核电站)</li>
                        <li><strong>高粘度流体:</strong> 1.4-1.6 (石油、化工)</li>
                    </ul>
                    
                    <div class=""warning"">
                        <p><strong>注意:</strong> 过高的安全系数会导致：</p>
                        <ul>
                            <li>设备投资增加</li>
                            <li>能耗上升</li>
                            <li>泵在低效区运行</li>
                            <li>振动和噪音问题</li>
                        </ul>
                    </div>
                    
                    <div class=""highlight"">
                        <p><strong>工程常用值:</strong> 1.1-1.3</p>
                        <p>对于大多数工业应用，1.2的安全系数能平衡可靠性和经济性。</p>
                    </div>
                </div>
            </div>
            
            <div class=""card"">
                <div class=""card-header"">密度参考值</div>
                <div class=""card-content"">
                    <p>流体密度直接影响泵的功率需求，是重要计算参数。</p>
                    
                    <ul>
                        <li><strong>水 (4°C):</strong> 1000 kg/m³</li>
                        <li><strong>海水:</strong> 1020-1030 kg/m³</li>
                        <li><strong>原油:</strong> 800-900 kg/m³</li>
                        <li><strong>汽油:</strong> 700-780 kg/m³</li>
                        <li><strong>酒精:</strong> 789 kg/m³</li>
                        <li><strong>甘油:</strong> 1260 kg/m³</li>
                        <li><strong>硫酸 (98%):</strong> 1840 kg/m³</li>
                    </ul>
                    
                    <div class=""note"">
                        <p><strong>温度影响:</strong> 液体密度随温度升高而降低，每升高10°C，密度约下降0.2%-0.3%。</p>
                    </div>
                    
                    
                </div>
            </div>
            
            <div class=""card"">
                <div class=""card-header"">并联系数说明</div>
                <div class=""card-content"">
                    <p>并联系数表示并联运行的泵的数量，用于满足大流量需求或提供冗余备份。</p>
                    
                    <ul>
                        <li><strong>单台泵:</strong> 1 (常规应用)</li>
                        <li><strong>两台并联:</strong> 2 (一用一备或同时运行)</li>
                        <li><strong>三台并联:</strong> 3 (两用一备)</li>
                        <li><strong>四台并联:</strong> 4 (三用一备)</li>
                    </ul>
                    
                    <div class=""warning"">
                        <p><strong>并联运行注意事项:</strong></p>
                        <ul>
                            <li>并联运行会降低系统效率</li>
                            <li>建议不超过4台泵并联</li>
                            <li>并联泵应有相同的性能曲线</li>
                            <li>管道设计需避免偏流现象</li>
                        </ul>
                    </div>
                    
                   
                    
                    <div class=""highlight"">
                        <p><strong>工程建议:</strong></p>
                        <p>对于连续运行的关键系统，推荐采用N+1冗余配置，即运行泵数量加一台备用泵。</p>
                    </div>
                </div>
            </div>
            
            <div class=""card"">
                <div class=""card-header"">工程计算公式</div>
                <div class=""card-content"">
                    <p>泵系统功率计算的核心公式：</p>
                    
                    <div class=""highlight"">
                        <h3>轴功率计算公式</h3>
                        <p>P<sub>shaft</sub> = (ρ × g × Q × H) / (η<sub>pump</sub> × 1000) [kW]</p>
                        <p><strong>其中:</strong></p>
                        <ul>
                            <li>ρ: 流体密度 (kg/m³)</li>
                            <li>g: 重力加速度 (9.81 m/s²)</li>
                            <li>Q: 流量 (m³/s)</li>
                            <li>H: 扬程 (m)</li>
                            <li>η<sub>pump</sub>: 泵效率 (小数形式)</li>
                        </ul>
                    </div>
                    
                    <div class=""highlight"">
                        <h3>电机功率计算公式</h3>
                        <p>P<sub>motor</sub> = (P<sub>shaft</sub> × S<sub>f</sub>) / (N × η<sub>motor</sub>) [kW]</p>
                        <p><strong>其中:</strong></p>
                        <ul>
                            <li>S<sub>f</sub>: 安全系数</li>
                            <li>N: 并联系数</li>
                            <li>η<sub>motor</sub>: 电机效率 (小数形式)</li>
                        </ul>
                    </div>
                    
                    <div class=""note"">
                        <p><strong>单位转换:</strong></p>
                        <ul>
                            <li>流量: m³/h → m³/s (除以3600)</li>
                            <li>效率: % → 小数 (除以100)</li>
                        </ul>
                    </div>
                    
                    <div class=""warning"">
                        <p><strong>设计要点:</strong></p>
                        <ul>
                            <li>计算结果应向上取整到标准电机功率</li>
                            <li>考虑至少10%的余量应对系统老化</li>
                            <li>对于变频驱动，考虑低速时的冷却能力</li>
                        </ul>
                    </div>
                </div>
            </div>
        </div>
        
        <footer>
            <p>© 2023 泵系统工程指导手册 | 本手册仅供参考，具体设计请依据相关标准和实际工况</p>
            <p>工程咨询: expert@pump-design.com | 版本: 2.1.5</p>
        </footer>
    </div>
</body>
</html>
            ";

            HelpWebView.Source = htmlSource;
        }
    }
}