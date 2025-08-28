
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using NPOI.POIFS.Properties;
using Org.BouncyCastle.Crypto.Digests;
using System;

namespace MauiApp2.page
{
    public partial class TwoFlangePage : ContentPage
    {
        // 模型参数
        private double _density = 1000;       // 介质密度 (kg/m³)
        private double _fillDensity = 950;    // 填充液密度 (kg/m³)
        private double _flangeDistance = 2.5; // 双法兰中心距 (m)
        private double _currentLevel = 1.25;  // 当前液位 (m)
        double percent = 0;

        // 计算结果
        private double _rangeMin = 0;
        private double _rangeMax = 100;
        private double _zeroPoint = 0;
        private double _fullPoint = 0;
        private double _migration = 0;
        private double _currentOutput = 12.0;
        private double _currentDeltaP = 0;

        // 添加标志位防止递归更新
        private bool _isInternalUpdate = false;

        // 添加浮动窗口显示状态
        private bool _hasUserInput = false;
        //private bool _isFirstCalculation = true;
        // 添加液位拖动标志
        private bool _isDraggingLevel = false;
        public TwoFlangePage()
        {
            InitializeComponent();

            // 初始化绘图
            TankDrawingView.Drawable = new TankDrawable(this);

            // 添加图形区域的触摸事件
            TankDrawingView.StartInteraction += OnDrawingStartInteraction;
            TankDrawingView.DragInteraction += OnDrawingDragInteraction;
            TankDrawingView.EndInteraction += OnDrawingEndInteraction;

            // 初始计算但不显示窗口
            CalculateParameters();

        }
        // 添加存储绘图区域尺寸的字段
        private float _flangeY2;
        private RectF _tankRect;

        // 添加这个方法获取罐体位置
        public void SetTankDimensions(RectF tankRect, float flangeY2)
        {
            _tankRect = tankRect;
            _flangeY2 = flangeY2;
        }

        // 图形区域触摸开始
        private void OnDrawingStartInteraction(object sender, TouchEventArgs e)
        {
            PointF touchPoint = e.Touches[0];

            // 检查是否触摸到液位标记线
            if (IsTouchingLevelMarker(touchPoint))
            {
                _isDraggingLevel = true;
                ((TankDrawable)TankDrawingView.Drawable).IsDragging = true;
                TankDrawingView.Invalidate();
                UpdateLevelFromPoint(touchPoint.Y);
            }
        }

        // 图形区域拖动
        private void OnDrawingDragInteraction(object sender, TouchEventArgs e)
        {
            if (_isDraggingLevel)
            {
                PointF touchPoint = e.Touches[0];
                UpdateLevelFromPoint(touchPoint.Y);
            }
        }

        // 图形区域触摸结束
        private void OnDrawingEndInteraction(object sender, TouchEventArgs e)
        {
            if (_isDraggingLevel)
            {
                _isDraggingLevel = false;
                ((TankDrawable)TankDrawingView.Drawable).IsDragging = false;
                TankDrawingView.Invalidate(); // 刷新绘图
            }
        }

        // 检查是否触摸到液位标记线
        private bool IsTouchingLevelMarker(PointF touchPoint)
        {
            if (_tankRect.IsEmpty) return false;

            // 获取当前液位位置
            var drawable = (TankDrawable)TankDrawingView.Drawable;
            float currentY = drawable.CurrentLevelY;

            // 创建标记线的触摸区域（上下10像素范围内）
            RectF markerArea = new RectF(
                _tankRect.Left - 20,
                currentY - 10,
                _tankRect.Width + 40,
                20
            );

            return markerArea.Contains(touchPoint);
        }

        // 根据触摸点更新液位
        private void UpdateLevelFromPoint(float touchY)
        {
            if (_tankRect.IsEmpty) return;

            // 计算液位百分比 (0-100)
            float percent = 100 * (1 - (touchY - _tankRect.Top) / (_tankRect.Height * 0.8f));
            percent = Math.Clamp(percent, 0, 100);

            // 更新液位
            UpdateLevel(percent);
        }

        // 获取液位标记线区域（用于触摸检测）
        private RectF GetLiquidLevelMarkerArea()
        {
            // 这些值需要根据实际绘图区域调整
            float tankX = (float)(Width * 0.1);
            float tankWidth = (float)(Width * 0.3);
            float tankTop = (float)((Height - 40) * 0.1); // 留出底部空间

            return new RectF(tankX - 20, tankTop, tankWidth + 40, (float)(Height * 0.8));
        }

        // 增加液位按钮
        private void OnIncreaseLevelClicked(object sender, EventArgs e)
        {
            double currentPercent = double.Parse(LevelPercentLabel.Text);
            double newPercent = Math.Clamp(currentPercent + 25, 0, 100);
            UpdateLevel(newPercent);
        }

        // 减少液位按钮
        private void OnDecreaseLevelClicked(object sender, EventArgs e)
        {
            double currentPercent = double.Parse(LevelPercentLabel.Text);
            double newPercent = Math.Clamp(currentPercent - 25, 0, 100);
            UpdateLevel(newPercent);
        }

        // 更新液位方法
        private void UpdateLevel(double percent)
        {
            // 更新显示
            LevelPercentLabel.Text = percent.ToString("F0");

            // 计算实际液位
            _currentLevel = (percent / 100) * _flangeDistance;

            // 重新计算参数
            CalculateParameters();

            // 更新绘图
            TankDrawingView.Invalidate();
        }
    
    // ... 其他现有方法保持不变 ...



        private void OnInputChanged(object sender, EventArgs e)
        {
            // 标记用户已输入
            _hasUserInput = true;
            // 从输入框获取参数
            double.TryParse(DensityInput.Text, out _density);
            double.TryParse(FillDensityInput.Text, out _fillDensity);
            double.TryParse(FlangeDistanceInput.Text, out _flangeDistance);

            // 计算参数
            CalculateParameters();

            // 更新绘图
            TankDrawingView.Invalidate();
        }
        private void CalculateParameters()
        {
            const double g = 9.8; // 重力加速度 (m/s²)

            // 计算量程范围
            _zeroPoint = -_fillDensity * g * _flangeDistance / 1000; // kPa
            _fullPoint = (_density * g * _flangeDistance - _fillDensity * g * _flangeDistance) / 1000; // kPa
            _rangeMin = _zeroPoint;
            _rangeMax = _fullPoint;

            // 迁移量
            _migration = Math.Abs(-_zeroPoint);

            // 当前差压
            _currentDeltaP = (_density * g * _currentLevel - _fillDensity * g * _flangeDistance) / 1000;

            // 计算输出电流 (4-20mA)
            double range = _rangeMax - _rangeMin;
            _currentOutput = 4 + 16 * ((_currentDeltaP - _rangeMin) / range);


            // 更新液位控制区显示
            // 更新滑块值（双向绑定）
             percent = (_currentLevel / _flangeDistance) * 100;
            LevelPercentLabel.Text = $"{percent:F2}";
            if (!_isInternalUpdate)
            {
                _isInternalUpdate = true;
                //percent = (_currentLevel / _flangeDistance) * 100;
                //LevelSlider.Value = Math.Clamp(percent, 0, 100);
                _isInternalUpdate = false;
            }

            CurrentDeltaPLabel.Text = $"{_currentDeltaP:F2} ";
            CurrentHeightLabel.Text = $"{_currentLevel:F2}";
            CurrentOutputLabel.Text = $"{_currentOutput:F2} ";
            //// 更新数码管显示
            //CurrentDeltaPDisplay.Value = $"{_currentDeltaP:F2}";
            //CurrentHeightDisplay.Value = $"{_currentLevel:F2}";
            //CurrentOutputDisplay.Value = $"{_currentOutput:F2}";
            // 显示计算结果浮动窗口
            // 显示计算结果浮动窗口（仅在用户输入后）
            // 仅在用户输入后显示结果窗口
            if (_hasUserInput)
            {
                ShowCalculationResults();
            }
        }
        private void ShowCalculationResults()
        {
            // 清除旧内容
            ResultContainer.Children.Clear();

            // 添加计算结果项
            AddResultItem("量程", "ΔP = ρ₁ × g × H0", $"{(_rangeMax - _rangeMin):F2} kPa");
            AddResultItem("零位值", "P₀ = -ρ₀ × g × H0", $"{_zeroPoint:F2} kPa");
            AddResultItem("满位值", "P₁ = (ρ₁ - ρ₀) × g × H0", $"{_fullPoint:F2} kPa");
            string A = "";
            if (_zeroPoint<0)
            { A = "负"; }
            else A = "正";
            AddResultItem($"{A}迁移量", "P_m = ρ₀ × g × H0", $"{_migration:F2} kPa");
            

            // 显示浮动窗口
            FloatingContainer.IsVisible = true;

            // 添加简单动画
            ResultFrame.Scale = 0.9;
            ResultFrame.Opacity = 0;
            ResultFrame.FadeTo(1, 250);
            ResultFrame.ScaleTo(1, 250, Easing.SpringOut);
        }


        private void AddResultItem(string title, string formula, string result)
        {
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Star }
                },
                RowSpacing = 5
            };

            // 标题
            var titleLabel = new Label
            {
                Text = title,
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.White,
                VerticalOptions = LayoutOptions.Center
            };
            grid.Add(titleLabel, 0, 0);

            // 公式
            var formulaLabel = new Label
            {
                Text = formula,
                FontSize = 14,
                TextColor = Color.FromArgb("#B0BEC5"),
                VerticalOptions = LayoutOptions.Center
            };
            grid.Add(formulaLabel, 0, 1);

            // 结果
            var resultLabel = new Label
            {
                Text = result,
                FontSize = 16,
                TextColor = Color.FromArgb("#FFC107"),
                FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Center
            };
            grid.Add(resultLabel, 1, 0);
            Grid.SetRowSpan(resultLabel, 2);

            // 分隔线
            var separator = new BoxView
            {
                HeightRequest = 1,
                BackgroundColor = Color.FromArgb("#555555"),
                Margin = new Thickness(0, 10, 0, 5)
            };

            // 添加到容器
            ResultContainer.Children.Add(grid);
            ResultContainer.Children.Add(separator);
        }

        private void OnCloseResultClicked(object sender, EventArgs e)
        {
            _hasUserInput = false;
            // 关闭浮动窗口（带简单动画）
            ResultFrame.FadeTo(0, 200);
            ResultFrame.ScaleTo(0.9, 200).ContinueWith(t =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    FloatingContainer.IsVisible = false;
                });
            });
        }


        // 获取当前液位百分比用于绘图
        public double GetLiquidLevelPercent() => percent ;

        // 获取法兰距离用于绘图
        public double GetFlangeDistance() => _flangeDistance;

        // 获取当前差压值
        public double GetCurrentDeltaP() => _currentDeltaP;

        // 获取当前输出电流
        public double GetCurrentOutput() => _currentOutput;

        // 获取当前液位高度
        public double GetCurrentLevel() => _currentLevel;


    }

    // 自定义绘图类 - 绘制罐体和双法兰
    public class TankDrawable : IDrawable
    {
        private readonly TwoFlangePage _page;

        // 添加当前液位Y坐标属性
        public float CurrentLevelY { get; private set; }
        public bool IsDragging { get; set; }

        public TankDrawable(TwoFlangePage page)
        {
            _page = page;
        }


        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            // 设置画布尺寸
            float width = dirtyRect.Width;
            float height = dirtyRect.Height - 40; // 留出底部空间

            // 计算罐体尺寸和位置
            float tankWidth = width * 0.3f;
            float tankHeight = height * 0.8f;
            float tankX = width * 0.1f;
            float tankY = (height - tankHeight) / 2;

            // 保存罐体矩形
            RectF tankRect = new RectF(tankX, tankY, tankWidth, tankHeight);

            // 获取法兰位置
            float flangeY1 = tankY + tankHeight * 0.1f; // 上法兰中心点
            float flangeY2 = tankY + tankHeight * 0.9f; // 下法兰中心点

            // 计算测量区域高度
            float measureHeight = flangeY2 - flangeY1;

            // 绘制罐体外框
            canvas.StrokeColor = Colors.White;
            canvas.StrokeSize = 2;
            canvas.DrawRectangle(tankRect);

            // 绘制底部固定液体区域（下法兰中心点以下）
            canvas.FillColor = Color.FromArgb("#2E7D32"); // 深绿色
            canvas.FillRectangle(tankX, flangeY2, tankWidth, tankY + tankHeight - flangeY2);

            // 绘制测量区域液位
            double levelPercent = _page.GetLiquidLevelPercent();
            float liquidHeight = measureHeight * (float)(levelPercent / 100);

            // 保存当前液位Y坐标
            CurrentLevelY = flangeY2 - liquidHeight;

            canvas.FillColor = Color.FromArgb("#4CAF50"); // 绿色
            canvas.FillRectangle(tankX, CurrentLevelY, tankWidth, liquidHeight);

            // 绘制测量区域刻度
            canvas.StrokeColor = Colors.White.WithAlpha(0.7f);
            canvas.StrokeSize = 1;
            canvas.StrokeDashPattern = new float[] { 2, 2 };

            // 只在测量区域绘制刻度
            for (int i = 0; i <= 100; i += 10)
            {
                float levelY = flangeY2 - (measureHeight * i / 100);
                canvas.DrawLine(tankX, levelY, tankX + tankWidth, levelY);

                // 刻度标签
                canvas.FontSize = 12;
                canvas.FontColor = Colors.White;
                canvas.DrawString($"{i}%", tankX - 30, levelY - 8, HorizontalAlignment.Right);
            }

            // 绘制当前液位标记
            DrawLevelMarker(canvas, tankRect, CurrentLevelY);

            // 绘制双法兰和连接线
            DrawFlanges(canvas, tankX + tankWidth, tankY, tankHeight, flangeY1, flangeY2);

            // 绘制变送器
            DrawTransmitter(canvas, tankX + tankWidth + 120, tankY + tankHeight, flangeY1, flangeY2);

            // 传递罐体尺寸给页面
            _page.SetTankDimensions(tankRect, flangeY2);
        }

        private void DrawLevelMarker(ICanvas canvas, RectF tankRect, float currentY)
        {
            // 绘制当前液位标记（拖动时加粗）
            canvas.StrokeColor = Colors.Yellow;
            canvas.StrokeSize = IsDragging ? 4 : 2;
            canvas.StrokeDashPattern = null;

            // 绘制标记线
            canvas.DrawLine(tankRect.Left - 15, currentY, tankRect.Right + 15, currentY);

            // 添加三角形端点（拖动时改变颜色）
            canvas.FillColor = IsDragging ? Colors.Orange : Colors.Yellow;

            // 左侧三角形
            var leftTriangle = new PathF();
            leftTriangle.MoveTo(tankRect.Left - 15, currentY - 5);
            leftTriangle.LineTo(tankRect.Left - 5, currentY);
            leftTriangle.LineTo(tankRect.Left - 15, currentY + 5);
            leftTriangle.Close();
            canvas.FillPath(leftTriangle);

            // 右侧三角形
            var rightTriangle = new PathF();
            rightTriangle.MoveTo(tankRect.Right + 15, currentY - 5);
            rightTriangle.LineTo(tankRect.Right + 5, currentY);
            rightTriangle.LineTo(tankRect.Right + 15, currentY + 5);
            rightTriangle.Close();
            canvas.FillPath(rightTriangle);
        }




        private void DrawTank(ICanvas canvas, float x, float y, float width, float height)
        {
            // 获取法兰位置
            float flangeY1 = y + height * 0.1f; // 上法兰中心点
            float flangeY2 = y + height * 0.9f; // 下法兰中心点

            // 计算测量区域高度
            float measureHeight = flangeY2 - flangeY1;

            // 绘制罐体外框
            canvas.StrokeColor = Colors.White;
            canvas.StrokeSize = 2;
            canvas.DrawRectangle(x, y, width, height);

            // 绘制底部固定液体区域（下法兰中心点以下）
            canvas.FillColor = Color.FromArgb("#2E7D32"); // 深绿色
            canvas.FillRectangle(x, flangeY2, width, y + height - flangeY2);

            // 绘制测量区域液位
            double levelPercent = _page.GetLiquidLevelPercent();
            float liquidHeight = measureHeight * (float)(levelPercent / 100);

            canvas.FillColor = Color.FromArgb("#4CAF50"); // 绿色
            canvas.FillRectangle(x, flangeY2 - liquidHeight, width, liquidHeight);

            // 绘制测量区域刻度
            canvas.StrokeColor = Colors.White.WithAlpha(0.7f);
            canvas.StrokeSize = 1;
            canvas.StrokeDashPattern = new float[] { 2, 2 };

            // 只在测量区域绘制刻度
            for (int i = 0; i <= 100; i += 10)
            {
                float levelY = flangeY2 - (measureHeight * i / 100);
                canvas.DrawLine(x, levelY, x + width, levelY);

                // 刻度标签
                canvas.FontSize = 12;
                canvas.FontColor = Colors.White;
                canvas.DrawString($"{i}%", x - 30, levelY - 8, HorizontalAlignment.Right);
            }

            // 绘制当前液位标记
            canvas.StrokeColor = Colors.Yellow;
            canvas.StrokeSize = 2;
            canvas.StrokeDashPattern = null;
            float currentY = flangeY2 - liquidHeight;
            canvas.DrawLine(x - 10, currentY, x + width + 10, currentY);
        }


        float hx = 0;
        private OneFlangePage oneFlangePage;

        private void DrawFlanges(ICanvas canvas, float flangeX, float tankY, float tankHeight, float flangeY1, float flangeY2)
        {
            // 上下法兰位置
            float flangeSize = 20;
            flangeY1 = tankY + tankHeight * 0.1f; // 上法兰
            flangeY2 = tankY + tankHeight * 0.9f; // 下法兰

            // 绘制法兰矩形
            canvas.FillColor = Colors.Gray;
            canvas.StrokeColor = Colors.Red;
            canvas.StrokeSize = 1;

            canvas.FillRectangle(flangeX, flangeY1 - flangeSize / 2, flangeSize, flangeSize); // 上法兰
            canvas.FillRectangle(flangeX, flangeY2 - flangeSize / 2, flangeSize, flangeSize); // 下法兰

            // 绘制连接线（罐体法兰 → 变送器 H/L）
            float connectorX_H = flangeX + flangeSize;//flangeX + flangeSize + 100; // H 接口处折线点
            float connectorX_L = flangeX + flangeSize + 140; // L 接口处折线点
            hx = connectorX_H;
           

            canvas.StrokeDashPattern = null;

            // 绘制尺寸标注：H、H1、H2、H3（右侧）
            float labelX = flangeX + flangeSize + 180;
            float tankTop = tankY;
            float tankBottom = tankY + tankHeight;
            DrawDimension(canvas, "H0", flangeY1, flangeY2, connectorX_H);
            DrawDimension(canvas, "H1", flangeY2, flangeY2 + 64, connectorX_H+30);
            DrawDimension(canvas, "H2", tankTop, flangeY1, connectorX_H);
            DrawDimension(canvas, "H3", flangeY2, tankBottom, connectorX_H);
        }

       
        private void DrawTransmitter(ICanvas canvas, float x, float baseY, float flangeY1, float flangeY2)
        {
            // 元素尺寸设定
            float radius = 20;
            float boxW = 20;
            float boxH = 14;
            float spacing = 0;

            // 接口矩形并排布局
            float totalBoxWidth = boxW * 2 + spacing;
            float boxX1 = x - totalBoxWidth / 2;
            float boxX2 = boxX1 + boxW + spacing;
            float boxY = baseY+ boxH+ radius/2; 
            
            var boxHRect = new RectF(boxX1, boxY, boxW, boxH); // H 接口矩形（左）
            var boxLRect = new RectF(boxX2, boxY, boxW, boxH); // L 接口矩形（右）

            // 圆圈布局：位于矩形上方，底部与矩形顶部齐平
            float circleY = baseY;//tankBottom;///boxY - radius;

            // 1. 绘制变送器圆圈
            canvas.StrokeColor = Colors.Red;
            canvas.StrokeSize = 2;
            canvas.DrawCircle(x, circleY, radius);

            // 2. 居中绘制 "PT"
            canvas.FontSize = 12;
            canvas.FontColor = Colors.Black;
            canvas.DrawString("PT",
                x - radius, circleY - radius,
                radius * 2, radius * 2,
                HorizontalAlignment.Center,
                VerticalAlignment.Center);

            // 3. 绘制接口矩形框
            canvas.StrokeColor = Colors.Black;
            canvas.FillColor = Colors.Transparent;
            canvas.DrawRectangle(boxHRect);
            canvas.DrawRectangle(boxLRect);

            canvas.FontColor = Colors.Black;
            canvas.FontSize = 12;
            canvas.DrawString("H", boxHRect, HorizontalAlignment.Center, VerticalAlignment.Center);
            canvas.DrawString("L", boxLRect, HorizontalAlignment.Center, VerticalAlignment.Center);

            // 4. 垂直连接线：从圆圈底部连接到每个矩形框顶部中心
            canvas.StrokeColor = Colors.Blue;
            canvas.StrokeDashPattern = null;
            canvas.StrokeSize = 2;

            canvas.DrawLine(boxHRect.Center.X, boxHRect.Top, boxHRect.Center.X, circleY + radius);
            canvas.DrawLine(boxLRect.Center.X, boxLRect.Top, boxLRect.Center.X, circleY + radius);

            // 5. 连接矩形到上下法兰（折线结构）
            // H（左） → 下法兰
            canvas.DrawLine(boxHRect.Left, boxHRect.Center.Y, boxHRect.Left - 20, boxHRect.Center.Y); // 左移
            canvas.DrawLine(boxHRect.Left - 20, boxHRect.Center.Y, boxHRect.Left - 20, flangeY2);     // 向下
            canvas.DrawLine(hx, flangeY2, boxHRect.Left - 20, flangeY2); // 左移
            // L（右） → 上法兰
            canvas.DrawLine(boxLRect.Right, boxLRect.Center.Y, boxLRect.Right + 50, boxLRect.Center.Y); // 右移
            canvas.DrawLine(boxLRect.Right + 50, boxLRect.Center.Y, boxLRect.Right + 50, flangeY1);     // 向上
            canvas.DrawLine(hx, flangeY1, boxLRect.Right + 50, flangeY1); // 右移
        }



        private void DrawDimension(ICanvas canvas, string label, float y1, float y2, float x)
        {
            float midY = (y1 + y2) / 2;
            canvas.StrokeColor = Colors.DarkGray;
            canvas.StrokeSize = 1;
            canvas.DrawLine(x - 5, y1, x + 5, y1); // 上端钩线
            canvas.DrawLine(x, y1, x, y2);         // 垂直尺寸线
            canvas.DrawLine(x - 5, y2, x + 5, y2); // 下端钩线
            canvas.FontSize = 12;
            canvas.FontColor = Colors.DarkSlateBlue;
            canvas.DrawString(label, x + 6, midY - 6, 40, 20, HorizontalAlignment.Left, VerticalAlignment.Center);
        }


    }
}