// Page3.xaml.cs — 带注释的完整尺寸 → 壁厚联动逻辑

using MauiApp2.Controls;
using Microsoft.Maui.Controls;
using NPOI.XSSF.UserModel;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SQLite;
using MathNet.Numerics.LinearAlgebra.Factorization;

namespace MauiApp2.page
{
    public partial class Page3 : ContentPage
    {
        // private List<PipeData> _allPipes = new(); // 所有管道数据
        // SQLite 连接
        private readonly SQLiteAsyncConnection _db;
        private List<PipeData> _allPipes = new();

        public Page3()
        {
            InitializeComponent();
            // 1) 初始化 SQLite
            var dbPath = Path.Combine(FileSystem.AppDataDirectory, "pipedata.db");
            _db = new SQLiteAsyncConnection(dbPath);

            // 2) 如果需要第一次运行时建表并填充，从 Excel 导入到 SQLite（可选）
            _ = InitDatabaseAsync();

            // 注册下拉事件
            standerBox.SelectedItemChanged += async (_, std) => await OnStandardChangedAsync(std);
            xilieBox.SelectedItemChanged += OnXilieChanged;
            sizeBox.SelectedItemChanged += OnSizeChanged;
            schBox.SelectedItemChanged += OnFilterChanged;
            MetypeBox.SelectedItemChanged += OnTypeChanged;

            // 初始化标准和系列选项
            standerBox.SetItems(new List<string>
            {
                "ASME B36.10M/19M-2018",
                "B36-10 2004",
                "B36-19 2004",
                "GB/T 17395-2024"
            });
            MetypeBox.SetItems(new List<string>
            {
                "普通钢管",
                "精密钢管",
                "不锈钢钢管"
            });

            xilieBox.SetItems(new List<string>
            {
                "系列Ⅰ",
                "系列Ⅱ",
                "系列Ⅲ"
            });


            ////// 默认标准
            //standerBox.SelectedItem = "ASME B36.10M/19M-2018";
            //MetypeBox.SelectedItem = MetypeBox.Items.First();
            ////OnStandardChanged(standerBox, standerBox.SelectedItem!);
            //OnStandardChangedAsync(standerBox.SelectedItem);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            // —— 一定要在任何查询之前完成数据库初始化 —— 
            await InitDatabaseAsync();

            // 然后再给 Picker 赋初始值（会触发 SelectedItemChanged）
            standerBox.SelectedItem = "ASME B36.10M/19M-2018";
            MetypeBox.SelectedItem = MetypeBox.Items.First();
            OnStandardChangedAsync(standerBox.SelectedItem);
        }
        // —— 第一次启动：确保表存在，且（如需要）从 Excel 批量导入到 SQLite
        private async Task InitDatabaseAsync()
        {
            await _db.CreateTableAsync<PipeData>();

            // 如果表已存在且有数据，就直接返回
            var count = await _db.Table<PipeData>().CountAsync();
            if (count > 0) return;

            // 否则，用 NPOI 读取 Excel 并批量插入
            using var stream = await FileSystem.OpenAppPackageFileAsync("pipedata.xlsx");
            if (stream == null)
            {
                Debug.WriteLine("错误：未找到Excel文件");
                return;
            }

            var wb = new XSSFWorkbook(stream);

            // 对应 sheet 索引: 0,2,3,4,5,6
            // 举例只示 ASME B36.10M、B36-10 2004、GB/T 普通钢管 三种，真实可按照你原来逻辑分多次读
            var mappings = new[]
            {
                new { Index = 0, Standard = "ASME B36.10M/19M-2018", TubeType = "" },
                new { Index = 2, Standard = "B36-10 2004", TubeType = "" },
                new { Index = 3, Standard = "B36-19 2004", TubeType = "" },
                new { Index = 4, Standard = "GB/T 17395-2024", TubeType = "普通钢管" },
                new { Index = 5, Standard = "GB/T 17395-2024", TubeType = "精密钢管" },
                new { Index = 6, Standard = "GB/T 17395-2024", TubeType = "不锈钢钢管" }
                 // 如果系列Ⅱ/Ⅲ也分开，可以在此再添加两条 mapping 并从对应列读取 Series2/3...
            };

            var batch = new List<PipeData>();
            foreach (var m in mappings)
            {
                var sheet = wb.GetSheetAt(m.Index);
                for (int r = 1; r <= sheet.LastRowNum; r++)
                {
                    var row = sheet.GetRow(r);
                    if (row == null) continue;
                    batch.Add(new PipeData
                    {
                        Standard = m.Standard,
                        TubeType = m.TubeType,
                        //Series = m.Series,
                        NPS = row.GetCell(0)?.ToString().Trim() ?? "",
                        DN = row.GetCell(1)?.ToString().Trim() ?? "",
                        SCH = row.GetCell(2)?.ToString().Trim() ?? "",
                        OD = row.GetCell(3)?.ToString().Trim() ?? "",
                        WallThk = row.GetCell(4)?.ToString().Trim() ?? "",
                        HalfOD = row.GetCell(5)?.ToString().Trim() ?? "",
                        InnerDiameter = row.GetCell(6)?.ToString().Trim() ?? "",
                        WtUnitLen = row.GetCell(7)?.ToString().Trim() ?? "",
                        WtUnitLenWater = row.GetCell(8)?.ToString().Trim() ?? "",
                        Series1 = row.GetCell(9)?.ToString()?.Trim() ?? "",
                        Series2 = row.GetCell(10)?.ToString()?.Trim() ?? "",
                        Series3 = row.GetCell(11)?.ToString()?.Trim() ?? "",

                    });
                }
            }

            // 批量插入
            await _db.InsertAllAsync(batch);
        }

       



        // ✅ 标准改变 → 加载 Excel 表 + 判断是否显示系列框
        private async Task OnStandardChangedAsync(string newStd)
        {
            // **新**：先更新布局列的可见性
            UpdatePickerLayouts();
            ClearLabel();
            loader.IsRunning = loader.IsVisible = true;
            // await LoadExcelAsync(newStd);
            // ← 改为从 SQLite 拉取
            await LoadDataFromDbAsync(newStd);
            bool isGb = newStd.StartsWith("GB/T 17395");
            if (isGb)
                xilieBox.SelectedItem = "系列Ⅰ";
            {
                // 非GB标准直接填充
                FillPickers();
                AutoSelectFirstSize(); // 新增方法自动触发壁厚加载
            }
            loader.IsRunning = loader.IsVisible = false;
        }

        // ✅ 系列改变 → 重新填充尺寸下拉
        private void OnXilieChanged(object sender, string newXilie)
        {
            if (!standerBox.SelectedItem.ToString().StartsWith("GB/T")) return;
            Dispatcher.Dispatch(() =>
            {
                FillPickers();
                AutoSelectFirstSize();
                OnFilterChanged(null, null);
            });
        }
        // ✅ 新增：自动选择第一个尺寸并触发壁厚加载
        private void AutoSelectFirstSize()
        {
            if (sizeBox.Items.Count > 0)
            {
                sizeBox.SelectedItem = sizeBox.Items[0];
                OnSizeChanged(sizeBox, null); // 手动触发壁厚加载
                OnFilterChanged(schBox, null);
            }
        }
        // ✅ 用户选择尺寸后 → 匹配所有壁厚
        private  void  OnSizeChanged(object sender, string? _)
        {
            var selectedSize = sizeBox.SelectedItem?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(selectedSize))
            {
                schBox.SetItems(new List<string>());
                return;
            }

            try
            {
                var schs = _allPipes
                    .Where(p => p.DN == selectedSize)
                    .Select(p => p.SCH)
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Distinct()
                    .ToList();

                schBox.SetItems(schs?.Count > 0 ? schs : new List<string>());
                schBox.SelectedItem = schs?.FirstOrDefault(); // 自动选择第一个壁厚
                OnFilterChanged(schBox, null);
            }
            catch
            {
                schBox.SetItems(new List<string>());
            }
        }

        // —— 新增：管材类型变化
        private void OnTypeChanged(object sender, string newType)
        {
            // 如果是“精密钢管”，只保留“系列Ⅰ”
            if (newType == "精密钢管")
            {
                xilieBox.SetItems(new List<string>{ "系列Ⅰ" });
                xilieBox.SelectedItem = "系列Ⅰ";
            }
            else
            {
                // 普通 & 不锈 → 恢复全部系列
          
                xilieBox.SetItems(new List<string>{ "系列Ⅰ", "系列Ⅱ", "系列Ⅲ" });
                // 如果当前选的系列不在新列表里，需要重置
                if (!xilieBox.Items.Contains(xilieBox.SelectedItem))
                    xilieBox.SelectedItem = xilieBox.Items.First();
            }
            
            // “系列”变化后，需要重新填尺寸
            //OnStandardChanged(standerBox, standerBox.SelectedItem!);
            OnXilieChanged(xilieBox, xilieBox.SelectedItem!);
        }

        // ✅ 填充尺寸下拉（同时清空壁厚）
        private void FillPickers()
        {
            var std = standerBox.SelectedItem?.ToString()?.Trim() ?? "";
            var isGb = std.StartsWith("GB/T 17395");
            var sizes = new List<string>();
            var type= MetypeBox.SelectedItem?.ToString()?.Trim() ?? "";
            var isPT=type.StartsWith("普通");
            var isJM= type.StartsWith("精密");
            var isBXG = type.StartsWith("不锈钢");
            if (isGb)
            {
                var series = xilieBox.SelectedItem?.ToString()?.Trim();
                if (isPT || isBXG)
                    sizes = series switch
                    {
                        "系列Ⅰ" => _allPipes.Select(p => p.Series1).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList(),
                        "系列Ⅱ" => _allPipes.Select(p => p.Series2).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList(),
                        "系列Ⅲ" => _allPipes.Select(p => p.Series3).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList(),
                        _ => new List<string>()
                    };
                else if (isJM)
                    sizes = _allPipes.Select(p => p.DN).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();
            }
            else
            {
                sizes = _allPipes.Select(p => p.DN).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();
            }

            sizeBox.SetItems(sizes);
            sizeBox.SelectedItem = sizes.FirstOrDefault();
            schBox.SetItems(new List<string>()); // 清空壁厚

        }


        // ✅ 查询结果匹配并更新界面
        private void OnFilterChanged(object sender, string _)
        {
            ClearLabel();

            if (sizeBox.SelectedItem == null || schBox.SelectedItem == null)
                return;

            var size = sizeBox.SelectedItem!;
            var sch = schBox.SelectedItem!;
            var match = _allPipes.FirstOrDefault(p => p.DN == size && p.SCH == sch);

            if (match == null || new[]
            {
                match.OD, match.WallThk, match.HalfOD, match.InnerDiameter,
                match.WtUnitLen, match.WtUnitLenWater
            }.Any(val => string.Equals(val?.Trim(), "N/A", StringComparison.OrdinalIgnoreCase)))
            {
                ClearLabel();
                return;
            }

            jp.Text = match.OD;
            j.Text = match.WallThk;
            ee.Text = double.TryParse(match.HalfOD, out var odVal) ? odVal.ToString("F2") : match.HalfOD;
            k.Text = double.TryParse(match.InnerDiameter, out var idVal) ? idVal.ToString("F2") : match.InnerDiameter;
            pk.Text = $"重量：{match.WtUnitLen}  kg/m\n满水重量：{match.WtUnitLenWater}  kg/m";
            dis1.Text = $"DN{match.DN}  NPS{match.NPS}''  SCH{match.SCH}";

            if (standerBox.SelectedItem?.ToString()?.Trim().StartsWith("GB/T 17395") == true)
            {
                j.Text = match.SCH;
                double wg = double.TryParse(match.WtUnitLen, out var wVal) ? wVal : 0.0;

                dis1.Text = $"公称外径{match.DN}    壁厚{match.SCH}";
                pk.Text = $"理论重量：{wg:F3}  kg/m";
            }
        }

        //// ✅ 加载 Excel 指定 Sheet
        //private async Task LoadExcelAsync(string std )
        //{
        
        //    _allPipes.Clear();
        //    const string fileName = "pipedata.xlsx";

        //    // 1) 先根据标准和管材类型决定 sheetIndex
        //    int sheetIndex = 0;
        //    if (std.StartsWith("B36-10 2004", StringComparison.OrdinalIgnoreCase))
        //    {
        //        sheetIndex = 2;
        //    }
        //    else if (std.StartsWith("B36-19 2004", StringComparison.OrdinalIgnoreCase))
        //    {
        //        sheetIndex = 3;
        //    }
        //    else if (std.StartsWith("GB/T 17395", StringComparison.OrdinalIgnoreCase))
        //    {
        //        // 注意：这里要跟 MetypeBox.Item 完全一致
        //        var tubeType = MetypeBox.SelectedItem?.ToString()?.Trim();
        //        switch (tubeType)
        //        {
        //            case "普通钢管":
        //                sheetIndex = 4;
        //                break;
        //            case "精密钢管":
        //                sheetIndex = 5;
        //                break;
        //            case "不锈钢钢管":
        //                sheetIndex = 6;
        //                break;
        //            default:
        //                sheetIndex = 4; // 安全兜底
        //                break;
        //        }
        //    }
        //    else sheetIndex = 0;

        //    using var stream = await FileSystem.OpenAppPackageFileAsync(fileName);
        //    var wb = new XSSFWorkbook(stream);
        //    var sheet = wb.GetSheetAt(sheetIndex);
        //    Console.Write(sheetIndex);
        //    Debug.WriteLine($"[LoadExcel] std={std} type={MetypeBox.SelectedItem} → sheetIndex={sheetIndex}");
        //    for (int r = 1; r <= sheet.LastRowNum; r++)
        //    {
        //        var row = sheet.GetRow(r);
        //        if (row == null) continue;

        //        var pd = new PipeData
        //        {
        //            NPS = row.GetCell(0)?.ToString()?.Trim() ?? "",
        //            DN = row.GetCell(1)?.ToString()?.Trim() ?? "",
        //            SCH = row.GetCell(2)?.ToString()?.Trim() ?? "",
        //            OD = row.GetCell(3)?.ToString()?.Trim() ?? "",
        //            WallThk = row.GetCell(4)?.ToString()?.Trim() ?? "",
        //            HalfOD = row.GetCell(5)?.ToString()?.Trim() ?? "",
        //            ID = row.GetCell(6)?.ToString()?.Trim() ?? "",
        //            WtUnitLen = row.GetCell(7)?.ToString()?.Trim() ?? "",
        //            WtUnitLenWater = row.GetCell(8)?.ToString()?.Trim() ?? "",
        //            Series1 = row.GetCell(9)?.ToString()?.Trim() ?? "",
        //            Series2 = row.GetCell(10)?.ToString()?.Trim() ?? "",
        //            Series3 = row.GetCell(11)?.ToString()?.Trim() ?? "",

        //        };
        //        _allPipes.Add(pd);
        //    }
        //}

        // —— 用 SQLite 取代原来 LoadExcelAsync —— 
        private async Task LoadDataFromDbAsync(string standard)
        {
            // 1) 基本查询条件
            var query = _db.Table<PipeData>()
                .Where(p => p.Standard == standard);

            // 2) 如果 GB/T，还得加 TubeType  过滤
            if (standard.StartsWith("GB/T 17395", StringComparison.OrdinalIgnoreCase))
            {
                var type = MetypeBox.SelectedItem?.ToString();
                //var series = xilieBox.SelectedItem?.ToString();
                query = query.Where(p => p.TubeType == type);
               // —— 全部 DN
            }

            _allPipes = await query.ToListAsync();
        }

        private void ClearLabel()
        {
            dis1.Text = "未找到匹配的数据";
            jp.Text = j.Text = ee.Text = k.Text = pk.Text = "";
        }

        /// <summary>
        /// 根据当前标准隐藏或显示“系列”“尺寸”“壁厚”列
        /// </summary>
        private void UpdatePickerLayouts()
        {
            bool isGb = standerBox.SelectedItem?.ToString()?.StartsWith("GB/T") == true;

            // “系列”这列
            // 1) 列宽
            ParamsGrid0.ColumnDefinitions[1].Width = isGb ? GridLength.Star : new GridLength(0);
            HeaderGrid.ColumnDefinitions[0].Width = isGb ? GridLength.Star : new GridLength(0);
            ParamsGrid.ColumnDefinitions[0].Width = isGb ? GridLength.Star : new GridLength(0);

            // 2) 子控件可见性：Border (x:Name="Bxl") 以及 里面的 Label (x:Name="Lxl")
            Bxl.IsVisible = Lxl.IsVisible = isGb;
            xilieBox.IsVisible = isGb;

            // 其余两列一律显示
            HeaderGrid.ColumnDefinitions[1].Width = GridLength.Star;
            HeaderGrid.ColumnDefinitions[2].Width = GridLength.Star;
            ParamsGrid.ColumnDefinitions[1].Width = GridLength.Star;
            ParamsGrid.ColumnDefinitions[2].Width = GridLength.Star;
        }


    }


}


[Table("PipeData")]
public class PipeData
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    // 区分不同标准
    public string Standard { get; set; } = "";

    // 区分 GB/T 下不同管材类型
    public string TubeType { get; set; } = "";

    // GB/T 下的系列Ⅰ/Ⅱ/Ⅲ，只在 GB/T 时用
     // public string Series { get; set; } = "";

    // 通用字段
    public string NPS { get; set; } = "";
    public string DN { get; set; } = "";
    public string SCH { get; set; } = "";
    public string OD { get; set; } = "";
    public string WallThk { get; set; } = "";
    public string HalfOD { get; set; } = "";
    public string InnerDiameter { get; set; } = "";
    public string WtUnitLen { get; set; } = "";
    public string WtUnitLenWater { get; set; } = "";
    public string Series1 { get; set; } = "";
    public string Series2 { get; set; } = "";
    public string Series3 { get; set; } = "";
}