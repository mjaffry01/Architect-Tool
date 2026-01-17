using Architect_Tool.Models;
using Architect_Tool.Services;
using Microsoft.Win32;
using System;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace Architect_Tool
{
    public partial class MainWindow : Window
    {
        private readonly TrafficCalculator _calculator = new TrafficCalculator();
        private readonly AzureSizer _sizer = new AzureSizer();

        private TrafficInputs _lastInputs;
        private TrafficResult _lastResult;
        private bool _hasResult;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void SubmitButton_Click(object sender, RoutedEventArgs e)
        {
            TxtError.Text = "";
            TxtResults.Text = "";
            TxtCompute.Text = "";

            TrafficInputs inp;
            string error;
            if (!TryReadInputs(out inp, out error))
            {
                TxtError.Text = error;
                return;
            }

            var result = _calculator.Calculate(inp);

            TxtResults.Text = result.ToSummaryText(inp);
            TxtCompute.Text = _sizer.BuildSuggestion(inp, result);

            _lastInputs = inp;
            _lastResult = result;
            _hasResult = true;
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            TxtDAU.Text = "10000";
            CmbActiveHours.SelectedIndex = 2; // 16
            CmbStickiness.SelectedIndex = 2;  // 0.20
            TxtSessionsPerUserPerDay.Text = "1.5";
            TxtRequestsPerSession.Text = "20";
            TxtPayloadKb.Text = "50";
            TxtPeakMultiplier.Text = "2";
            TxtFestivalMultiplier.Text = "2.5";

            TxtError.Text = "";
            TxtResults.Text = "";
            TxtCompute.Text = "";

            _hasResult = false;
        }

        private bool TryReadInputs(out TrafficInputs inp, out string error)
        {
            inp = new TrafficInputs();
            error = "";

            double dau;
            if (!TryParseDouble(TxtDAU.Text, out dau) || dau <= 0)
            {
                error = "DAU must be a number greater than 0.";
                return false;
            }

            ComboBoxItem hoursItem = CmbActiveHours.SelectedItem as ComboBoxItem;
            double activeHours;
            if (hoursItem == null || !TryParseDouble(hoursItem.Content.ToString(), out activeHours) || activeHours <= 0 || activeHours > 24)
            {
                error = "Please select valid active hours (1 to 24).";
                return false;
            }

            ComboBoxItem stickItem = CmbStickiness.SelectedItem as ComboBoxItem;
            double stickiness;
            if (stickItem == null || !TryParseDouble(stickItem.Content.ToString(), out stickiness) || stickiness <= 0 || stickiness > 1)
            {
                error = "Please select a valid stickiness value (0 < value <= 1).";
                return false;
            }

            double sessions;
            if (!TryParseDouble(TxtSessionsPerUserPerDay.Text, out sessions) || sessions <= 0)
            {
                error = "Sessions per user per day must be greater than 0.";
                return false;
            }

            double reqPerSession;
            if (!TryParseDouble(TxtRequestsPerSession.Text, out reqPerSession) || reqPerSession <= 0)
            {
                error = "Requests per session must be greater than 0.";
                return false;
            }

            double payloadKb;
            if (!TryParseDouble(TxtPayloadKb.Text, out payloadKb) || payloadKb <= 0)
            {
                error = "Average payload (KB) must be greater than 0.";
                return false;
            }

            double peakMult;
            if (!TryParseDouble(TxtPeakMultiplier.Text, out peakMult) || peakMult < 1)
            {
                error = "Peak hour multiplier must be >= 1.";
                return false;
            }

            double festMult;
            if (!TryParseDouble(TxtFestivalMultiplier.Text, out festMult) || festMult < 1)
            {
                error = "Festival multiplier must be >= 1.";
                return false;
            }

            inp.DAU = dau;
            inp.ActiveHoursPerDay = activeHours;
            inp.Stickiness = stickiness;
            inp.SessionsPerUserPerDay = sessions;
            inp.RequestsPerSession = reqPerSession;
            inp.PayloadKbPerRequest = payloadKb;
            inp.PeakHourMultiplier = peakMult;
            inp.FestivalMultiplier = festMult;

            return true;
        }

        private bool TryParseDouble(string s, out double value)
        {
            if (string.IsNullOrWhiteSpace(s))
            {
                value = 0;
                return false;
            }

            return double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out value)
                   || double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
        }

        // =========================
        // EXPORT : JSON
        // =========================
        private void ExportJson_Click(object sender, RoutedEventArgs e)
        {
            if (!_hasResult)
            {
                TxtError.Text = "Run Submit first, then export.";
                return;
            }

            var sfd = new SaveFileDialog
            {
                Title = "Export Result as JSON",
                Filter = "JSON files (*.json)|*.json",
                FileName = "traffic-sizing-result.json"
            };

            if (sfd.ShowDialog() != true) return;

            try
            {
                var payload = new ExportPayload
                {
                    GeneratedAtLocal = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Inputs = _lastInputs,
                    Result = _lastResult
                };

                var serializer = new DataContractJsonSerializer(typeof(ExportPayload));
                using (var fs = new FileStream(sfd.FileName, FileMode.Create, FileAccess.Write))
                {
                    serializer.WriteObject(fs, payload);
                }

                TxtError.Text = "JSON exported successfully.";
            }
            catch (Exception ex)
            {
                TxtError.Text = "JSON export failed: " + ex.Message;
            }
        }

        // =========================
        // EXPORT : CSV
        // =========================
        private void ExportCsv_Click(object sender, RoutedEventArgs e)
        {
            if (!_hasResult)
            {
                TxtError.Text = "Run Submit first, then export.";
                return;
            }

            var sfd = new SaveFileDialog
            {
                Title = "Export Result as CSV",
                Filter = "CSV files (*.csv)|*.csv",
                FileName = "traffic-sizing-result.csv"
            };

            if (sfd.ShowDialog() != true) return;

            try
            {
                string csv = BuildCsv(_lastInputs, _lastResult);
                File.WriteAllText(sfd.FileName, csv, Encoding.UTF8);

                TxtError.Text = "CSV exported successfully.";
            }
            catch (Exception ex)
            {
                TxtError.Text = "CSV export failed: " + ex.Message;
            }
        }

        private string BuildCsv(TrafficInputs inp, TrafficResult r)
        {
            // One-row CSV (headers + values) - Excel friendly
            string[] headers =
            {
                "GeneratedAt",
                "DAU","ActiveHoursPerDay","Stickiness",
                "SessionsPerUserPerDay","RequestsPerSession","PayloadKbPerRequest",
                "PeakHourMultiplier","FestivalMultiplier",
                "MauApprox",
                "DailyRequests","AvgRequestsPerActiveHour","PeakRequestsPerHour","FestivalRequestsPerHour",
                "AvgRps","PeakRps","FestivalRps",
                "AvgHourlyActiveUsers","PeakHourlyUsers","FestivalHourlyUsers",
                "WeeklyRequests","MonthlyRequests","YearlyRequests",
                "AvgMbps","PeakMbps","FestivalMbps"
            };

            string[] values =
            {
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),

                inp.DAU.ToString(CultureInfo.InvariantCulture),
                inp.ActiveHoursPerDay.ToString(CultureInfo.InvariantCulture),
                inp.Stickiness.ToString(CultureInfo.InvariantCulture),

                inp.SessionsPerUserPerDay.ToString(CultureInfo.InvariantCulture),
                inp.RequestsPerSession.ToString(CultureInfo.InvariantCulture),
                inp.PayloadKbPerRequest.ToString(CultureInfo.InvariantCulture),

                inp.PeakHourMultiplier.ToString(CultureInfo.InvariantCulture),
                inp.FestivalMultiplier.ToString(CultureInfo.InvariantCulture),

                r.MauApprox.ToString(CultureInfo.InvariantCulture),

                r.DailyRequests.ToString(CultureInfo.InvariantCulture),
                r.AvgRequestsPerActiveHour.ToString(CultureInfo.InvariantCulture),
                r.PeakRequestsPerHour.ToString(CultureInfo.InvariantCulture),
                r.FestivalRequestsPerHour.ToString(CultureInfo.InvariantCulture),

                r.AvgRps.ToString(CultureInfo.InvariantCulture),
                r.PeakRps.ToString(CultureInfo.InvariantCulture),
                r.FestivalRps.ToString(CultureInfo.InvariantCulture),

                r.AvgHourlyActiveUsers.ToString(CultureInfo.InvariantCulture),
                r.PeakHourlyUsers.ToString(CultureInfo.InvariantCulture),
                r.FestivalHourlyUsers.ToString(CultureInfo.InvariantCulture),

                r.WeeklyRequests.ToString(CultureInfo.InvariantCulture),
                r.MonthlyRequests.ToString(CultureInfo.InvariantCulture),
                r.YearlyRequests.ToString(CultureInfo.InvariantCulture),

                r.AvgMbps.ToString(CultureInfo.InvariantCulture),
                r.PeakMbps.ToString(CultureInfo.InvariantCulture),
                r.FestivalMbps.ToString(CultureInfo.InvariantCulture)
            };

            return string.Join(",", headers) + Environment.NewLine
                 + string.Join(",", EscapeCsv(values)) + Environment.NewLine;
        }

        private string[] EscapeCsv(string[] values)
        {
            var escaped = new string[values.Length];

            for (int i = 0; i < values.Length; i++)
            {
                string v = values[i] ?? "";
                bool mustQuote = v.Contains(",") || v.Contains("\"") || v.Contains("\n") || v.Contains("\r");

                if (v.Contains("\""))
                    v = v.Replace("\"", "\"\"");

                escaped[i] = mustQuote ? "\"" + v + "\"" : v;
            }

            return escaped;
        }

        [DataContract]
        private class ExportPayload
        {
            [DataMember] public string GeneratedAtLocal { get; set; }
            [DataMember] public TrafficInputs Inputs { get; set; }
            [DataMember] public TrafficResult Result { get; set; }
        }
    }
}
