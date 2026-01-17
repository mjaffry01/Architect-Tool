using Architect_Tool.Models;

namespace Architect_Tool.Services
{
    public class TrafficCalculator
    {
        public TrafficResult Calculate(TrafficInputs inp)
        {
            var r = new TrafficResult();

            // MAU approx
            r.MauApprox = inp.DAU / inp.Stickiness;

            // Requests
            r.DailyRequests = inp.DAU * inp.SessionsPerUserPerDay * inp.RequestsPerSession;
            r.AvgRequestsPerActiveHour = r.DailyRequests / inp.ActiveHoursPerDay;
            r.PeakRequestsPerHour = r.AvgRequestsPerActiveHour * inp.PeakHourMultiplier;
            r.FestivalRequestsPerHour = r.PeakRequestsPerHour * inp.FestivalMultiplier;

            // RPS
            r.AvgRps = r.AvgRequestsPerActiveHour / 3600.0;
            r.PeakRps = r.PeakRequestsPerHour / 3600.0;
            r.FestivalRps = r.FestivalRequestsPerHour / 3600.0;

            // Hourly active users (rough)
            r.AvgHourlyActiveUsers = inp.DAU / inp.ActiveHoursPerDay;
            r.PeakHourlyUsers = r.AvgHourlyActiveUsers * inp.PeakHourMultiplier;
            r.FestivalHourlyUsers = r.PeakHourlyUsers * inp.FestivalMultiplier;

            // Time windows
            r.WeeklyRequests = r.DailyRequests * 7.0;
            r.MonthlyRequests = r.DailyRequests * 30.0;
            r.YearlyRequests = r.DailyRequests * 365.0;

            // Bandwidth (payload only) Mbps = (RPS * KB * 8) / 1024
            r.AvgMbps = (r.AvgRps * inp.PayloadKbPerRequest * 8.0) / 1024.0;
            r.PeakMbps = (r.PeakRps * inp.PayloadKbPerRequest * 8.0) / 1024.0;
            r.FestivalMbps = (r.FestivalRps * inp.PayloadKbPerRequest * 8.0) / 1024.0;

            return r;
        }
    }
}
