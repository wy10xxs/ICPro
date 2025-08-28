using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Layouts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MauiApp2.page
{
    public partial class RTDPage : ContentPage
    {
    
        class Bubble
        {
            public View View { get; set; }  // 改为 View 类型
            public PointF Position { get; set; }
            public PointF Velocity { get; set; }
            public float Radius { get; set; }
            public string Id { get; set; }
        }


        private readonly List<Bubble> bubbles = new List<Bubble>();
        private readonly Random rand = new Random();
        private bool isAnimating = true;
        private bool bubblesCreated = false;
        private bool suppressEvents = false;
        private double coldJunctionTemperature = 0; // 冷端温度，默认为0°C
        private bool isOutputFocused = false; // 标记输出框是否获得焦点


        private readonly Dictionary<string, (Color Color, string Symbol, bool IsThermocouple)> sensorData = new()
        {
            {"Pt100", (Colors.SkyBlue, "Pt100", false)},
            {"Pt1000", (Colors.Teal, "Pt1000", false)},
            {"Cu50", (Colors.Violet, "Cu50", false)},
            {"K", (Colors.OrangeRed, "K", true)},
            {"S", (Colors.Crimson, "S", true)},
            {"E", (Colors.MediumSeaGreen, "E", true)},
            {"B", (Colors.Gray, "B", true)},
            {"R", (Colors.Indigo, "R", true)},
            {"J", (Colors.YellowGreen, "J", true)},
             {"T", (Colors.HotPink, "T", true)},
              {"N", (Colors.Green, "N", true)},
        };

        private string currentSensor = "Pt100";
  

        // 在类中添加长按阈值常量
        private const int LongPressThreshold = 500; // 500毫秒视为长按

        public RTDPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            isAnimating = true;

            // 启动气泡动画
            SafeCreateBubbles();
            Device.StartTimer(TimeSpan.FromMilliseconds(16), () =>
            {
                if (isAnimating) UpdateBubbles();
                return isAnimating;
            });

            // 延迟移除边框
            Device.BeginInvokeOnMainThread(async () =>
            {
                await Task.Delay(150);
                RemoveEntryUnderline();
            });
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            isAnimating = false;
        }


        private void RemoveEntryUnderline()
        {
#if ANDROID
            RemoveUnderlineForEntry(InputEntry);
            RemoveUnderlineForEntry(OutputEntry);
            RemoveUnderlineForEntry(BuchangEntry);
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




        private async void SafeCreateBubbles()
        {
            if (bubblesCreated) return;

            int attempts = 0;
            while ((BubbleLayer.Width < 200 || BubbleLayer.Height < 200) && attempts < 20)
            {
                await Task.Delay(50);
                attempts++;
            }

            if (BubbleLayer.Width < 200 || BubbleLayer.Height < 200) return;

            CreateBubbles();
            bubblesCreated = true;
        }

        private void CreateBubbles()
        {
            bubbles.Clear();
            BubbleLayer.Children.Clear();

            double w = BubbleLayer.Width;
            double h = BubbleLayer.Height;
            float minRadius = 35;
            float maxRadius = 50;

            foreach (var kvp in sensorData)
            {
                float r = (float)rand.NextDouble() * (maxRadius - minRadius) + minRadius;

                var label = new Label
                {
                    Text = kvp.Value.Symbol,
                    TextColor = Colors.White,
                    FontSize = 18,
                    FontAttributes = FontAttributes.Bold,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center
                };

                var frame = new Frame
                {
                    WidthRequest = r * 2,
                    HeightRequest = r * 2,
                    CornerRadius = (int)r,
                    Padding = 0,
                    BackgroundColor = kvp.Value.Color,
                    Content = label,
                    HasShadow = true
                };

                var tap = new TapGestureRecognizer();
                tap.Tapped += (s, e) => OnBubbleTapped(kvp.Key);
                frame.GestureRecognizers.Add(tap);

                // 确保初始位置不重叠
                PointF pos;
                bool positionValid;
                int tries = 0;
                do
                {
                    pos = new PointF(
                        (float)(rand.NextDouble() * (w - r * 2) + r),
                        (float)(rand.NextDouble() * (h - r * 2) + r)
                    );

                    positionValid = bubbles.All(b =>
                        Distance(pos, b.Position) > r + b.Radius + 10);

                    tries++;
                } while (!positionValid && tries < 100);

                var velocity = new PointF(
                    (float)(rand.NextDouble() * 2 - 1) * 1.5f,
                    (float)(rand.NextDouble() * 2 - 1) * 1.5f
                );

                var bubble = new Bubble
                {
                    View = frame,
                    Position = pos,
                    Velocity = velocity,
                    Radius = r,
                    Id = kvp.Key
                };

                bubbles.Add(bubble);
                AbsoluteLayout.SetLayoutBounds(frame, new Rect(pos.X - r, pos.Y - r, r * 2, r * 2));

                // 添加进入动画
                frame.Scale = 0;
                frame.Animate("scaleIn",
                    d => frame.Scale = d,
                    0, 1, 16, 500, Easing.SpringOut);

                BubbleLayer.Children.Add(frame);
            }
        }





        private void UpdateBubbles()
        {
            if (!bubbles.Any()) return;

            double width = BubbleLayer.Width;
            double height = BubbleLayer.Height;

            if (width <= 0 || height <= 0) return;

            for (int i = 0; i < bubbles.Count; i++)
            {
                var b = bubbles[i];

                // 应用速度
                b.Position = new PointF(
                    b.Position.X + b.Velocity.X,
                    b.Position.Y + b.Velocity.Y
                );

                // 边界反弹
                if (b.Position.X - b.Radius < 0)
                {
                    b.Position = new PointF(b.Radius, b.Position.Y);
                    b.Velocity = new PointF(Math.Abs(b.Velocity.X) * 0.95f, b.Velocity.Y);
                }
                else if (b.Position.X + b.Radius > width)
                {
                    b.Position = new PointF((float)width - b.Radius, b.Position.Y);
                    b.Velocity = new PointF(-Math.Abs(b.Velocity.X) * 0.95f, b.Velocity.Y);
                }

                if (b.Position.Y - b.Radius < 0)
                {
                    b.Position = new PointF(b.Position.X, b.Radius);
                    b.Velocity = new PointF(b.Velocity.X, Math.Abs(b.Velocity.Y) * 0.95f);
                }
                else if (b.Position.Y + b.Radius > height)
                {
                    b.Position = new PointF(b.Position.X, (float)height - b.Radius);
                    b.Velocity = new PointF(b.Velocity.X, -Math.Abs(b.Velocity.Y) * 0.95f);
                }

                // 与其他小球碰撞检测
                for (int j = i + 1; j < bubbles.Count; j++)
                {
                    var other = bubbles[j];
                    float dist = Distance(b.Position, other.Position);
                    float minDist = b.Radius + other.Radius;

                    if (dist < minDist)
                    {
                        // 碰撞响应
                        PointF tempVel = b.Velocity;
                        b.Velocity = other.Velocity;
                        other.Velocity = tempVel;

                        // 轻微分离
                        float overlap = minDist - dist;
                        PointF dir = new PointF(
                            (b.Position.X - other.Position.X) / dist,
                            (b.Position.Y - other.Position.Y) / dist
                        );

                        b.Position = new PointF(
                            b.Position.X + dir.X * overlap / 2,
                            b.Position.Y + dir.Y * overlap / 2
                        );

                        other.Position = new PointF(
                            other.Position.X - dir.X * overlap / 2,
                            other.Position.Y - dir.Y * overlap / 2
                        );
                    }
                }

                // 更新视图位置
                AbsoluteLayout.SetLayoutBounds(b.View,
                    new Rect(b.Position.X - b.Radius, b.Position.Y - b.Radius,
                             b.Radius * 2, b.Radius * 2));

                // 添加浮动动画
                double time = DateTime.Now.TimeOfDay.TotalSeconds;
                b.View.TranslationY = (float)(Math.Sin(time + i) * 2);
                b.View.TranslationX = (float)(Math.Cos(time + i) * 2);
            }
        }

        










        private static float Distance(PointF a, PointF b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        private async void OnBubbleTapped(string sensorId)
        {
            currentSensor = sensorId;

            // 找到被点击的气泡
            var bubble = bubbles.FirstOrDefault(b => b.Id == sensorId);
            if (bubble != null)
            {
                // 点击动画
                await bubble.View.ScaleTo(1.2, 100);
                await bubble.View.ScaleTo(1.0, 200);
            }

            // 更新计算面板
            UpdateCalculatorPanel();

            // 显示计算面板
            CalculatorPanel.IsVisible = true;
        }

        private void UpdateCalculatorPanel()
        {
            var sensorInfo = sensorData[currentSensor];
            SensorTitle.Text = $"{sensorInfo.Symbol}型";

            unitΩ.Text = currentSensor switch
            {
                "K" or "S" or "B" or "E" or "R" or "J" or "N" or "T" => "mV",
                _ => "Ω"
            };
            // 更新输入标签范围
            if (sensorInfo.IsThermocouple)
            {
                switch (currentSensor)
                {
                    case "K": // K型热电偶
                        InputLabel.Text = "-270°C ~ 1372°C";
                        OutputLabel.Text = "-6.458 ~ 54.886mV";
                        break;

                    case "S": // S型热电偶
                        InputLabel.Text = "-50°C ~ 1768.1°C";
                        OutputLabel.Text = "-0.236 ~ 21.103mV";
                        break;

                    case "E": // E型热电偶
                        InputLabel.Text = "-270°C ~ 1000°C";
                        OutputLabel.Text = "-8.825 ~ 76.373mV";
                        break;

                    case "B": // B型热电偶
                        InputLabel.Text = "0°C ~ 1820°C";
                        OutputLabel.Text = "0.291 ~ 13.820mV";
                        break;

                    case "R": // R型热电偶
                        InputLabel.Text = "-50°C ~ 1768.1°C";
                        OutputLabel.Text = "-0.226 ~ 21.103mV";
                        break;
                    case "J": // R型热电偶
                        InputLabel.Text = "-210°C ~ 1200°C";
                        OutputLabel.Text = "-8.095 ~ 69.553mV";
                        break;
                    case "T": // R型热电偶
                        InputLabel.Text = "-270°C ~ 400°C";
                        OutputLabel.Text = "0 ~ 20.872mV";
                        break;
                    case "N": // R型热电偶
                        InputLabel.Text = "-270°C ~ 1300°C";
                        OutputLabel.Text = "0 ~ 47.513mV";
                        break;


                    default: // 默认热电偶范围
                        InputLabel.Text = "温度范围：-200°C ~ 1372°C";
                        OutputLabel.Text = "电压范围：-6.458 ~ 54.886mV";
                        break;
                }
            }
            else
            {
                switch (currentSensor)
                {
                    case "Pt100":
                        InputLabel.Text = "温度范围：-200°C ~ 850°C";
                        OutputLabel.Text = "电阻范围：18.52Ω ~ 390.48Ω";
                        break;
                    case "Pt1000":
                        InputLabel.Text = "温度范围：-200°C ~ 850°C";
                        OutputLabel.Text = "电阻范围：185.2Ω ~ 3904.8Ω";
                        break;
                    case "Cu50":
                        InputLabel.Text = "温度范围：-50°C ~ 150°C";
                        OutputLabel.Text = "电阻范围：41.74Ω ~ 64.26Ω";
                        break; 
                }
            }

            // 设置可见性/////改为隐藏Grid  x:Name="Jisuan" 的第二行



           // buchangLabel.IsVisible = sensorInfo.IsThermocouple;
;
            // 重置输入
            InputEntry.Text = "";
            OutputEntry.Text = "";

            BuchangEntry.Text = "0";
            coldJunctionTemperature = 0;
            // 根据当前焦点状态更新冷端补偿行的可见性
            UpdateBuchangVisibility();

        }
        // 输入框获得焦点事件处理
        private void OnInputEntryFocused(object sender, FocusEventArgs e)
        {
            isOutputFocused = false;
            UpdateBuchangVisibility();
        }

        // 输出框获得焦点事件处理
        private void OnOutputEntryFocused(object sender, FocusEventArgs e)
        {
            isOutputFocused = true;
            UpdateBuchangVisibility();
        }

        // 更新冷端补偿行的可见性
        private void UpdateBuchangVisibility()
        {
            var sensorInfo = sensorData[currentSensor];
            bool showBuchang = sensorInfo.IsThermocouple && isOutputFocused;

            BuchangLabel.IsVisible = showBuchang;
            BuchangFrame.IsVisible = showBuchang;
            BuchangUnit.IsVisible = showBuchang;
        }

        private void OnClosePanel(object sender, EventArgs e)
        {
            CalculatorPanel.IsVisible = false;
        }

        private void OnInputChanged(object sender, TextChangedEventArgs e)
        {
            if (suppressEvents || string.IsNullOrEmpty(InputEntry.Text))
                return;

            if (!double.TryParse(InputEntry.Text, out double temp))
                return;

            suppressEvents = true;

            double output;
            if (sensorData[currentSensor].IsThermocouple)
            {
                // 热电偶：温度 → 电压
                output = SensorMath.Thermocouple_TempToMv(currentSensor, temp);
                OutputEntry.Text = output.ToString("F3");
            }
            else
            {
                // 热电阻：温度 → 电阻
                output = SensorMath.RTD_TempToResistance(currentSensor, temp);
                OutputEntry.Text = output.ToString("F3");
            }

            suppressEvents = false;
        }

        private void OnOutputChanged(object sender, TextChangedEventArgs e)
        {
            if (suppressEvents || string.IsNullOrEmpty(OutputEntry.Text))
                return;

            if (!double.TryParse(OutputEntry.Text, out double value))
                return;

            suppressEvents = true;

            double temp;
            if (sensorData[currentSensor].IsThermocouple)
            {
                // 热电偶：电压 → 温度

                // temp = SensorMath.Thermocouple_MvToTemp(currentSensor, value);
                // 热电偶：电压 → 温度（考虑冷端补偿）
                double coldJunctionVoltage = SensorMath.Thermocouple_TempToMv(currentSensor, coldJunctionTemperature);
                double actualVoltage = value + coldJunctionVoltage;
                temp = SensorMath.Thermocouple_MvToTemp(currentSensor, actualVoltage);
            }
            else
            {
                // 热电阻：电阻 → 温度
                temp = SensorMath.RTD_ResistanceToTemp(currentSensor, value);
            }

            InputEntry.Text = double.IsNaN(temp) ? "—" : temp.ToString("F2");
            suppressEvents = false;
        }

   
        private void OnBuchangChanged(object sender, TextChangedEventArgs e)
        {
            if (suppressEvents || string.IsNullOrEmpty(BuchangEntry.Text))
                return;

            if (!double.TryParse(BuchangEntry.Text, out double temp))
                return;

            // 限制冷端温度范围
            if (temp < 0) temp = 0;
            if (temp > 60) temp = 60;

            coldJunctionTemperature = temp;

            // 冷端温度变化时，如果正在输入电压，则重新计算温度
            if (isOutputFocused && !string.IsNullOrEmpty(OutputEntry.Text) &&
                double.TryParse(OutputEntry.Text, out double outputValue))
            {
                OnOutputChanged(null, null);
            }
        }


    }

    public static class SensorMath
    {
        public static double RTD_TempToResistance(string type, double temp)
        {
            double R0 = type switch { "Pt1000" => 1000, "Cu50" => 50, _ => 100 };
            double A = type == "Cu50" ? 0.00428 : 0.0039083;
            double B = type == "Cu50" ? 0 : -5.775e-7;
            return R0 * (1 + A * temp + B * temp * temp);
        }

        public static double RTD_ResistanceToTemp(string type, double r)
        {
            double R0 = type switch { "Pt1000" => 1000, "Cu50" => 50, _ => 100 };
            double A = type == "Cu50" ? 0.00428 : 0.0039083;
            double B = type == "Cu50" ? 0 : -5.775e-7;

            // 处理B=0的情况（Cu50）
            if (Math.Abs(B) < 1e-10)
            {
                return (r / R0 - 1) / A;
            }

            double delta = A * A - 4 * B * (1 - r / R0);
            return delta < 0 ? double.NaN : (-A + Math.Sqrt(delta)) / (2 * B);
        }

        public static double Thermo_TempToMv_K(double temp)
        {
            // 区间 [-270, 0]°C
            if (temp >= -270 && temp <= 0)
            {
                double[] c = {
         0.0000000E+00,  0.394501280E-01, 0.236223736E-04, -0.328589068E-06,
         -0.499048287E-08, -0.675090591E-10, -0.574103274E-12, -0.310888729E-14,
         -0.104516094E-16, -0.198892669E-19, -0.163226974E-22
     };
                return PolyEval(c, temp);
            }

            // 区间 [0, 1372]°C
            if (temp > 0 && temp <= 1372)
            {
                double[] c = {
             -0.176004136E-01, 0.389212049E-01, 0.185587700E-04, -0.994575928E-07,
             0.318409457E-09, -0.560728449E-12, 0.560750590E-15, -0.320207200E-18,
             0.971511471E-22, -0.121047212E-25
                  };


                // 指数项
                double a0 = 0.118597600000E+00;
                double a1 = -0.118343200000E-03;
                double delta = temp - 126.9686;
                double expTerm = a0 * Math.Exp(a1 * delta * delta);
                return PolyEval(c, temp) + expTerm;
            }

            return double.NaN;
        }

        public static double Thermo_MvToTemp_K(double mv)
        {
            // 区间 [-5.891, 0.0] mV
            if (mv >= -5.891 && mv <= 0)
            {
                double[] d = {
            0.0000000E+00,  2.5173462E+01, -1.1662878E+00, -1.0833638E+00,
            -8.9773540E-01, -3.7342377E-01, -8.6632643E-02, -1.0450598E-02,
            -5.1920577E-04
        };
                return PolyEval(d, mv);
            }

            // 区间 [0.0, 20.644] mV
            if (mv > 0 && mv <= 20.644)
            {
                double[] d = {
            0.000000E+00,  2.508355E+01, 7.860106E-02, -2.503131E-01,
            8.315270E-02, -1.228034E-02, 9.804036E-04, -4.413030E-05,
            1.057734E-06, -1.052755E-08
        };
                return PolyEval(d, mv);
            }

            // 区间 [20.644, 54.886] mV
            if (mv > 20.644 && mv <= 54.886)
            {
                double[] d = {
            -1.318058E+02, 4.830222E+01, -1.646031E+00,
            5.464731E-02, -9.650715E-04, 8.802193E-06,
            -3.110810E-08
        };
                return PolyEval(d, mv);
            }

            return double.NaN;
        }

        private static double PolyEval(double[] coeffs, double x)
        {
            double sum = 0;
            for (int i = 0; i < coeffs.Length; i++)
                sum += coeffs[i] * Math.Pow(x, i);
            return sum;
        }


        public static double Thermo_MvToTemp_E(double mv)
        {
            // 区间 [-8.825, 0.0] mV
            if (mv >= -8.825 && mv <= 0)
            {
                double[] d = {
                0.0000000,
                1.6977288E-02,
                -4.3514970E-07,
                -1.5859697E-10,
                -9.2502871E-14,
                -2.6084314E-17,
                -4.1360199E-21,
                -3.4034030E-25,
                -1.1564890E-29,
        };
                return PolyEval(d, mv * 1000);
            }

            // 区间 [0.0, 76.373] mV
            if (mv > 0 && mv <= 76.373)
            {
                double[] d = {
                 0.0000000,
                1.7057035E-02,
                -2.3301759E-07,
                6.5435585E-12,
                -7.3562749E-17,
                -1.7896001E-21,
                8.4036165E-26,
                -1.3735879E-30,
                1.0629823E-35,
                 -3.2447087E-41
        };
                return PolyEval(d, mv * 1000);
            }

            return double.NaN;
        }

        public static double Thermo_MvToTemp_S(double mv)
        {
            // 区间 [-0.236, 1.874] mV
            if (mv >= -0.236 && mv <= 1.874)
            {
                double[] d = {
                0.0000000E+00,  1.84949460e-01,-8.0050462e-05, 1.02237430e-07,
                -1.52248592e-10, 1.88821343e-13, -1.5985941e-16, 8.23027880e-20,
                -2.34181944e-23, 2.79786260e-27, };
                return PolyEval(d, mv*1000);
            }

            // 区间 [1.874, 18.693] mV
            if (mv > 1.874 && mv <= 11.95)
            {
                double[] d = {
               1.291507177e01,
                1.466298863e-01,
                -1.534713402e-05,
                3.145945973e-09,
                -4.163257839e-13,
                3.187963771e-17,
                -1.291637500e-21,
                2.183475087e-26,
                -1.447379511e-31,
                8.211272125e-36,
                };
                return PolyEval(d, mv*1000);
            }
            // 区间 [10.332, 17.536] mV
            if (mv > 10.332 && mv <= 17.536)
            {
                double[] d = {
               -8.087801117e1,
                1.621573104e-1,
                -8.536869453e-6,
                4.719686976e-10,
                -1.441693666e-14,
                2.081618890e-19,
                };
                return PolyEval(d, mv * 1000);
            }
            // 区间 [10.332, 17.536] mV
            if (mv > 17.536 && mv <= 18.693)
            {
                double[] d = {
               5.333875126e4,
                -1.235892298e1,
                1.092657613e-3,
                -4.265693686e-8,
                6.247205420e-13,

                };
                return PolyEval(d, mv * 1000);
            }

            return double.NaN;
        }

        public static double Thermo_MvToTemp_B(double mv)
        {
            // 区间 [0.291, 2.431] mV
            if (mv >= 0.291 && mv <= 2.431)
            {
                double[] d = {
            9.8423321E+01,  6.9971500E-01, -8.4765304E-04,
            1.0052644E-06, -8.3345952E-10, 4.5508542E-13,
            -1.5523037E-16, 2.9886750E-20, -2.4742860E-24
        };
                return PolyEval(d, mv*1000);
            }

            // 区间 [2.431, 13.820] mV
            if (mv > 2.431 && mv <= 13.820)
            {
                double[] d = {
            2.1315071E+02,  2.8510504E-01, -5.2742887E-05,
            9.9160804E-09, -1.2965303E-12, 1.1195870E-16,
            -6.0625199E-21, 1.8661696E-25, -2.4878585E-30
        };
                return PolyEval(d, mv*1000);
            }

            return double.NaN;
        }

        public static double Thermo_MvToTemp_R(double mv)
        {
            // 区间 [-0.226, 1.923] mV
            if (mv >= -0.226 && mv <= 1.923)
            {
                double[] d = {
            0.0000000,            // d0
            1.8891380E-01,        // d1
            -9.3835290E-05,       // d2
            1.3068619E-07,        // d3
            -2.2703580E-10,       // d4
            3.5145659E-13,        // d5
            -3.8953900E-16,       // d6
            2.8239471E-19,        // d7
            -1.2607281E-22,       // d8
            3.1353611E-26,        // d9
            -3.3187769E-30        // d10
        };
                return PolyEval(d, mv*1000);
            }

            // 区间2: 1.923mV ~ 13.228mV → 250°C ~ 1200°C
            if (mv > 1.923 && mv <= 13.228)
            {
                double[] d = {
            1.334584505E+01,      // d0
            1.472644573E-01,      // d1
            -1.844024844E-05,     // d2
            4.031129726E-09,      // d3
            -6.249428360E-13,     // d4
            6.468412046E-17,      // d5
            -4.458750426E-21,     // d6
            1.994710146E-25,      // d7
            -5.313401790E-30,     // d8
            6.481976217E-35       // d9
        };
                return PolyEval(d, mv*1000);
            }

            // 区间3: 11.361mV ~ 19.739mV → 1064°C ~ 1664.5
            if (mv > 11.361 && mv <= 19.739)
            {
                double[] d = {
            -8.199599416E+01,     // d0
            1.553962042E-01,      // d1
            -8.342197663E-06,     // d2
            4.279433549E-10,      // d3
            -1.191577910E-14,     // d4
            1.492290091E-19       // d5
        };
                return PolyEval(d, mv * 1000);
            }

            // 区间4: 19.739mV ~ 21.103mV → 1664.5°C ~ 1768.1°C
            if (mv > 19.739 && mv <= 21.103)
            {
                double[] d = {
            3.406177836E+04,      // d0
            -7.023729171E+00,     // d1
            5.582903813E-04,      // d2
            -1.952394635E-08,     // d3
            2.560740231E-13       // d4
        };
                return PolyEval(d, mv * 1000);
            }


            return double.NaN;
        }

        public static double Thermo_TempToMv_E(double temp)
        {
            // 区间：[-270°C, 0°C]
            if (temp >= -270 && temp <= 0)
            {
                double[] c = {
                0.0000000000E+00,
                5.8665508708E-02,
                4.5410977124E-05,
                -7.7998048686E-07,
                -2.5800160843E-08,
                -5.9452583057E-10,
                -9.3214058667E-12,
                -1.0287605534E-13,
                -8.0370123621E-16,
                -4.3979497391E-18,
                -1.6414776355E-20,
                -3.9673619516E-23,
                -5.5827328721E-26,
                -3.4657842013E-29
        };
                return PolyEval(c, temp);
            }

            // 区间：[0°C, 1000°C]
            if (temp > 0 && temp <= 1000)
            {
                double[] c = {
            0.0000000000E+00,
                5.8665508710E-02,
                4.5032275582E-05,
                2.8908407212E-08,
                -3.3056896652E-10,
                6.5024403270E-13,
                -1.9197495504E-16,
                -1.2536600497E-18,
                2.1489217569E-21,
                -1.4388041782E-24,
                3.5960899481E-28
        };
                return PolyEval(c, temp);
            }

            return double.NaN;
        }

        public static double Thermo_TempToMv_S(double temp)
        {
            // 区间：[-50°C, 1064.18°C]
            if (temp >= -50 && temp <= 1064.18)
            {
                double[] c = {
                0.000000000000E+00,  
                5.40313308631e-03,
                1.25934289740e-05,
                -2.32477968689e-08,
                3.22028823036e-11,
                -3.31465196389e-14,
                2.55744251786e-17,
                -1.25068871393e-20,
                2.71443176145e-24,
        };
                return PolyEval(c, temp);
            }

            // 区间：[1064.18°C, 1664.5°C]
            if (temp > 1064.18 && temp <= 1664.5)
            {
                double[] c = {
            0.132900444085E+01,  0.334509311344E-02,  0.654805192818E-05,
            -0.164856259209E-08, 0.129989605174E-13
        };
                return PolyEval(c, temp);
            }

            // 区间：[1664.5°C, 1768.1°C]
            if (temp > 1664.5 && temp <= 1768.1)
            {
                double[] c = {
            0.146628232636E+03, -0.258430516752E+00,  0.163693574641E-03,
            -0.330439046987E-07, -9.43223690612E-015
        };
                return PolyEval(c, temp);
            }

            return double.NaN;
        }

        public static double Thermo_TempToMv_B(double temp)
        {
            // 区间：[250°C, 700°C]
            if (temp >= 0 && temp <= 630.615)
            {
                double[] c = {

            0,-2.4650818346e-04, 5.9040421171e-06,-1.3257931636e-09,
            1.5668291901e-12,-1.6944529240e-15,6.2990347094e-19
        };
                return PolyEval(c, temp);
            }

            // 区间：[700°C, 1820°C]
            if (temp > 630.615 && temp <= 1820)
            {
                double[] c = {
            -3.8938168621,          2.8571747470e-02,     -8.4885104785e-05,
            1.5785280164e-07,    -1.683544864e-10,      1.1109794013e-13,   
            -4.4515431033e-17,   9.8975640821e-21,    - 9.3791330289e-25,
        };
                return PolyEval(c, temp);
            }

            return double.NaN;
        }

        public static double Thermo_TempToMv_R(double temp)
        {
            // 区间：[-50°C, 1064.18°C]
            // 区间：[-50°C, 1064.18°C]
            if (temp >= -50 && temp <= 1064.18)
            {
                double[] c = {
            0.000000000000E+00,   // c0
            5.28961729765E-03,    // c1
            1.39166589782E-05,    // c2
            -2.38855693017E-08,   // c3
            3.56916001063E-11,    // c4
            -4.62347666298E-14,   // c5
            5.00777441034E-17,    // c6
            -3.73105886191E-20,   // c7
            1.57716482367E-23,    // c8
            -2.81038625251E-27    // c9
        };
                return PolyEval(c, temp);
            }

            // 区间：[1064.18°C, 1664.5°C]
            if (temp > 1064.18 && temp <= 1664.5)
            {
                double[] c = {
             2.95157925316,    // c0  
            -2.52061251332E-03,   // c1
            1.59564501865E-05,    // c2
            -7.64085947576E-09,   // c3
            2.05305291024E-12,    // c4
            -2.93359668173E-16    // c5
           
            //0.295157925, 0.02134648781, -0.000001507512057, 0.000000003011773947, -0.000000000002373587333, 0.0000000000000005572980832, -131.8058, -0.0001332018


        };
                return PolyEval(c, temp);
            }

            // 区间：[1664.5°C, 1768.1°C]
            if (temp > 1664.5 && temp <= 1768.1)
            {
                double[] c = {
            1.52232118209E+02,    // c0
            -2.68819888545E-01,   // c1
            1.71280280471E-04,    // c2
            -3.45895706453E-08,   // c3
            -9.34633971046E-15    // c4
        };
            
                return PolyEval(c, temp);
            }

            return double.NaN;
        }

        public static double Thermo_TempToMv_J(double temp)
        {
            // 区间 [-200, 760]°C
            if (temp >= -210 && temp <= 760)
            {
                double[] c = {
                 0.0000000000E0,
                5.0381187815E-02,
                3.0475836930E-05,
                -8.5681065720E-08,
                1.3228195295E-10,
                -1.7052958337E-13,
                2.0948090697E-16,
                -1.2538395336E-19,
                1.5631725697E-23,
     };
                return PolyEval(c, temp);
            }

            // 区间 [760, 1200]°C
            if (temp >760 && temp <= 1200)
            {
                double[] c = {
            2.9645625681E+02,
            -1.4976127786E00,
            3.1787103924E-03,
            -3.1847686701E-06,
            1.5720819004E-09,
            -3.0691369056E-13,
                  };

                return PolyEval(c, temp) ;
            }

            return double.NaN;
        }

        public static double Thermo_MvToTemp_J(double mv)
        {
            // 区间 [-8.095, 0.0] mV
            if (mv >= -8.095 && mv <= 0)
            {
                double[] d = {
                0.0000000,
                1.9528268E-2,
                -1.2286185E-6,
                -1.0752178E-9,
                -5.9086933E-13,
                -1.7256713E-16,
                -2.8131513E-20,
                -2.3963370E-24,
                -8.3823321E-29,
        };
                return PolyEval(d, mv*1000);
            }

            // 区间 [0.0, 42.919] mV
            if (mv > 0 && mv <= 42.919)
            {
                double[] d = {
                    0.000000,
                    1.978425E-2,
                    -2.001204E-7,
                    1.036969E-11,
                    -2.549687E-16,
                    3.585153E-21,
                    -5.344285E-26,
                    5.099890E-31,

        };
                return PolyEval(d, mv*1000);
            }

            // 区间 [20.644, 54.886] mV
            if (mv > 42.919 && mv <= 69.553)
            {
                double[] d = {
                -3.11358187E3,
                3.00543684E-1,
                -9.94773230E-6,
                1.70276630E-10,
                -1.43033468E-15,
                4.73886084E-21,
        };
                return PolyEval(d, mv * 1000);
            }

            return double.NaN;
        }


        public static double Thermo_TempToMv_T(double temp)
        {
            // 区间 [-270, 400]°C
            if (temp >= -270 && temp <= 0)
            {
                double[] c = {
                    0.0000000000E+00, 3.8748106364E-02, 4.4194434347E-05,
                    1.1844323105E-07, 2.0032973554E-08, 9.0138019559E-10, 
                    2.2651156593E-11, 3.6071154205E-13, 3.8493939883E-15, 
                    2.8213521925E-17, 1.4251594779E-19, 4.8768662286E-22, 
                    1.0795539270E-24, 1.3945027062E-27, 7.9795153927E-31
     };
                return PolyEval(c, temp);
            }

            // 区间 [760, 1200]°C
            if (temp > 0&& temp <= 400)
            {
                double[] c = {
                     0.0000000000E+00,
                     3.8748106364E-02, 3.3292227880E-05, 2.0618243404E-07, 
                    -2.1882256846E-09, 1.0996880928E-11, -3.0815758772E-14,
                    4.5479135290E-17, -2.7512901673E-20
                  };

                return PolyEval(c, temp);
            }

            return double.NaN;
        }

        public static double Thermo_MvToTemp_T(double mv)
        {
            // 区间 [-8.095, 0.0] mV
            if (mv >= -5.603 && mv <= 0)
            {
                double[] d = {
                    0,
               2.5949192E-02,
                -2.1316967E-07,
                7.9018692E-10,
                4.2527777E-13,
                1.3304473E-16,
                2.0241446E-20,
                1.2668171E-24

                  };
                return PolyEval(d, mv * 1000);
            }

            // 区间 [0.0, 42.919] mV
            if (mv > 0 && mv <= 20.782)
            {
                double[] d = {
                    0.000000,
                    2.592800E-02,
                    -7.602961E-07,
                    4.637791E-11,
                    -2.165394E-15,
                    6.048144E-20,
        };
                return PolyEval(d, mv * 1000);
            }

            return double.NaN;
        }


        public static double Thermo_TempToMv_N(double temp)
        {
            // 区间 [-200, 760]°C
            if (temp >= -270 && temp <= 0)
            {
                double[] c = {
                0.0000000000E+00, 2.6159105962E-02, 1.0957484228E-05,
                    -9.3841111554E-08, -4.6412039759E-11, -2.6303357716E-12,
                    -2.2653438003E-14, -7.6089300791E-17, -9.3419667835E-20
     };
                return PolyEval(c, temp);
            }

            // 区间 [760, 1200]°C
            if (temp > 0 && temp <= 1300)
            {
                double[] c = {
                    0.0000000000E+00, 2.5929394601E-02, 1.5710141880E-05,
                    4.3825627237E-08, -2.5261169794E-10, 6.4311819339E-13, 
                    -1.0063471519E-15, 9.9745338992E-19, -6.0863245607E-22,
                    2.0849229339E-25, -3.0682196151E-29
                  };

                return PolyEval(c, temp);
            }

            return double.NaN;
        }

        public static double Thermo_MvToTemp_N(double mv)
        {
            // 区间 [-8.095, 0.0] mV
            if (mv >= -3.99 && mv <= 0)
            {
                double[] d = {
                0.0000000E+00, 3.8436847E-02, 1.1010485E-06, 5.2229312E-09, 
                7.2060525E-12, 5.8488586E-15, 2.7754916E-18, 7.7075166E-22, 1.1582665E-25, 7.3138868E-30
        };
                return PolyEval(d, mv * 1000);
            }

            // 区间 [0.0, 42.919] mV
            if (mv > 0 && mv <= 20.613)
            {
                double[] d = {
                   0.00000E+00, 3.86896E-02, -1.08267E-06, 4.70205E-11,
                    -2.12169E-18, -1.17272E-19, 5.39280E-24, -7.98156E-29
        };
                return PolyEval(d, mv * 1000);
            }

            // 区间 [20.644, 54.886] mV
            if (mv > 20.613 && mv <= 47.513)
            {
                double[] d = {
               1.972485E+01, 3.300943E-02, -3.915159E-07, 9.855391E-12, -1.274371E-16, 7.767022E-22
        };
                return PolyEval(d, mv * 1000);
            }

            if (mv > 0 && mv <= 47.513)
            {
                double[] d = {
                0E+00, 3.8783277E-02, -1.1612344E-06, 6.9525655E-11, -3.0090077E-15, 
                8.8311584E-20,-1.6213839E-24, 1.6693362E-29, -7.3117540E-35
        };
                return PolyEval(d, mv * 1000);
            }

            return double.NaN;
        }

        //调用接口方法TempToMv
        public static double Thermocouple_TempToMv(string type, double temp)
        {
            return type switch
            {
                "K" => Thermo_TempToMv_K(temp),
                "E" => Thermo_TempToMv_E(temp),
                "S" => Thermo_TempToMv_S(temp),
                "B" => Thermo_TempToMv_B(temp),
                "R" => Thermo_TempToMv_R(temp),
                "J" => Thermo_TempToMv_J(temp),
                "T" => Thermo_TempToMv_T(temp),
                "N" => Thermo_TempToMv_N(temp),
                _ => double.NaN
            };
        }

        public static double Thermocouple_MvToTemp(string type, double temp)
        {
            return type switch
            {
                "K" => Thermo_MvToTemp_K(temp),
                "E" => Thermo_MvToTemp_E(temp),
                "S" => Thermo_MvToTemp_S(temp),
                "B" => Thermo_MvToTemp_B(temp),
                "R" => Thermo_MvToTemp_R(temp),
                "J" => Thermo_MvToTemp_J(temp),
                "T" => Thermo_MvToTemp_T(temp),
                "N" => Thermo_MvToTemp_N(temp),
                _ => double.NaN
            };
        }



    }


  
}