
using MathNet.Numerics.Distributions;
using MathNet.Numerics.Statistics.Mcmc;
using Microsoft.Maui.Controls;
using System;

namespace MauiApp2.page
{
    public partial class SteamPage : ContentPage
    {
        private int _currentProposition = 0;

        public SteamPage()
        {
            InitializeComponent();
        }

        // 命题①按钮点击
        private void OnProposition1Clicked(object sender, EventArgs e)
        {
            SetActiveProposition(0);
        }

        // 命题②按钮点击
        private void OnProposition2Clicked(object sender, EventArgs e)
        {
            SetActiveProposition(1);
        }

        // 命题③按钮点击
        private void OnProposition3Clicked(object sender, EventArgs e)
        {
            SetActiveProposition(2);
        }

        // 命题④按钮点击
        private void OnProposition4Clicked(object sender, EventArgs e)
        {
            SetActiveProposition(3);
        }

        // 设置活动命题
        private void SetActiveProposition(int propositionIndex)
        {
            _currentProposition = propositionIndex;

            // 重置所有按钮样式
            Proposition1Button.BackgroundColor = Color.FromArgb("#e0e0e0");
            Proposition1Button.TextColor = Colors.Black;
            Proposition2Button.BackgroundColor = Color.FromArgb("#e0e0e0");
            Proposition2Button.TextColor = Colors.Black;
            Proposition3Button.BackgroundColor = Color.FromArgb("#e0e0e0");
            Proposition3Button.TextColor = Colors.Black;
            Proposition4Button.BackgroundColor = Color.FromArgb("#e0e0e0");
            Proposition4Button.TextColor = Colors.Black;

            // 设置选中按钮样式
            switch (propositionIndex)
            {
                case 0:
                    Proposition1Button.BackgroundColor = Color.FromArgb("#1e88e5");
                    Proposition1Button.TextColor = Colors.White;
                    PropositionDescription.Text = "命题①: 已知节流装置型式、管道内径D、节流开孔直径d、被测流体参数p、μ，根据测得的差压值△p，计算被测流体流量qm或qv。";
                    CalculateButton.Text = "计算流量";
                    break;
                case 1:
                    Proposition2Button.BackgroundColor = Color.FromArgb("#1e88e5");
                    Proposition2Button.TextColor = Colors.White;
                    PropositionDescription.Text = "命题②: 已知管道内径D、被测流体参数p、μ，管道布置条件，选择流量范围，差压测量上限△pmx，节流装置型式，计算节流件开孔直径d。";
                    CalculateButton.Text = "计算开孔直径";
                    break;
                case 2:
                    Proposition3Button.BackgroundColor = Color.FromArgb("#1e88e5");
                    Proposition3Button.TextColor = Colors.White;
                    PropositionDescription.Text = "命题③: 已知管道内径D、节流件开孔直径d、被测流体参数p、μ，管道布置条件，节流装置型式，流量范围，计算差压值△p。";
                    CalculateButton.Text = "计算差压值";
                    break;
                case 3:
                    Proposition4Button.BackgroundColor = Color.FromArgb("#1e88e5");
                    Proposition4Button.TextColor = Colors.White;
                    PropositionDescription.Text = "命题④: 已知节流装置型式、直径比β、差压△p、流量qm或q，被测流体参数p、μ，计算管道内径D和节流件开孔直径d。";
                    CalculateButton.Text = "计算管道与开孔直径";
                    break;
            }

            // 根据命题显示/隐藏相应的输入行
            UpdateInputVisibility();

            // 隐藏结果
            ResultFrame.IsVisible = false;
        }

        // 更新输入行可见性
        private void UpdateInputVisibility()
        {
            // 默认显示所有输入行
            FlowGroup.IsVisible = true;
            DeltaPGroup.IsVisible = true;
            D20OrificeGroup.IsVisible = true;
            BetaGroup.IsVisible = false;

            // 根据命题隐藏不需要的输入行
            switch (_currentProposition)
            {
                case 0: // 命题①: 计算流量
                    FlowGroup.IsVisible = false; // 流量是计算结果
                    break;
                case 1: // 命题②: 计算开孔直径
                    D20OrificeGroup.IsVisible = false; // 开孔直径是计算结果
                    break;
                case 2: // 命题③: 计算差压值
                    DeltaPGroup.IsVisible = false; // 差压是计算结果
                    break;
                case 3: // 命题④: 计算管道与开孔直径
                    FlowGroup.IsVisible = true;
                    DeltaPGroup.IsVisible = true;
                    D20OrificeGroup.IsVisible = false; // 开孔直径是计算结果
                    BetaGroup.IsVisible = true; // 需要输入直径比
                    break;
            }
        }

        // 流体类型变化
        private void OnFluidTypeChanged(object sender, EventArgs e)
        {
            var picker = (Picker)sender;
            int selectedIndex = picker.SelectedIndex;

            // 液体不需要等熵指数
            KGroup.IsVisible = selectedIndex == 1; // 1是气体/蒸汽
        }

        // 计算按钮点击
        private void OnCalculate(object sender, EventArgs e)
        {
            try
            {
                // 获取通用输入值
                var fluidType = FluidType.SelectedIndex; // 0=液体, 1=气体/蒸汽
                var tappingType = TappingType.SelectedIndex; // 0=法兰取压, 1=角接取压, 2=径距取压
                var t = double.Parse(Temperature.Text);
                var P = double.Parse(Pressure.Text);
                var D20 = double.Parse(Dd20.Text) / 1000; // mm转换为m
                var pipeLambda = double.Parse(PipeLambda.Text) * 1e-6; // 转换为/°C
                var orificeLambda = double.Parse(OrificeLambda.Text) * 1e-6; // 转换为/°C
                var rho = double.Parse(Density.Text);
                var mu = double.Parse(Viscosity.Text);
                var k = fluidType == 0 ? 1.0 : double.Parse(K.Text);

                // 计算工作状态下管道内径
                var D = CalculateWorkingSize(D20, pipeLambda, t);

                // 根据命题执行相应的计算
                switch (_currentProposition)
                {
                    case 0: // 命题①: 计算流量
                        CalculateProposition1(D, fluidType, tappingType, P, mu, rho, k, orificeLambda, t);
                        break;
                    case 1: // 命题②: 计算开孔直径
                        CalculateProposition2(D, fluidType, tappingType, P, mu, rho, k);
                        break;
                    case 2: // 命题③: 计算差压值
                        CalculateProposition3(D, fluidType, tappingType, P, mu, rho, k, orificeLambda, t);
                        break;
                    case 3: // 命题④: 计算管道与开孔直径
                        CalculateProposition4(fluidType, tappingType, P, mu, rho, k, orificeLambda, t);
                        break;
                }

                ResultFrame.IsVisible = true;
            }
            catch (Exception ex)
            {
                DisplayAlert("错误", $"计算错误: {ex.Message}", "确定");
            }
        }

        // 计算命题①: 计算流量
        private void CalculateProposition1(double D, int fluidType, int tappingType, double P, double mu, double rho, double k, double orificeLambda, double t)
        {
            var deltaP = double.Parse(DeltaP.Text);
            var d20 = double.Parse(D20Orifice.Text) / 1000; // mm转换为m

            // 计算工作状态下节流件开孔直径
            var d = CalculateWorkingSize(d20, orificeLambda, t);

            // 计算直径比
            var beta = d / D;

            // 迭代计算
            double C = 0, epsilon = 0, qm = 0, ReD = 0;
            int iterations = 0;
            const int maxIterations = 20;
            const double tolerance = 0.0001; // 0.01%收敛容差

            do
            {
                iterations++;

                // 计算可膨胀系数
                epsilon = CalculateExpansibility(beta, deltaP, P, k, fluidType);

                // 计算流出系数 (第一次迭代使用ReD=10^6)
                if (iterations == 1)
                {
                    C = CalculateDischargeCoefficient(1e6, beta, tappingType);
                }
                else
                {
                    C = CalculateDischargeCoefficient(ReD, beta, tappingType);
                }

                // 计算流量
                var A = Math.PI * Math.Pow(d, 2) / 4;
                var newQm = C * epsilon * A * Math.Sqrt(2 * rho * deltaP) / Math.Sqrt(1 - Math.Pow(beta, 4));

                // 计算雷诺数
                ReD = CalculateReynolds(D, newQm, mu);

                // 检查是否收敛
                if (iterations > 1 && Math.Abs((newQm - qm) / newQm) < tolerance)
                {
                    qm = newQm;
                    break;
                }

                qm = newQm;

            } while (iterations < maxIterations);

            // 计算体积流量
            var qv = qm / rho;

            // 显示结果
            QmResult.Text = $"{qm * 3600:F4} kg/h";
            QvResult.Text = $"{qv * 3600:F4} m³/h";
            BetaResult.Text = beta.ToString("F6");
            ReDResult.Text = ReD.ToString("F0");
            CResult.Text = C.ToString("F6");
            EpsilonResult.Text = epsilon.ToString("F6");

            // 显示/隐藏相应的结果行
            QmResultGroup.IsVisible = true;
            QvResultGroup.IsVisible = true;
            BetaResultGroup.IsVisible = true;
            ReDResultGroup.IsVisible = true;
            CResultGroup.IsVisible = true;
            EpsilonResultGroup.IsVisible = true;
            DResultGroup.IsVisible = false;
            DeltaPResultGroup.IsVisible = false;
            PressureLossResultGroup.IsVisible = false;
        }

        // 计算命题②: 计算开孔直径
        private void CalculateProposition2(double D, int fluidType, int tappingType, double P, double mu, double rho, double k)
        {
            var qmTarget = double.Parse(Flow.Text) * 1000 / 3600; // t/h转换为kg/s
            var deltaPMax = double.Parse(DeltaP.Text); // Pa

            // 迭代计算开孔直径
            double d = 0, beta = 0, C = 0, epsilon = 0, qm = 0, ReD = 0, deltaP = 0;
            int iterations = 0;
            const int maxIterations = 20;
            const double tolerance = 0.0001; // 0.01%收敛容差

            // 初始估计
            d = D * 0.5; // 初始假设β=0.5

            do
            {
                iterations++;

                // 计算直径比
                beta = d / D;

                // 计算可膨胀系数
                epsilon = CalculateExpansibility(beta, deltaPMax, P, k, fluidType);

                // 计算流出系数 (第一次迭代使用ReD=10^6)
                if (iterations == 1)
                {
                    C = CalculateDischargeCoefficient(1e6, beta, tappingType);
                }
                else
                {
                    C = CalculateDischargeCoefficient(ReD, beta, tappingType);
                }

                // 计算实际差压
                var A = Math.PI * Math.Pow(d, 2) / 4;
                deltaP = Math.Pow(qmTarget / (C * epsilon * A), 2) * (1 - Math.Pow(beta, 4)) / (2 * rho);

                // 计算实际流量
                qm = C * epsilon * A * Math.Sqrt(2 * rho * deltaP) / Math.Sqrt(1 - Math.Pow(beta, 4));

                // 计算雷诺数
                ReD = CalculateReynolds(D, qm, mu);

                // 更新开孔直径估计
                var newD = d * Math.Sqrt(qmTarget / qm);

                // 检查是否收敛
                if (iterations > 1 && Math.Abs((newD - d) / newD) < tolerance)
                {
                    d = newD;
                    beta = d / D;
                    break;
                }

                d = newD;

            } while (iterations < maxIterations);

            // 计算压力损失
            var pressureLoss = CalculatePressureLoss(beta, deltaP);

            // 显示结果
            DResult.Text = $"{(d * 1000):F4} mm";
            BetaResult.Text = beta.ToString("F6");
            ReDResult.Text = ReD.ToString("F0");
            CResult.Text = C.ToString("F6");
            EpsilonResult.Text = epsilon.ToString("F6");
            DeltaPResult.Text = $"{deltaP:F0} Pa";
            PressureLossResult.Text = $"{pressureLoss:F2} kPa";

            // 显示/隐藏相应的结果行
            QmResultGroup.IsVisible = false;
            QvResultGroup.IsVisible = false;
            BetaResultGroup.IsVisible = true;
            ReDResultGroup.IsVisible = true;
            CResultGroup.IsVisible = true;
            EpsilonResultGroup.IsVisible = true;
            DResultGroup.IsVisible = true;
            DeltaPResultGroup.IsVisible = true;
            PressureLossResultGroup.IsVisible = true;
        }

        // 计算命题③: 计算差压值
        private void CalculateProposition3(double D, int fluidType, int tappingType, double P, double mu, double rho, double k, double orificeLambda, double t)
        {
            var qmTarget = double.Parse(Flow.Text) * 1000 / 3600; // t/h转换为kg/s
            var d20 = double.Parse(D20Orifice.Text) / 1000; // mm转换为m

            // 计算工作状态下节流件开孔直径
            var d = CalculateWorkingSize(d20, orificeLambda, t);

            // 计算直径比
            var beta = d / D;

            // 迭代计算
            double C = 0, epsilon = 0, deltaP = 0, qm = 0, ReD = 0;
            int iterations = 0;
            const int maxIterations = 20;
            const double tolerance = 0.0001; // 0.01%收敛容差

            do
            {
                iterations++;

                // 计算可膨胀系数 (第一次迭代使用deltaP=10000Pa)
                if (iterations == 1)
                {
                    epsilon = CalculateExpansibility(beta, 10000, P, k, fluidType);
                }
                else
                {
                    epsilon = CalculateExpansibility(beta, deltaP, P, k, fluidType);
                }

                // 计算流出系数 (第一次迭代使用ReD=10^6)
                if (iterations == 1)
                {
                    C = CalculateDischargeCoefficient(1e6, beta, tappingType);
                }
                else
                {
                    C = CalculateDischargeCoefficient(ReD, beta, tappingType);
                }

                // 计算差压
                var A = Math.PI * Math.Pow(d, 2) / 4;
                deltaP = Math.Pow(qmTarget / (C * epsilon * A), 2) * (1 - Math.Pow(beta, 4)) / (2 * rho);

                // 计算实际流量
                qm = C * epsilon * A * Math.Sqrt(2 * rho * deltaP) / Math.Sqrt(1 - Math.Pow(beta, 4));

                // 计算雷诺数
                ReD = CalculateReynolds(D, qm, mu);

                // 检查是否收敛
                if (iterations > 1 && Math.Abs((qm - qmTarget) / qmTarget) < tolerance)
                {
                    break;
                }

            } while (iterations < maxIterations);

            // 计算压力损失
            var pressureLoss = CalculatePressureLoss(beta, deltaP);

            // 显示结果
            DeltaPResult.Text = $"{deltaP:F0} Pa";
            BetaResult.Text = beta.ToString("F6");
            ReDResult.Text = ReD.ToString("F0");
            CResult.Text = C.ToString("F6");
            EpsilonResult.Text = epsilon.ToString("F6");
            PressureLossResult.Text = $"{pressureLoss:F2} kPa";

            // 显示/隐藏相应的结果行
            QmResultGroup.IsVisible = false;
            QvResultGroup.IsVisible = false;
            BetaResultGroup.IsVisible = true;
            ReDResultGroup.IsVisible = true;
            CResultGroup.IsVisible = true;
            EpsilonResultGroup.IsVisible = true;
            DResultGroup.IsVisible = false;
            DeltaPResultGroup.IsVisible = true;
            PressureLossResultGroup.IsVisible = true;
        }

        // 计算命题④: 计算管道与开孔直径
        private void CalculateProposition4(int fluidType, int tappingType, double P, double mu, double rho, double k, double orificeLambda, double t)
        {
            var qmTarget = double.Parse(Flow.Text) * 1000 / 3600; // t/h转换为kg/s
            var deltaP = double.Parse(DeltaP.Text); // Pa
            var betaTarget = double.Parse(Beta.Text);

            // 迭代计算管道内径
            double D = 0, d = 0, C = 0, epsilon = 0, qm = 0, ReD = 0;
            int iterations = 0;
            const int maxIterations = 20;
            const double tolerance = 0.0001; // 0.01%收敛容差

            // 初始估计
            D = 0.1; // 初始假设D=0.1m

            do
            {
                iterations++;

                // 计算开孔直径
                d = D * betaTarget;

                // 计算可膨胀系数
                epsilon = CalculateExpansibility(betaTarget, deltaP, P, k, fluidType);

                // 计算流出系数 (第一次迭代使用ReD=10^6)
                if (iterations == 1)
                {
                    C = CalculateDischargeCoefficient(1e6, betaTarget, tappingType);
                }
                else
                {
                    C = CalculateDischargeCoefficient(ReD, betaTarget, tappingType);
                }

                // 计算实际流量
                var A = Math.PI * Math.Pow(d, 2) / 4;
                qm = C * epsilon * A * Math.Sqrt(2 * rho * deltaP) / Math.Sqrt(1 - Math.Pow(betaTarget, 4));

                // 计算雷诺数
                ReD = CalculateReynolds(D, qm, mu);

                // 更新管道内径估计
                var newD = D * Math.Sqrt(qmTarget / qm);

                // 检查是否收敛
                if (iterations > 1 && Math.Abs((newD - D) / newD) < tolerance)
                {
                    D = newD;
                    d = D * betaTarget;
                    break;
                }

                D = newD;

            } while (iterations < maxIterations);

            // 计算工作状态下管道内径和节流件开孔直径
            var D20 = D / (1 + (double.Parse(PipeLambda.Text) * 1e-6 * (t - 20)));
            var d20 = d / (1 + orificeLambda * (t - 20));

            // 计算压力损失
            var pressureLoss = CalculatePressureLoss(betaTarget, deltaP);

            // 显示结果
            DResult.Text = $"{(D * 1000):F4} mm";
            BetaResult.Text = betaTarget.ToString("F6");
            ReDResult.Text = ReD.ToString("F0");
            CResult.Text = C.ToString("F6");
            EpsilonResult.Text = epsilon.ToString("F6");
            PressureLossResult.Text = $"{pressureLoss:F2} kPa";

            // 显示/隐藏相应的结果行
            QmResultGroup.IsVisible = false;
            QvResultGroup.IsVisible = false;
            BetaResultGroup.IsVisible = true;
            ReDResultGroup.IsVisible = true;
            CResultGroup.IsVisible = true;
            EpsilonResultGroup.IsVisible = true;
            DResultGroup.IsVisible = true;
            DeltaPResultGroup.IsVisible = false;
            PressureLossResultGroup.IsVisible = true;
        }

        // 计算可膨胀系数ε
        private double CalculateExpansibility(double beta, double deltaP, double P, double k, int fluidType)
        {
            if (fluidType == 0) // 液体
            {
                return 1.0;
            }

            // 气体和蒸汽使用标准公式
            var pressureRatio = deltaP / (P * 1e6); // P单位是MPa，需要转换为Pa
            return 1 - (0.41 + 0.35 * Math.Pow(beta, 4)) * pressureRatio / k;
        }

        // 计算流出系数C
        private double CalculateDischargeCoefficient(double ReD, double beta, int tappingType)
        {
            // 根据取压方式选择公式
            switch (tappingType)
            {
                case 0: // 法兰取压
                    return 0.5959 + 0.0312 * Math.Pow(beta, 2.1) - 0.184 * Math.Pow(beta, 8) +
                           0.0029 * Math.Pow(beta, 2.5) * Math.Pow(1000000 / ReD, 0.75);

                case 1: // 角接取压
                    return 0.5961 + 0.0261 * Math.Pow(beta, 2) - 0.216 * Math.Pow(beta, 8) +
                           0.000521 * Math.Pow(1000000 * beta / ReD, 0.7);

                case 2: // 径距取压
                default:
                    return 0.5959 + 0.0312 * Math.Pow(beta, 2.1) - 0.184 * Math.Pow(beta, 8) +
                           0.09 * (beta / (1 - Math.Pow(beta, 4))) - 0.0337 * Math.Pow(beta, 3);
            }
        }

        // 计算雷诺数
        private double CalculateReynolds(double D, double qm, double mu)
        {
            return (4 * qm) / (Math.PI * D * mu);
        }

        // 计算压力损失
        private double CalculatePressureLoss(double beta, double deltaP)
        {
            return (1 - Math.Pow(beta, 1.9)) * deltaP / 1000; // 转换为kPa
        }

        // 计算工作温度下的尺寸
        private double CalculateWorkingSize(double size20, double lambda, double temperature)
        {
            return size20 * (1 + lambda * (temperature - 20));
        }
    }
}