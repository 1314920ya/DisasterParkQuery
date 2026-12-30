using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using LiveCharts;
using LiveCharts.Wpf;

namespace DisasterParkQuery
{
    public partial class MainWindow : Window
    {
        private List<FireRecord> allRecords = new List<FireRecord>();

        public MainWindow()
        {
            InitializeComponent();
            LoadCsvData();
        }

        private void LoadCsvData()
        {
            allRecords.Clear();
            string filePath = "fire_113.csv";

            if (!File.Exists(filePath))
            {
                MessageBox.Show("找不到 fire_113.csv！請確認複製到輸出目錄設定正確");
                return;
            }

            var lines = File.ReadAllLines(filePath);

            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;

                var cols = lines[i].Split(',');
                if (cols.Length < 8) continue;

                var record = new FireRecord
                {
                    City = cols[0].Trim().Replace("臺", "台"),
                    Town = cols[1].Trim(),
                    Road = cols[2].Trim(),
                    ReportTime = cols[3].Trim(),
                    ArriveTime = cols[4].Trim(),
                    Cause = cols[5].Trim(),
                    Death = ParseInt(cols[6]),
                    Injure = ParseInt(cols[7])
                };

                allRecords.Add(record);
            }

            cmbCity.Items.Clear();
            cmbCity.Items.Add("全部");
            foreach (var city in allRecords.Select(r => r.City).Distinct().OrderBy(c => c))
            {
                cmbCity.Items.Add(city);
            }
            cmbCity.SelectedIndex = 0;

            ApplyFilter();
        }

        // 縣市下拉變更
        private void cmbCity_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            ApplyFilter();
        }

        // 日期輸入變更
        private void txtDate_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            ApplyFilter();
        }

        // 同時套用「縣市 + 日期」雙重過濾
        private void ApplyFilter()
        {
            if (cmbCity.SelectedItem == null) return;

            string selectedCity = cmbCity.SelectedItem.ToString();
            string dateText = txtDate.Text.Trim();

            var result = allRecords.AsEnumerable();

            // 縣市過濾
            if (selectedCity != "全部")
            {
                result = result.Where(r => r.City == selectedCity);
            }

            // 日期過濾：輸入 月/日，例如 01/05、1/5
            if (!string.IsNullOrWhiteSpace(dateText))
            {
                result = result.Where(r => DateMatch(r.ReportTime, dateText)
                                         || DateMatch(r.ArriveTime, dateText));
            }

            var list = result.ToList();
            RefreshGrid(list);
            RefreshChart(list);
        }

        // 比對日期：CSV 格式 113-01-05 10:09；輸入格式 01/05
        private bool DateMatch(string csvTime, string input)
        {
            if (string.IsNullOrWhiteSpace(csvTime)) return false;

            // 輸入 01/05 → 拆成 month=01, day=05
            var parts = input.Split('/');
            if (parts.Length != 2) return false;
            if (!int.TryParse(parts[0], out int m) || !int.TryParse(parts[1], out int d)) return false;

            // CSV 時間開頭是 113-01-05，先以 '-' 分割
            var datePart = csvTime.Split(' ')[0];          // 113-01-05
            var dateSeg = datePart.Split('-');
            if (dateSeg.Length < 3) return false;
            if (!int.TryParse(dateSeg[1], out int csvM)) return false;
            if (!int.TryParse(dateSeg[2], out int csvD)) return false;

            return csvM == m && csvD == d;
        }

        private void RefreshGrid(List<FireRecord> records)
        {
            dataGrid.ItemsSource = records;
        }

        private void RefreshChart(List<FireRecord> records)
        {
            var groups = records
                .GroupBy(r => r.City)
                .Select(g => new { City = g.Key, Count = g.Count() })
                .OrderBy(g => g.City)
                .ToList();

            chart.Series.Clear();
            var labels = groups.Select(g => g.City).ToArray();

            var series = new ColumnSeries
            {
                Values = new ChartValues<int>(groups.Select(g => g.Count))
            };

            chart.Series.Add(series);
            chart.AxisX.Clear();
            chart.AxisX.Add(new Axis
            {
                Labels = labels,
                LabelsRotation = -45
            });
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            var selected = dataGrid.SelectedItems.Cast<FireRecord>().ToList();
            if (!selected.Any())
            {
                MessageBox.Show("請先勾選資料！");
                return;
            }

            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "export.csv");
            var header = "縣市,鄉鎮,路段,報案時間,到達時間,起火原因,死亡人數,受傷人數";
            var lines = selected.Select(r =>
                $"{r.City},{r.Town},{r.Road},{r.ReportTime},{r.ArriveTime},{r.Cause},{r.Death},{r.Injure}");
            File.WriteAllLines(path, new[] { header }.Concat(lines));

            MessageBox.Show("已存到桌面 export.csv");
        }

        private int ParseInt(string s)
        {
            int.TryParse(s, out int n);
            return n;
        }
    }

    public class FireRecord
    {
        public string City { get; set; }
        public string Town { get; set; }
        public string Road { get; set; }
        public string ReportTime { get; set; }
        public string ArriveTime { get; set; }
        public string Cause { get; set; }
        public int Death { get; set; }
        public int Injure { get; set; }
    }
}
