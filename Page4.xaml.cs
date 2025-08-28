using MauiApp2.Controls;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Layouts;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using SQLite;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Threading;
using System.Threading.Tasks;
using MauiApp2.Services;
using NPOI.SS.Formula.Functions;
using Microsoft.Maui;
using SixLabors.ImageSharp;
//using Java.Util;
using System.Reflection;
using Org.BouncyCastle.Asn1.Cmp;
using Size = Microsoft.Maui.Graphics.Size;
using System.Text.RegularExpressions;// 反射需要  在 DeletedNA方法中使用









namespace MauiApp2.page
{
    public partial class Page4 : ContentPage
    {
        private readonly IFlangeRepository _db;
        private bool _isGbMode = false;
        private bool _isPN = false;
        private Models.Flange _currentFlange;
        private Models.Flange _currentSchToDi;
        private Models.FlangeWeightResult _currentWeight;

        // SVG 渲染相关
        private string _currentSvgFile = "";
        private float _vbW, _vbH;
        private List<(string Id, float X, float Y, float FontSize)> _svgTextNodes = new();

        // 异步操作控制
        private CancellationTokenSource _currentOperationCts = new();
        private bool _isInitialized = false;

        public Page4(IFlangeRepository db)
        {
            InitializeComponent();
            NavigationPage.SetHasNavigationBar(this, false);
            _db = db;

            // 初始图片
            FlangeImage.Source = "wfrf.svg";

            // 初始事件订阅
            SubscribeCommonEvents();

            // 初始化标准下拉
            stander.SetItems(new List<string>
            {
                "ASME B16.5-2020",
                "GB/T 9124.1~2019",
                "GB/T 9124.2~2019",
            });
            stander.SelectedItem = "ASME B16.5-2020";
        }

        #region 生命周期管理
        protected override async void OnAppearing()
        {
            base.OnAppearing();

            if (!_isInitialized)
            {
                loader.IsRunning = loader.IsVisible = true;

                // 确保数据库已初始化
                await _db.ImportFromExcelIfNeededAsync();

                // 初始化ASME下拉
                //await InitializeAsmePickersAsync();

                // 首次刷新
               // await RefreshAsmeDataAsync();

                await SwitchToAsmeModeAsync();



                loader.IsRunning = loader.IsVisible = false;
                _isInitialized = true;
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            // 取消所有进行中的操作
            CancelCurrentOperations();
        }
        #endregion

        #region 事件管理
        // 公共事件订阅
        private void SubscribeCommonEvents()
        {
            // 公共事件订阅
            stander.SelectedItemChanged += OnStandardChanged;
        }
        // ASME专用事件
        private void SubscribeAsmeEvents()
        {
            // ASME专用事件
            sizeBox.SelectedItemChanged += OnAsmeFilterChanged;
            pressBox.SelectedItemChanged += OnAsmeFilterChanged;
            faceBox.SelectedItemChanged += OnAsmeFilterChanged;
            schBox.SelectedItemChanged += OnAsmeFilterChanged;
            fltype.SelectedItemChanged += OnAsmeFilterChanged;
        }
        // 国标专用事件
        private void SubscribeGbEvents()
        {
            // 国标专用事件
            fltype.SelectedItemChanged += OnGbFlangeTypeChanged;
            faceBox.SelectedItemChanged += OnGbFaceFilterChanged;
            pressBox.SelectedItemChanged += OnGbFilterChanged;
            sizeBox.SelectedItemChanged += OnGbFilterChanged;
        }
        // 移除所有可能的事件订阅
        private void UnsubscribeAllEvents()
        {
            // 移除所有可能的事件订阅
            stander.SelectedItemChanged -= OnStandardChanged;

            sizeBox.SelectedItemChanged -= OnAsmeFilterChanged;
            pressBox.SelectedItemChanged -= OnAsmeFilterChanged;
            faceBox.SelectedItemChanged -= OnAsmeFilterChanged;
            schBox.SelectedItemChanged -= OnAsmeFilterChanged;
            fltype.SelectedItemChanged -= OnAsmeFilterChanged;

            fltype.SelectedItemChanged -= OnGbFlangeTypeChanged;
            faceBox.SelectedItemChanged -= OnGbFaceFilterChanged;
            pressBox.SelectedItemChanged -= OnGbFilterChanged;
            sizeBox.SelectedItemChanged -= OnGbFilterChanged;
        }
        #endregion

        #region 标准切换处理
        private async void OnStandardChanged(object sender, string newStd)
        {
            // 取消所有进行中的操作
            CancelCurrentOperations();
            loader.IsRunning = loader.IsVisible = true;

            try
            {
                // 完全卸载所有事件
                UnsubscribeAllEvents();

                if (newStd == "GB/T 9124.1~2019" || newStd == "GB/T 9124.2~2019")
                {
                    await SwitchToGbModeAsync(newStd);
                }
                else
                {
                    await SwitchToAsmeModeAsync();
                }

                // 重新订阅公共事件
                SubscribeCommonEvents();
            }
            catch (OperationCanceledException)
            {
                // 操作被取消，正常处理
            }
            finally
            {
                loader.IsRunning = loader.IsVisible = false;
            }
        }

        private async Task SwitchToGbModeAsync(string standard)
        {
            _isGbMode = true;
            _isPN = standard == "GB/T 9124.1~2019";
            l10.Text = _isPN ? "PN" : "Class";

            // 切换UI显示
            StaticOverlay.IsVisible = false;
            DynamicOverlay.IsVisible = true;
            // 先重置
            ResetAllColumnsVisible();//恢复所有列
            HideColumn(3); // 隐藏 sch

            // 订阅国标事件
            SubscribeGbEvents();

            // 重置国标相关状态
            ResetGbState();

            // 初始化国标模式
            await InitializeGbModeAsync();
        }

        private async Task SwitchToAsmeModeAsync()
        {
            _isGbMode = false;

            // 切换UI显示
            DynamicOverlay.Children.Clear();
            StaticOverlay.IsVisible = true;
            DynamicOverlay.IsVisible = false;

            // 订阅ASME事件
            SubscribeAsmeEvents();

            // 重置ASME相关状态
            ResetAsmeState();

            // 初始化ASME下拉
            await InitializeAsmePickersAsync();

            // 刷新数据
            await RefreshAsmeDataAsync();
        }
        #endregion

        #region 状态管理
        private void CancelCurrentOperations()
        {
            _currentOperationCts.Cancel();
            _currentOperationCts = new CancellationTokenSource();
        }

        private void ResetGbState()
        {
            _currentSvgFile = "";
            _svgTextNodes.Clear();
            DynamicOverlay.Children.Clear();
            ResultLabel.Text = "";
            dis2.Text = dis.Text = "";
        }

        private void ResetAsmeState()
        {
            // 重置下拉框状态
            sizeBox.SelectedItem = null;
            pressBox.SelectedItem = null;
            faceBox.SelectedItem = null;
            schBox.SelectedItem = null;
            fltype.SelectedItem = null;

            // 清除显示内容
            ClearLabel();
            dis.Text = "";
            ResultLabel.Text = "";

            // 重置图片
            FlangeImage.Source = "wfrf.svg";
        }

        private void ClearLabel()
        {
            foreach (var child in StaticOverlay.Children.OfType<Label>())
                child.Text = string.Empty;
        }
        #endregion

        #region ASME 模式实现
        /// <summary>
        /// 初始化ASME下拉框
        /// </summary>
        private async Task InitializeAsmePickersAsync()
        {
            // 1) Size
            sizeBox.SetItems(new List<string>
            {
                "15","20","25","32","40","50","65","80","90","100","125","150","200","250","300","350","400","450","500","550","600"
            });

            // 2) Pressure Class
            pressBox.SetItems(new List<string>
            {
                "150#","300#","400#","600#","900#","1500#","2500#"
            });

            // 3) FaceType
            faceBox.SetItems(new List<string> { "RF", "RTJ" });

            // 4) Schedule
            schBox.SetItems(new List<string>
            {
                "5s","5","10s","10","20","30","40s","STD","40","60","80s","XS","80","100","120","140","160","XXS"
            });

            // 5) FlangeType
            fltype.SetItems(new List<string>
            {
                "对焊法兰","盲板法兰","平焊法兰","螺纹法兰","承插焊法兰","直颈对焊法兰","松套法兰"
            });

            // 默认选中第一项
            sizeBox.SelectedItem = sizeBox.Items.FirstOrDefault();
            pressBox.SelectedItem = pressBox.Items.FirstOrDefault();
            faceBox.SelectedItem = faceBox.Items.FirstOrDefault();
            schBox.SelectedItem = schBox.Items.FirstOrDefault();
            fltype.SelectedItem = fltype.Items.FirstOrDefault();
        }

        /// <summary>
        /// ASME下拉框变化事件处理
        /// </summary>
        private async void OnAsmeFilterChanged(object sender, string _)
        {
            if (!_isGbMode)
            {
                await RefreshAsmeDataAsync();
            }
        }

        /// <summary>
        /// 刷新ASME数据
        /// </summary>
        private async Task RefreshAsmeDataAsync()
        {
            CancelCurrentOperations();
            var ct = _currentOperationCts.Token;

            try
            {
                // 条件检查
                if (new[] { sizeBox, pressBox, faceBox, schBox, fltype }
                    .Any(cb => cb.SelectedItem == null))
                    return;

                var size = sizeBox.SelectedItem!;
                var cls = pressBox.SelectedItem!;
                var face = faceBox.SelectedItem!;
                var sch = schBox.SelectedItem!;
                var type = fltype.SelectedItem!;
                var std = stander.SelectedItem!;

                // 并行查询
                var flangeTask = _db.QueryFlangeAsync(size, cls, face, type);
                var schTask = _db.QuerySchToDiAsync(size, sch);
                var wtTask = _db.QueryWeightAsync(size, cls, face, sch);
                await Task.WhenAll(flangeTask, schTask, wtTask);

                _currentFlange = flangeTask.Result ?? new();
                _currentSchToDi = schTask.Result ?? new();
                _currentWeight = wtTask.Result ?? new();

                ct.ThrowIfCancellationRequested();

                // 更新UI
                UpdatePickerLayouts();
                UpdateFlangeImage(type, face);
                RenderBasic(_currentFlange);
                RenderSchDi(_currentFlange, _currentSchToDi, std, type);
                RenderWeight(_currentWeight, _currentFlange);
                DeletedNA(_currentFlange, _currentSchToDi, _currentWeight, type);
            }
            catch (OperationCanceledException)
            {
                // 操作被取消，忽略
            }
            catch (Exception ex)
            {
                Console.WriteLine($"刷新ASME数据失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 更新布局
        /// </summary>
        private void UpdatePickerLayouts()
        {
            // 先重置
            ResetAllColumnsVisible();

            var key = fltype.SelectedItem?.ToString()?.ToLowerInvariant() ?? "";
            if (key.Contains("松套"))
            {
                HideColumn(2); // 隐藏 face
            }
            else if (key.Contains("平焊") || key.Contains("螺纹")
                  || key.Contains("承插") || key.Contains("直颈")
                  || key.Contains("盲板"))
            {
                HideColumn(3); // 隐藏 sch
            }
        }

        /// <summary>
        /// 重置所有列为等分可见
        /// </summary>
        private void ResetAllColumnsVisible()
        {
            foreach (var cd in HeaderGrid.ColumnDefinitions)
                cd.Width = GridLength.Star;
            foreach (var cd in ParamsGrid.ColumnDefinitions)
                cd.Width = GridLength.Star;

            faceBox.IsVisible = schBox.IsVisible = true;
            foreach (var v in HeaderGrid.Children.OfType<VisualElement>()) v.IsVisible = true;
            foreach (var v in ParamsGrid.Children.OfType<VisualElement>()) v.IsVisible = true;
        }

        /// <summary>
        /// 隐藏列
        /// </summary>
        private void HideColumn(int idx)
        {
            HeaderGrid.ColumnDefinitions[idx].Width = new GridLength(0);
            ParamsGrid.ColumnDefinitions[idx].Width = new GridLength(0);

            foreach (var c in HeaderGrid.Children)
                if (Grid.GetColumn((BindableObject)c) == idx)
                    ((VisualElement)c).IsVisible = false;
            foreach (var c in ParamsGrid.Children)
                if (Grid.GetColumn((BindableObject)c) == idx)
                    ((VisualElement)c).IsVisible = false;
        }

        /// <summary>
        /// 更新法兰图片
        /// </summary>
        private void UpdateFlangeImage(string type, string face)
        {
            // 这里只处理美标图片
            string source = type switch
            {
                "对焊法兰" => face == "RF" ? "wfrf.svg" : "wfrtj.svg",
                "平焊法兰" => face == "RF" ? "sorf.svg" : "sortj.svg",
                "盲板法兰" => face == "RF" ? "blindf.svg" : "blindfrtj.svg",
                "螺纹法兰" => face == "RF" ? "thrf.svg" : "thrtj.svg",
                "承插焊法兰" => face == "RF" ? "swrf.svg" : "swrtj.svg",
                "直颈对焊法兰" => face == "RF" ? "shwfrf.svg" : "shwfrtj.svg",
                "松套法兰" => "lappedfl.svg",
                _ => "wfrf.svg"
            };
            FlangeImage.Source = source;
        }

        // ... 保留原有的 RenderBasic, RenderSchDi, RenderWeight, DeletedNA 方法 ...
        #endregion

        #region 渲染方法（保留原有实现）
        private void RenderBasic(Models.Flange f)
        {
            a.Text = f.Uwidth1;
            b.Text = f.Wfuwidth2;
            d.Text = f.Zbh;
            m.Text = f.H0;
            o.Text = $"{f.HoleNumber} 孔";
            r.Text = $"{f.HoleSize} Dia";
            g.Text = f.H1;
            h.Text = f.H2;
            i.Text = f.H3;
            j.Text = f.Dwidth1;
            k.Text = f.Dwidth2;
            L.Text = f.Dwidth3;
        }

        private void RenderSchDi(Models.Flange f, Models.Flange sch, string std, string type)
        {
            if (std == "ASME B16.5-2020")
            {
                if (faceBox.SelectedItem == "RTJ")
                {
                    dis2.Text = $"RTJ 垫环型号: {f.RingNo}\nRTJ 法兰面对距: {f.Distbetwnflgs}";
                    jp.Text = f.Rtjpitchdia; pg.Text = f.H0; pk.Text = f.Caokuan; pd.Text = "23°";
                }
                else dis.Text = dis2.Text = jp.Text = pg.Text = pk.Text = pd.Text = string.Empty;

                if (type == "对焊法兰")
                {
                    dis1.Text = $"DN{f.Size} NPS{f.NPS} {type} {f.PressureClass} {f.FaceType} {f.Schedule}";
                    Di.Text = sch.SchDi;
                    ee.Text = "37.5°";
                    hh.Text = deep.Text = La.Text = sothDi.Text = string.Empty;
                }
                else if (type == "盲板法兰")
                {
                    dis1.Text = $"DN{f.Size} NPS{f.NPS} {type} {f.PressureClass} {f.FaceType}";
                    a.Text = h.Text = sothDi.Text = hh.Text = deep.Text = La.Text = ee.Text = Di.Text = string.Empty;
                    k.Text = string.Empty;
                }
                else if (type == "平焊法兰")
                {
                    dis1.Text = $"DN{f.Size} NPS{f.NPS} {type} {f.PressureClass} {f.FaceType}";
                    hh.Text = deep.Text = La.Text = ee.Text = Di.Text = string.Empty;
                    sothDi.Text = f.SoThdi;
                }
                else if (type == "螺纹法兰")
                {
                    dis1.Text = $"DN{f.Size} NPS{f.NPS} {type} {f.PressureClass} {f.FaceType}";
                    hh.Text = deep.Text = La.Text = ee.Text = sothDi.Text = Di.Text = string.Empty;
                }
                else if (type == "承插焊法兰")
                {
                    deep.Text = f.Socketdepth;
                    dis1.Text = $"DN{f.Size} NPS{f.NPS} {type} {f.PressureClass} {f.FaceType}";
                    hh.Text = La.Text = ee.Text = sothDi.Text = Di.Text = string.Empty;
                }
                else if (type == "直颈对焊法兰")
                {
                    hh.Text = f.H2;
                    dis1.Text = $"DN{f.Size} NPS{f.NPS} {type} {f.PressureClass} {f.FaceType}";
                    h.Text = deep.Text = La.Text = ee.Text = sothDi.Text = Di.Text = string.Empty;
                }
                else if (type == "松套法兰")
                {
                    dis1.Text = $"DN{f.Size} NPS{f.NPS} {type} {f.PressureClass}  {f.Schedule}";
                    La.Text = f.Wfuwidth2;
                    hh.Text = deep.Text = pg.Text = pk.Text = pd.Text = b.Text = dis2.Text = ee.Text = m.Text = sothDi.Text = Di.Text = string.Empty;
                }
                else sothDi.Text = string.Empty;
            }
            else
            {
                dis1.Text = string.Empty;
                Di.Text = sothDi.Text = string.Empty;
            }
        }

        private void RenderWeight(Models.FlangeWeightResult w, Models.Flange f)
        {
            if (fltype.SelectedItem == "对焊法兰")
            {
                dis.Text = $"法兰重量: {w.Weight} kg\n" +
                      $"螺栓&螺母: {w.BoltNutWeight} kg\n" +
                      $"螺栓规格: {w.BoltSize}'' UNC(or M{w.NutSize}) x {w.NutsLength}";
                ResultLabel.Text = string.Empty;
            }
            else
            {
                dis.Text = string.Empty;
                ResultLabel.Text = $"法兰重量: {f.Sokg}   kg\n" +
                         $"螺栓&螺母: {f.Sonutskg}   kg\n" +
                         $"螺栓规格: {w.BoltSize}'' UNC(or  M{w.NutSize})x{w.NutsLength}  Long";
            }
        }

        private void DeletedNA(Models.Flange f, Models.Flange sch, Models.FlangeWeightResult w, string type)
        {
            var skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "DN_Sch", "Schedule", "SchDi"
            };

            bool checkObj(object? obj)
            {
                if (obj == null) return false;
                var t = obj.GetType();
                foreach (var pi in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (pi.PropertyType != typeof(string) || skip.Contains(pi.Name))
                        continue;

                    var v = (pi.GetValue(obj) as string)?.Trim().ToLowerInvariant();
                    if (v == "n/a")
                        return true;
                }
                return false;
            }

            bool na = (type == "对焊法兰" || type == "松套法兰")
                ? (checkObj(f) || checkObj(sch) || checkObj(w))
                : checkObj(f);

            var old = tuzhi.Children
                           .OfType<Label>()
                           .FirstOrDefault(x => x.AutomationId == "NoDataMsg");
            if (old != null) tuzhi.Children.Remove(old);

            foreach (var child in tuzhi.Children.OfType<VisualElement>())
            {
                child.IsVisible = !na;
            }

            dis.IsVisible = dis2.IsVisible = ResultLabel.IsVisible = !na;

            if (na)
            {
                tuzhi.Children.Insert(0, new Label
                {
                    AutomationId = "NoDataMsg",
                    Text = "没有找到匹配的数据",
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    FontSize = 18,
                    TextColor = Colors.Gray
                });
            }
        }
        #endregion














        #region 国标规则定义（保留原有实现）
        // 定义规则映射：fullType -> face -> PN范围（用字符串列表或范围对象）
        private readonly Dictionary<string, Dictionary<string, List<string>>> _pnRules = new()
        {

            ["WN"] = new Dictionary<string, List<string>>
            {
                ["FF 全平面"] = new List<string> { "PN2.5", "PN6", "PN10", "PN16", "PN25", "PN40" },
                ["RF 突面"] = new List<string> { "PN2.5", "PN6", "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["RJ 环连接面"] = new List<string> { "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["M 凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["F 凹面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["T 榫面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["G 槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["OS O型圈凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["OG O型圈槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" }
            },
            ["SO"] = new Dictionary<string, List<string>>
            {
                ["FF 全平面"] = new List<string> { "PN6", "PN10", "PN16", "PN25", "PN40" },
                ["RF 突面"] = new List<string> { "PN6", "PN10", "PN16", "PN25", "PN40", "PN63", "PN100" },
                ["M 凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100" },
                ["F 凹面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100" },
                ["T 榫面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100" },
                ["G 槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100" },
                ["OS O型圈凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["OG O型圈槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" }
            },
            ["SW"] = new Dictionary<string, List<string>>
            {
                ["FF 全平面"] = new List<string> { "PN16", "PN25", "PN40" },
                ["RF 突面"] = new List<string> { "PN16", "PN25", "PN40", "PN63", "PN100" },
                ["RJ 环连接面"] = new List<string> { "PN63", "PN100" },
                ["M 凸面"] = new List<string> { "PN16", "PN25", "PN40", "PN63", "PN100" },
                ["F 凹面"] = new List<string> { "PN16", "PN25", "PN40", "PN63", "PN100" },
                ["T 榫面"] = new List<string> { "PN16", "PN25", "PN40", "PN63", "PN100" },
                ["G 槽面"] = new List<string> { "PN16", "PN25", "PN40", "PN63", "PN100" },
                ["OS O型圈凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["OG O型圈槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" }
            },
            ["BL"] = new Dictionary<string, List<string>>
            {
                ["FF 全平面"] = new List<string> { "PN2.5", "PN6", "PN10", "PN16", "PN25", "PN40" },
                ["RF 突面"] = new List<string> { "PN2.5", "PN6", "PN10", "PN16", "PN25", "PN40" },
                ["RJ 环连接面"] = new List<string> { "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["M 凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["F 凹面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["T 榫面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["G 槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["OS O型圈凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["OG O型圈槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" }
            },
            ["IF"] = new Dictionary<string, List<string>>
            {
                ["FF 全平面"] = new List<string> { "PN2.5", "PN6", "PN10", "PN16", "PN25", "PN40" },
                ["RF 突面"] = new List<string> { "PN2.5", "PN6", "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["RJ 环连接面"] = new List<string> { "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["M 凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["F 凹面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["T 榫面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["G 槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40", "PN63", "PN100", "PN160", "PN250", "PN320", "PN400" },
                ["OS O型圈凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["OG O型圈槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" }
            },
            ["TH"] = new Dictionary<string, List<string>>
            {
                ["FF 全平面"] = new List<string> { "PN6", "PN10", "PN16", "PN25", "PN40" },
                ["RF 突面"] = new List<string> { "PN6", "PN10", "PN16", "PN25", "PN40", "PN63", "PN100" },
            },
            ["PL"] = new Dictionary<string, List<string>>
            {
                ["FF 全平面"] = new List<string> { "PN2.5", "PN6", "PN10", "PN16", "PN25", "PN40" },
                ["RF 突面"] = new List<string> { "PN2.5", "PN6", "PN10", "PN16", "PN25", "PN40", "PN63", "PN100" },
            },
            ["PL/W-A"] = new Dictionary<string, List<string>>
            {
                ["RF 突面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["M 凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["F 凹面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["T 榫面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["G 槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["OS O型圈凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["OG O型圈槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" }
            },
            ["PL/W-B"] = new Dictionary<string, List<string>>
            {
                ["RF 突面"] = new List<string> { "PN2.5", "PN6", "PN10", "PN16", "PN25", "PN40" },
            },
            ["PL/C"] = new Dictionary<string, List<string>>
            {
                ["RF 突面"] = new List<string> { "PN2.5", "PN6", "PN10", "PN16", "PN25", "PN40" },
                ["M 凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["F 凹面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["T 榫面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["G 槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["OS O型圈凸面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" },
                ["OG O型圈槽面"] = new List<string> { "PN10", "PN16", "PN25", "PN40" }
            },
            ["PL/P-A"] = new Dictionary<string, List<string>>
            {
                ["RF 突面"] = new List<string> { "PN2.5", "PN6", "PN10", "PN16" },
            },
            ["PL/P-B"] = new Dictionary<string, List<string>>
            {
                ["RF 突面"] = new List<string> { "PN2.5", "PN6", "PN10", "PN16" },
            },

            // 添加更多规则...
        };
        private readonly Dictionary<string, Dictionary<string, List<string>>> _classRules = new()
        {
            ["WN"] = new Dictionary<string, List<string>>
            {
                ["FF 全平面"] = new List<string> { "Class150" },
                ["RF 突面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["RJ 环连接面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["M 凸面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["F 凹面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["T 榫面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["G 槽面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500", "Class2500" },
            },
            ["SO"] = new Dictionary<string, List<string>>
            {
                ["FF 全平面"] = new List<string> { "Class150" },
                ["RF 突面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500" },
                ["RJ 环连接面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500" },
                ["M 凸面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500" },
                ["F 凹面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500" },
                ["T 榫面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500" },
                ["G 槽面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500" },
            },
            ["SW"] = new Dictionary<string, List<string>>
            {
                ["FF 全平面"] = new List<string> { "Class150" },
                ["RF 突面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500" },
                ["RJ 环连接面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500" },
                ["M 凸面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500" },
                ["F 凹面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500" },
                ["T 榫面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500" },
                ["G 槽面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500" },

            },
            ["BL"] = new Dictionary<string, List<string>>
            {
                ["FF 全平面"] = new List<string> { "Class150" },
                ["RF 突面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["RJ 环连接面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["M 凸面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["F 凹面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["T 榫面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["G 槽面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500", "Class2500" },
            },
            ["IF"] = new Dictionary<string, List<string>>
            {
                ["FF 全平面"] = new List<string> { "Class150" },
                ["RF 突面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["RJ 环连接面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["M 凸面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["F 凹面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["T 榫面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["G 槽面"] = new List<string> { "Class300", "Class600", "Class900", "Class1500", "Class2500" },
            },
            ["TH"] = new Dictionary<string, List<string>>
            {
                ["RF 突面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500", "Class2500" },
            },
            ["LHL"] = new Dictionary<string, List<string>>
            {
                ["RF 突面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500", "Class2500" },
                ["RJ 环连接面"] = new List<string> { "Class150", "Class300", "Class600", "Class900", "Class1500", "Class2500" },
            },
        };

        #endregion

        #region 国标模式实现
        /// <summary>
        /// 初始化国标模式
        /// </summary>
        private async Task InitializeGbModeAsync()
        {
            //移除国标动态生成的控件.图片可见
            ResetViewState();
            // 填充法兰类型
            UpfltypeFilters();

            // 填充密封面类型
            UpfaceFilters();

            // 填充PN/Class选项
            await UpdatePnOptionsAsync();

            // 填充DN选项
            await UpdateDnOptionsAsync();

            // 初始数据查询
            await OnGbFilterChangedImpl();
        }

        /// <summary>
        /// 填充法兰类型下拉框
        /// </summary>
        private void UpfltypeFilters()
        {
            if (_isPN)
            {
                var gbTypes = new List<string>
                {
                    "SO 带颈平焊法兰",
                    "PL 板式平焊法兰",
                    "WN 带颈对焊法兰",
                    "IF 整体法兰",
                    "SW 承插焊法兰",
                    "TH 螺纹法兰",
                    "BL 法兰盖",
                    "PL/C 平焊环板式松套法兰",
                    "PL/W-A A型对焊环板式松套法兰",
                    "PL/W-B B型对焊环板式松套法兰",
                    "PL/P-A 管端翻边板式松套法兰",
                    "PL/P-B 翻边短节板式松套法兰",
                };
                fltype.SetItems(gbTypes);
                fltype.SelectedItem = gbTypes[0];
            }
            else
            {
                var gbTypes = new List<string>
                {
                    "SO 带颈平焊法兰",
                    "WN 带颈对焊法兰",
                    "IF 整体法兰",
                    "SW 承插焊法兰",
                    "TH 螺纹法兰",
                    "BL 法兰盖",
                    "LHL 对焊环带颈松套法兰",
                };
                fltype.SetItems(gbTypes);
                fltype.SelectedItem = gbTypes[0];
            }
        }

        /// <summary>
        /// 更新密封面类型下拉框
        /// </summary>
        private void UpfaceFilters()
        {
            var selectedFlange = fltype.SelectedItem?.ToString() ?? "";
            var code = selectedFlange.Split(' ')[0];

            if (_isPN)
            {
                List<string> faces = code switch
                {
                    "WN" or "IF" or "SW" or "BL"
                        => new List<string> { "RF 突面", "FF 全平面", "M 凸面", "F 凹面", "T 榫面", "G 槽面", "OS O型圈凸面", "OG O型圈槽面", "RJ 环连接面" },
                    "SO"
                        => new List<string> { "RF 突面", "FF 全平面", "M 凸面", "F 凹面", "T 榫面", "G 槽面", "OS O型圈凸面", "OG O型圈槽面" },
                    "PL" => new List<string> { "FF 全平面", "RF 突面" },
                    "TH" => new List<string> { "RF 突面", "FF 全平面" },
                    "PL/W-A" => new List<string> { "RF 突面", "M 凸面", "F 凹面", "T 榫面", "G 槽面", "OS O型圈凸面", "OG O型圈槽面" },
                    "PL/W-B" or "PL/P-A" or "PL/P-B"
                        => new List<string> { "RF 突面" },
                    "PL/C" => new List<string> { "RF 突面", "M 凸面", "F 凹面", "T 榫面", "G 槽面", "OS O型圈凸面", "OG O型圈槽面" },
                    _ => new List<string>()
                };

                faceBox.SetItems(faces);
                faceBox.SelectedItem = faces.FirstOrDefault();
            }
            else
            {
                List<string> faces = code switch
                {
                    "SO" or "WN" or "IF" or "SW" or "BL"
                        => new List<string> { "RF 突面", "FF 全平面", "M 凸面", "F 凹面", "T 榫面", "G 槽面", "RJ 环连接面" },
                    "TH" => new List<string> { "RF 突面" },
                    "LHL" => new List<string> { "RF 突面", "RJ 环连接面" },
                    _ => new List<string>()
                };

                faceBox.SetItems(faces);
                faceBox.SelectedItem = faces.FirstOrDefault();
            }
        }

        /// <summary>
        /// 更新PN/Class选项
        /// </summary>
        private async Task UpdatePnOptionsAsync()
        {
            var selectedFlange = fltype.SelectedItem?.ToString() ?? "";
            var code = selectedFlange.Split(' ')[0];
            var face = faceBox.SelectedItem?.ToString() ?? "";
            List<string> pns;

            if (_isPN)
            {
                if (!string.IsNullOrEmpty(code) &&
                    !string.IsNullOrEmpty(face) &&
                    _pnRules.TryGetValue(code, out var faceDict) &&
                    faceDict.TryGetValue(face, out var matchedPns))
                {
                    pns = matchedPns;
                }
                else
                {
                    // 回退到数据库数据
                    var fullType = fltype.SelectedItem?.ToString();
                    pns = await _db.GetGbPnsAsync(fullType);
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(code) &&
                    !string.IsNullOrEmpty(face) &&
                    _classRules.TryGetValue(code, out var faceDict) &&
                    faceDict.TryGetValue(face, out var matchedPns))
                {
                    pns = matchedPns;
                }
                else
                {
                    // 回退到数据库数据
                    var fullType = fltype.SelectedItem?.ToString();
                    pns = await _db.GetGbPnsAsync1(fullType);
                }
            }

            pressBox.SetItems(pns);
            pressBox.SelectedItem = pns.FirstOrDefault();
        }

        /// <summary>
        /// 更新DN选项
        /// </summary>
        private async Task UpdateDnOptionsAsync()
        {
            var fullType = fltype.SelectedItem!.ToString();
            var pn = pressBox.SelectedItem?.ToString() ?? "";

            if (_isPN)
            {
                var dns = await _db.GetGbDnsAsync(fullType, pn);
                sizeBox.SetItems(dns);
                sizeBox.SelectedItem = dns.FirstOrDefault();
            }
            else
            {
                var dnc = await _db.GetGbDnsAsync1(fullType, pn);
                sizeBox.SetItems(dnc);
                sizeBox.SelectedItem = dnc.FirstOrDefault();
            }
        }

        /// <summary>
        /// 法兰类型变化事件处理
        /// </summary>
        private async void OnGbFlangeTypeChanged(object sender, string _)
        {
            await HandleGbFlangeTypeChangeAsync();
        }

        /// <summary>
        /// 密封面变化事件处理
        /// </summary>
        private async void OnGbFaceFilterChanged(object sender, string _)
        {
            await HandleGbFaceChangeAsync();
        }

        /// <summary>
        /// 处理法兰类型变化
        /// </summary>
        private async Task HandleGbFlangeTypeChangeAsync()
        {
            CancelCurrentOperations();
            loader.IsRunning = loader.IsVisible = true;

            try
            {
                DynamicOverlay.Children.Clear();
                ResultLabel.Text = dis.Text = string.Empty;

                // 更新密封面选项
                UpfaceFilters();

                // 更新PN选项
                await UpdatePnOptionsAsync();

                // 更新DN选项
                await UpdateDnOptionsAsync();

                // 执行查询
                await OnGbFilterChangedImpl();
            }
            catch (OperationCanceledException)
            {
                // 忽略取消
            }
            finally
            {
                loader.IsRunning = loader.IsVisible = false;
            }
        }

        /// <summary>
        /// 处理密封面变化
        /// </summary>
        private async Task HandleGbFaceChangeAsync()
        {
            CancelCurrentOperations();
            loader.IsRunning = loader.IsVisible = true;

            try
            {
                DynamicOverlay.Children.Clear();
                ResultLabel.Text = dis.Text = string.Empty;

                // 更新PN选项
                await UpdatePnOptionsAsync();

                // 更新DN选项
                await UpdateDnOptionsAsync();

                // 执行查询
                await OnGbFilterChangedImpl();
            }
            catch (OperationCanceledException)
            {
                // 忽略取消
            }
            finally
            {
                loader.IsRunning = loader.IsVisible = false;
            }
        }

        /// <summary>
        /// 国标过滤变化处理
        /// </summary>
        private async void OnGbFilterChanged(object sender, string _)
        {
            await OnGbFilterChangedImpl();
        }

        /// <summary>
        /// 国标过滤变化实现
        /// </summary>
        private async Task OnGbFilterChangedImpl()
        {
            CancelCurrentOperations();
            var ct = _currentOperationCts.Token;

            try
            {
                DynamicOverlay.Children.Clear();

                // 检查必要选项是否已选择
                if (fltype.SelectedItem == null || faceBox.SelectedItem == null ||
                    pressBox.SelectedItem == null || sizeBox.SelectedItem == null)
                {
                    return;
                }

                var fullType = fltype.SelectedItem.ToString();
                var face = faceBox.SelectedItem.ToString();
                var pn = pressBox.SelectedItem.ToString();
                var dn = sizeBox.SelectedItem.ToString();

                // 确定SVG文件名
                var faceCode = face.Split(' ')[0].ToLower();
                var t = fullType.Split(' ')[0].ToLower().Replace("/", "").Replace("-", "");
                var c = Regex.Replace(faceCode, "[^a-zA-Z]", "").ToLower();
                var svgFilename = _isPN ? $"gb{t}{c}.svg" : $"gb{t}{c}c.svg";

                if (_isPN)
                {
                    // 查询PN标准数据
                    var list = await _db.QueryGbFlangesAsync(fullType, pn, dn);
                    var first = list.FirstOrDefault();

                    if (first == null)
                    {
                        ResultLabel.Text = "未找到匹配数据";
                        return;
                    }

                    // 计算A-2S
                    double a2s = 0;
                    if (double.TryParse(first.GgDo1, out double a) &&
                        double.TryParse(first.FLJs, out double s))
                    {
                        a2s = a - s * 2;
                    }

                    // 准备数据映射
                    var dataMap = new Dictionary<string, string>
                    {
                        ["A"] = first.GgDo1,
                        ["E"] = first.FLE,
                        ["D"] = first.FLDo,
                        ["K"] = first.LskZxj,
                        ["num"] = $"{first.LkNumber} - φ{first.LkDi}",
                        ["C"] = first.FLhoudu,
                        ["H"] = first.FLgaodu,
                        ["H1"] = first.FLJh1,
                        ["N"] = first.FLJn1,
                        ["r"] = first.FLJr,
                        ["Smin"] = first.FLJs,
                        ["A-2S"] = a2s.ToString("F2"),
                        ["d"] = first.MfmD,
                        ["f1"] = first.Mfmf,
                        ["f2"] = first.Mfmf2,
                        ["f3"] = first.Mfmf3,
                        ["f4"] = first.Mfmf4,
                        ["W"] = first.MfmW,
                        ["X"] = first.MfmX,
                        ["Y"] = first.MfmY,
                        ["Z"] = first.MfmZ,
                        ["α"] = first.MfmA,
                        ["R1"] = first.MfmR1,
                        ["En"] = first.RJe,
                        ["P"] = first.RJp,
                        ["F"] = first.DhhF,
                        ["RJF"] = first.RJf,
                        ["RJS"] = first.RJs,
                        ["J"] = first.RJj,
                        ["R1max"] = first.RJR1max,
                        ["B"] = first.FLDi1,
                        ["B1"] = first.CckB1,
                        ["T"] = first.CckT,
                        ["d1"] = first.DhhDo
                    };

                    dis.Text = $"DN{first.DN}  {first.PN}\n参考重量: {first.ckzl} kg\n螺栓规格: {first.LSsize}";

                    // 检查RJ面数据
                    bool noData = new[] { first.RJe, first.RJp, first.RJf }
                        .Any(v => v == "N/A");

                    if (noData && faceBox.SelectedItem == "RJ 环连接面")
                    {
                        ResultLabel.Text = "未匹配到数据,请选择合适的DN,PN";
                        return;
                    }

                    // 加载并渲染SVG
                    FlangeImage.Source = svgFilename;
                    await LoadAndRenderSvgAsync(svgFilename, dataMap, ct);
                }
                else
                {
                    // 查询Class标准数据
                    var list = await _db.QueryGbFlangesAsync1(fullType, pn, dn);
                    var first = list.FirstOrDefault();

                    if (first == null)
                    {
                        ResultLabel.Text = "未匹配到数据，请选择合适的 Class/DN";
                        return;
                    }

                    // 准备数据映射
                    var dataMap = new Dictionary<string, string>
                    {
                        ["A"] = first.PipeDo,
                        ["D"] = first.D,
                        ["K"] = first.K,
                        ["num"] = $"{first.nn} - φ{first.L}",
                        ["C"] = first.C,
                        ["H"] = first.H,
                        ["H1"] = first.H1,
                        ["N"] = first.N,
                        ["r"] = first.rr,
                        ["R"] = first.R,
                        ["S"] = first.S,
                        ["d"] = first.dd,
                        ["f1"] = first.f1,
                        ["f2"] = first.f2,
                        ["f3"] = first.f3,
                        ["W"] = first.W,
                        ["U"] = first.U,
                        ["Z"] = first.Z,
                        ["RN"] = first.RN,
                        ["En"] = first.E,
                        ["P"] = first.P,
                        ["FN"] = first.F,
                        ["J"] = first.J,
                        ["B"] = first.B,
                        ["B1"] = first.cckB,
                        ["TS"] = first.TS,
                        ["QS"] = first.QS,
                        ["t"] = first.tt,
                        ["r1"] = first.re,
                        ["r2"] = first.ri,
                    };

                    dis.Text = $"DN{first.DN2}   NPS{first.NPS}''   {first.Class}\n参考重量: {first.Weight} kg\n螺栓规格: {first.LSm}";

                    // 检查RJ面数据
                    bool noData = new[] { first.E, first.P, first.F }
                        .Any(v => v == "N/A");

                    if (noData && faceBox.SelectedItem == "RJ 环连接面")
                    {
                        ResultLabel.Text = "未匹配到数据,请选择合适的DN,Class";
                        return;
                    }

                    // 加载并渲染SVG
                    FlangeImage.Source = svgFilename;
                    await LoadAndRenderSvgAsync(svgFilename, dataMap, ct);
                }

            }
            catch (OperationCanceledException)
            {
                // 忽略取消
            }
            catch (Exception ex)
            {
                Console.WriteLine($"国标查询失败: {ex.Message}");
                ResultLabel.Text = "查询过程中发生错误";
            }
        }
        #endregion

        #region SVG渲染
        /// <summary>
        /// 加载并渲染SVG
        /// </summary>
        private async Task LoadAndRenderSvgAsync(string svgFile, Dictionary<string, string> dataMap, CancellationToken ct)
        {
            try
            {
                ct.ThrowIfCancellationRequested();

                // 如果是新文件，则解析一次
                if (_currentSvgFile != svgFile)
                {
                    _currentSvgFile = svgFile;
                    await ParseSvgMetadataAsync(svgFile, ct);
                }

                // 等待图片加载完成
                await WaitForImageLoad(ct);

                // 渲染所有文本标签
                RenderSvgLabels(dataMap);
            }
            catch (OperationCanceledException)
            {
                // 忽略取消
            }
            catch (Exception ex)
            {
                Console.WriteLine($"SVG渲染失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 解析SVG元数据
        /// </summary>
        private async Task ParseSvgMetadataAsync(string svgFilename, CancellationToken ct)
        {
            try
            {
                ct.ThrowIfCancellationRequested();

                using var stream = await FileSystem.OpenAppPackageFileAsync(svgFilename);
                if (stream == null)
                {
                    Console.WriteLine($"[ERROR] 文件未找到: {svgFilename}");
                    return;
                }

                using var reader = new StreamReader(stream);
                var svgText = await reader.ReadToEndAsync();

                ct.ThrowIfCancellationRequested();

                var doc = XDocument.Parse(svgText);
                XNamespace ns = doc.Root.GetDefaultNamespace();

                // 解析viewBox
                var vbAttr = doc.Root.Attribute("viewBox")?.Value;
                if (!string.IsNullOrEmpty(vbAttr))
                {
                    var vbParts = vbAttr.Split(' ');
                    if (vbParts.Length >= 4)
                    {
                        _vbW = float.Parse(vbParts[2]);
                        _vbH = float.Parse(vbParts[3]);
                    }
                }
                else
                {
                    // 如果没有viewBox，使用width/height
                    _vbW = float.Parse(doc.Root.Attribute("width")?.Value ?? "0");
                    _vbH = float.Parse(doc.Root.Attribute("height")?.Value ?? "0");
                }

                // 解析文本节点
                _svgTextNodes.Clear();
                foreach (var e in doc.Descendants(ns + "text"))
                {
                    ct.ThrowIfCancellationRequested();

                    var id = e.Attribute("id")?.Value;
                    if (string.IsNullOrEmpty(id)) continue;

                    var x = ParseFloat(e.Attribute("x")?.Value);
                    var y = ParseFloat(e.Attribute("y")?.Value);
                    var fontSize = ParseFloat(e.Attribute("font-size")?.Value, 12);

                    _svgTextNodes.Add((id, x, y, fontSize));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] 解析失败: {ex.Message}");
            }
        }

        private float ParseFloat(string value, float defaultValue = 0)
        {
            return float.TryParse(value, out var result) ? result : defaultValue;
        }

        /// <summary>
        /// 等待图片加载完成
        /// </summary>
        private async Task WaitForImageLoad(CancellationToken ct)
        {
            const int maxAttempts = 50;
            int attempt = 0;

            while (FlangeImage.Width <= 1 || FlangeImage.Height <= 1)
            {
                ct.ThrowIfCancellationRequested();
                attempt++;

                if (attempt > maxAttempts)
                {
                    throw new TimeoutException("Image loading timed out");
                }

                await Task.Delay(100, ct);
            }
        }

        /// <summary>
        /// 渲染SVG标签
        /// </summary>
        private void RenderSvgLabels(Dictionary<string, string> dataMap)
        {
            DynamicOverlay.Children.Clear();

            double imgW = FlangeImage.Width, imgH = FlangeImage.Height;
            if (imgW <= 1 || imgH <= 1) return;

            // 计算缩放比例和偏移
            float scale = Math.Min((float)(imgW / _vbW), (float)(imgH / _vbH));
            float drawW = _vbW * scale, drawH = _vbH * scale;
            float offsetX = (float)((imgW - drawW) / 2);
            float offsetY = (float)((imgH - drawH) / 2);

            // 特殊Y偏移表（像素值，正数往下，负数往上）
            var yOffsets = new Dictionary<string, float>
            {
                ["K"] = -8f,
                ["d"] = -8f,
                ["W"] = -8f,
                ["num"] = -10f,
                ["Y"] = -5f,
                ["P"] = -5f,
                ["X"] = -5f,
                ["α"] = -5f,
                ["f1"] = -8f,
                ["f2"] = -8f,
                ["f3"] = -8f,
                ["C"] = -5f,
                ["B1"] = -5f,
                ["R1MAX"] = -5f,
                ["En"] = -5f,
                ["F"] = -15f,
                ["J"] = -5f,
                ["P"] = -5f,
                ["RN"] = -5f,
                ["R"] = -5f,
                ["U"] = -8f,
                ["Z"] = -8f,
                ["RJF"] = -8f,
            };

            // 特殊X偏移表
            var xOffsets = new Dictionary<string, float>
            {
                ["C"] = 5f,
                ["F"] = 15f,
                ["H"] = 5f,
                ["α"] = 10f,
                ["num"] = 30f,
                ["A-2S"] = 5f,
            };

            foreach (var node in _svgTextNodes)
            {
                // 跳过未提供数据的节点
                if (!dataMap.TryGetValue(node.Id, out var txt))
                    continue;

                // 计算像素坐标
                float px = offsetX + node.X * scale;
                float py = offsetY + node.Y * scale;

                // 应用特殊偏移
                if (yOffsets.TryGetValue(node.Id, out var extraY))
                    py += extraY;
                if (xOffsets.TryGetValue(node.Id, out var extraX))
                    px += extraX;

                // 转成相对坐标
                double relX = px / imgW;
                double relY = py / imgH;

                // 创建标签
                var lbl = new Label
                {
                    Text = txt,
                    FontSize = node.FontSize,
                    TextColor = Colors.Blue,
                };

                // 设置位置
                AbsoluteLayout.SetLayoutFlags(lbl, AbsoluteLayoutFlags.PositionProportional);
                AbsoluteLayout.SetLayoutBounds(
                    lbl,
                    new Rect(relX, relY, AbsoluteLayout.AutoSize, AbsoluteLayout.AutoSize)
                );

                DynamicOverlay.Children.Add(lbl);
            }
        }


        //移除国标控件
        private void ResetViewState()
        {
            // 移除任何现有的 "没有找到匹配的数据" 标签
            var old = tuzhi.Children
                           .OfType<Label>()
                           .FirstOrDefault(x => x.AutomationId == "NoDataMsg");
            if (old != null) tuzhi.Children.Remove(old);

            // 确保所有视图元素可见
            FlangeImage.IsVisible = true;
               
            dis.IsVisible = dis2.IsVisible = ResultLabel.IsVisible = true;
        }

        #endregion


    }
}

