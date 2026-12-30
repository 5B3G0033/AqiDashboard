using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using LiveCharts;
using LiveCharts.Wpf;
using Microsoft.Win32;

namespace AqiDashboard
{
    public class AqiResponse
    {
        [JsonPropertyName("records")]
        public List<AqiRecord> Records { get; set; } = new List<AqiRecord>();
    }

    public class AqiRecord
    {
        [JsonPropertyName("sitename")] public string SiteName { get; set; } = "";
        [JsonPropertyName("county")] public string County { get; set; } = "";
        [JsonPropertyName("aqi")] public string Aqi { get; set; } = "";
        [JsonPropertyName("pollutant")] public string Pollutant { get; set; } = "";
        [JsonPropertyName("status")] public string Status { get; set; } = "";
        [JsonPropertyName("pm2.5")] public string Pm25 { get; set; } = "";
        [JsonPropertyName("pm10")] public string Pm10 { get; set; } = "";
        [JsonPropertyName("o3")] public string O3 { get; set; } = "";
        [JsonPropertyName("publishtime")] public string PublishTime { get; set; } = "";

        public double AqiValue => double.TryParse(Aqi, out var v) ? v : 0;
        public double Pm25Value => double.TryParse(Pm25, out var v) ? v : 0;
    }

    public partial class MainWindow : Window
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        private List<AqiRecord> _allRecords = new List<AqiRecord>();
        private ObservableCollection<AqiRecord> _filteredRecords = new ObservableCollection<AqiRecord>();

        public SeriesCollection ChartSeries { get; set; } = new SeriesCollection();
        public List<string> SiteLabels { get; set; } = new List<string>();

        public MainWindow()
        {
            InitializeComponent();
            DgAqi.ItemsSource = _filteredRecords;
            DataContext = this;
        }

        private async void BtnLoad_Click(object sender, RoutedEventArgs e)
        {
            string apiKey = PwdApiKey.Password.Trim();
            if (string.IsNullOrEmpty(apiKey))
            {
                MessageBox.Show("請先輸入環境部 API Key！", "提醒", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                BtnLoad.IsEnabled = false;
                BtnLoad.Content = "讀取中...";

                string url = $"https://data.moenv.gov.tw/api/v2/aqx_p_432?offset=0&limit=1000&format=json&api_key={apiKey}";
                string json = await _httpClient.GetStringAsync(url);

                var data = JsonSerializer.Deserialize<AqiResponse>(json);
                _allRecords = data?.Records ?? new List<AqiRecord>();

                UpdateCountyFilter();
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"讀取開放資料失敗：{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnLoad.IsEnabled = true;
                BtnLoad.Content = "即時讀取 AQI 資料";
            }
        }

        private void BtnLoadDemo_Click(object sender, RoutedEventArgs e)
        {
            _allRecords = new List<AqiRecord>
            {
                new AqiRecord { SiteName = "臺南", County = "臺南市", Aqi = "78", Status = "普通", Pollutant = "細懸浮微粒", Pm25 = "26", Pm10 = "52", O3 = "45", PublishTime = "2026-12-30 09:00" },
                new AqiRecord { SiteName = "安南", County = "臺南市", Aqi = "85", Status = "普通", Pollutant = "細懸浮微粒", Pm25 = "29", Pm10 = "58", O3 = "48", PublishTime = "2026-12-30 09:00" },
                new AqiRecord { SiteName = "善化", County = "臺南市", Aqi = "64", Status = "普通", Pollutant = "懸浮微粒", Pm25 = "20", Pm10 = "44", O3 = "40", PublishTime = "2026-12-30 09:00" },
                new AqiRecord { SiteName = "左營", County = "高雄市", Aqi = "112", Status = "對敏感族群不健康", Pollutant = "細懸浮微粒", Pm25 = "40", Pm10 = "75", O3 = "55", PublishTime = "2026-12-30 09:00" },
                new AqiRecord { SiteName = "小港", County = "高雄市", Aqi = "128", Status = "對敏感族群不健康", Pollutant = "細懸浮微粒", Pm25 = "46", Pm10 = "82", O3 = "50", PublishTime = "2026-12-30 09:00" },
                new AqiRecord { SiteName = "西屯", County = "臺中市", Aqi = "92", Status = "普通", Pollutant = "細懸浮微粒", Pm25 = "31", Pm10 = "60", O3 = "47", PublishTime = "2026-12-30 09:00" },
                new AqiRecord { SiteName = "中山", County = "臺北市", Aqi = "42", Status = "良好", Pollutant = "", Pm25 = "12", Pm10 = "28", O3 = "35", PublishTime = "2026-12-30 09:00" },
                new AqiRecord { SiteName = "花蓮", County = "花蓮縣", Aqi = "28", Status = "良好", Pollutant = "", Pm25 = "7", Pm10 = "18", O3 = "30", PublishTime = "2026-12-30 09:00" }
            };

            UpdateCountyFilter();
            ApplyFilter();
        }

        private void UpdateCountyFilter()
        {
            var counties = _allRecords.Select(r => r.County).Where(c => !string.IsNullOrEmpty(c)).Distinct().OrderBy(c => c).ToList();
            counties.Insert(0, "全部縣市");
            CmbCounty.ItemsSource = counties;
            CmbCounty.SelectedIndex = 0;
        }

        private void CmbCounty_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_allRecords.Count > 0) ApplyFilter();
        }

        private void ApplyFilter()
        {
            string selectedCounty = CmbCounty.SelectedItem?.ToString() ?? "全部縣市";
            var query = selectedCounty == "全部縣市"
                ? _allRecords
                : _allRecords.Where(r => r.County == selectedCounty);

            var list = query.ToList();
            _filteredRecords.Clear();
            foreach (var item in list) _filteredRecords.Add(item);

            // 更新摘要
            var validAqi = list.Where(r => r.AqiValue > 0).ToList();
            double avgAqi = validAqi.Count > 0 ? validAqi.Average(r => r.AqiValue) : 0;
            TxtSummary.Text = $"測站數：{list.Count} ｜ 平均 AQI：{avgAqi:F1}";

            // 更新 LiveCharts 圖表（取前 15 站避免 X 軸過擠）
            var chartData = list.OrderByDescending(r => r.AqiValue).Take(15).ToList();
            SiteLabels.Clear();
            SiteLabels.AddRange(chartData.Select(r => r.SiteName));

            ChartSeries.Clear();
            ChartSeries.Add(new ColumnSeries
            {
                Title = "AQI",
                Values = new ChartValues<double>(chartData.Select(r => r.AqiValue))
            });
            ChartSeries.Add(new ColumnSeries
            {
                Title = "PM2.5 (μg/m³)",
                Values = new ChartValues<double>(chartData.Select(r => r.Pm25Value))
            });

            if (list.Count > 0)
                TxtAdvice.Text = $"目前顯示「{selectedCounty}」，點選下方任一測站即可查看詳細戶外活動建議。";
        }

        private void DgAqi_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgAqi.SelectedItem is AqiRecord rec)
            {
                TxtAdvice.Text = $"【{rec.County} - {rec.SiteName}】AQI {rec.Aqi}（{rec.Status}）→ {GetHealthAdvice(rec.AqiValue)}";
            }
        }

        private string GetHealthAdvice(double aqi)
        {
            if (aqi <= 0) return "暫無有效數值。";
            if (aqi <= 50) return "🟢 良好：適合所有戶外活動，可正常開窗通風。";
            if (aqi <= 100) return "🟡 普通：一般人可正常活動；極敏感族群請留意身體狀況。";
            if (aqi <= 150) return "🟠 對敏感族群不健康：建議減少劇烈戶外運動，外出配戴口罩。";
            if (aqi <= 200) return "🔴 對所有族群不健康：建議減少戶外活動並緊閉門窗。";
            return "🟣 非常不健康／危害：請留在室內並開啟空氣清淨機。";
        }

        private void BtnExportCsv_Click(object sender, RoutedEventArgs e)
        {
            if (_filteredRecords.Count == 0)
            {
                MessageBox.Show("目前沒有可匯出的資料。", "提醒");
                return;
            }

            var dlg = new SaveFileDialog { Filter = "CSV 檔案 (*.csv)|*.csv", FileName = "filtered_aqi.csv" };
            if (dlg.ShowDialog() == true)
            {
                var sb = new StringBuilder();
                sb.AppendLine("測站,縣市,AQI,狀態,指標污染物,PM2.5,PM10,O3,發布時間");
                foreach (var r in _filteredRecords)
                {
                    sb.AppendLine($"{r.SiteName},{r.County},{r.Aqi},{r.Status},{r.Pollutant},{r.Pm25},{r.Pm10},{r.O3},{r.PublishTime}");
                }
                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
                MessageBox.Show("CSV 匯出成功！", "完成");
            }
        }

        private void BtnExportJson_Click(object sender, RoutedEventArgs e)
        {
            if (_filteredRecords.Count == 0)
            {
                MessageBox.Show("目前沒有可匯出的資料。", "提醒");
                return;
            }

            var dlg = new SaveFileDialog { Filter = "JSON 檔案 (*.json)|*.json", FileName = "filtered_aqi.json" };
            if (dlg.ShowDialog() == true)
            {
                var options = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
                File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(_filteredRecords, options), Encoding.UTF8);
                MessageBox.Show("JSON 匯出成功！", "完成");
            }
        }
    }
}