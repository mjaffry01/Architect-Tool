namespace Architect_Tool.Models
{
    public class TrafficInputs
    {
        public double DAU { get; set; }
        public double ActiveHoursPerDay { get; set; }
        public double Stickiness { get; set; } // DAU/MAU

        public double SessionsPerUserPerDay { get; set; }
        public double RequestsPerSession { get; set; }
        public double PayloadKbPerRequest { get; set; }

        public double PeakHourMultiplier { get; set; }
        public double FestivalMultiplier { get; set; }
    }
}
