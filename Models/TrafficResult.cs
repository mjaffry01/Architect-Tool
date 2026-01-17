using System.Text;

namespace Architect_Tool.Models
{
    public class TrafficResult
    {
        public double MauApprox { get; set; }

        public double DailyRequests { get; set; }
        public double AvgRequestsPerActiveHour { get; set; }
        public double PeakRequestsPerHour { get; set; }
        public double FestivalRequestsPerHour { get; set; }

        public double AvgRps { get; set; }
        public double PeakRps { get; set; }
        public double FestivalRps { get; set; }

        public double AvgHourlyActiveUsers { get; set; }
        public double PeakHourlyUsers { get; set; }
        public double FestivalHourlyUsers { get; set; }

        public double WeeklyRequests { get; set; }
        public double MonthlyRequests { get; set; }
        public double YearlyRequests { get; set; }

        public double AvgMbps { get; set; }
        public double PeakMbps { get; set; }
        public double FestivalMbps { get; set; }

        public string ToSummaryText(Architect_Tool.Models.TrafficInputs inp)
        {
            var sb = new StringBuilder();

            sb.AppendLine("=== Traffic Sizing Summary ===");
            sb.AppendLine("DAU:                    " + inp.DAU.ToString("N0"));
            sb.AppendLine("Active hours/day:       " + inp.ActiveHoursPerDay.ToString("N0"));
            sb.AppendLine("Stickiness (DAU/MAU):   " + inp.Stickiness.ToString("0.00"));
            sb.AppendLine();

            sb.AppendLine("Approx user base (MAU): " + MauApprox.ToString("N0"));
            sb.AppendLine();

            sb.AppendLine("=== Users (rough) ===");
            sb.AppendLine("Avg hourly active users:     " + AvgHourlyActiveUsers.ToString("N0"));
            sb.AppendLine("Peak hour users:             " + PeakHourlyUsers.ToString("N0"));
            sb.AppendLine("Festival/Black Friday users: " + FestivalHourlyUsers.ToString("N0"));
            sb.AppendLine();

            sb.AppendLine("=== Requests ===");
            sb.AppendLine("Daily requests:              " + DailyRequests.ToString("N0"));
            sb.AppendLine("Avg per active hour:         " + AvgRequestsPerActiveHour.ToString("N0"));
            sb.AppendLine("Peak hour requests:          " + PeakRequestsPerHour.ToString("N0"));
            sb.AppendLine("Festival hour requests:      " + FestivalRequestsPerHour.ToString("N0"));
            sb.AppendLine();

            sb.AppendLine("=== RPS (Requests/sec) ===");
            sb.AppendLine("Avg RPS:                     " + AvgRps.ToString("0.00"));
            sb.AppendLine("Peak RPS:                    " + PeakRps.ToString("0.00"));
            sb.AppendLine("Festival RPS:                " + FestivalRps.ToString("0.00"));
            sb.AppendLine();

            sb.AppendLine("=== Volume over time ===");
            sb.AppendLine("Weekly requests:             " + WeeklyRequests.ToString("N0"));
            sb.AppendLine("Monthly requests (~30d):     " + MonthlyRequests.ToString("N0"));
            sb.AppendLine("Yearly requests:             " + YearlyRequests.ToString("N0"));
            sb.AppendLine();

            sb.AppendLine("=== Bandwidth (payload-only rough) ===");
            sb.AppendLine("Avg throughput:              " + AvgMbps.ToString("0.00") + " Mbps");
            sb.AppendLine("Peak throughput:             " + PeakMbps.ToString("0.00") + " Mbps");
            sb.AppendLine("Festival throughput:         " + FestivalMbps.ToString("0.00") + " Mbps");

            return sb.ToString();
        }
    }
}
