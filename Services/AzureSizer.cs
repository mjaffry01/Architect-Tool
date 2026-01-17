using System;
using System.Text;
using Architect_Tool.Models;

namespace Architect_Tool.Services
{
    public class AzureSizer
    {
        public string BuildSuggestion(TrafficInputs inp, TrafficResult r)
        {
            // Explicit, directional assumptions (tune later / make configurable)
            double headroomFactor = 1.30;
            double targetCpuUtil = 0.60;
            double cpuMsPerRequest = 20.0;
            double p95BurstFactor = 1.50;

            double designRps = r.FestivalRps * headroomFactor;
            double rawCores = (designRps * cpuMsPerRequest) / 1000.0;
            double vcpuNeeded = rawCores / targetCpuUtil;
            int pods1vCpu = (int)Math.Ceiling(vcpuNeeded);

            string tier;
            if (designRps <= 20) tier = "Small";
            else if (designRps <= 100) tier = "Medium";
            else if (designRps <= 500) tier = "Large";
            else tier = "Very Large";

            string edge = (designRps <= 100)
                ? "Front Door (Std/Prem) + WAF. Add APIM (Consumption/Basic) if you need auth/quotas/policies."
                : "Front Door (Std/Prem) + WAF + APIM (Standard/Premium) for throttling, JWT validation, policy, tenant controls.";

            string compute;
            if (tier == "Small")
            {
                compute =
                    "- App Service Premium v3: 1–2 instances, autoscale (CPU/RPS)\n" +
                    "- Or Functions Premium if workload is spiky + stateless";
            }
            else if (tier == "Medium")
            {
                compute =
                    "- App Service Premium v3: 2–4 instances with autoscale\n" +
                    "- Or Container Apps (KEDA autoscale) if containerized\n" +
                    "- Or AKS if you already have platform standards";
            }
            else if (tier == "Large")
            {
                compute =
                    "- Prefer AKS / Container Apps with autoscale (HPA/KEDA)\n" +
                    "- Start ~" + pods1vCpu.ToString("N0") + " pods (assume 1 vCPU each baseline)\n" +
                    "- Split read vs write paths if scaling profiles differ";
            }
            else
            {
                compute =
                    "- AKS with HPA/KEDA + Cluster Autoscaler (recommended)\n" +
                    "- Baseline ~" + pods1vCpu.ToString("N0") + " pods (1 vCPU baseline) then tune using real CPUms/request\n" +
                    "- Separate APIs (sync) vs workers (async) to scale independently";
            }

            string cache = (designRps < 50)
                ? "Optional Redis: add if DB is hot / repeated reads / expensive queries."
                : "Recommended Redis: target 60–90% cache hit on hot reads to protect DB.";

            string db = (designRps <= 20)
                ? "Azure SQL / PostgreSQL single primary + good indexing + pooling."
                : (designRps <= 200)
                    ? "Azure SQL / PostgreSQL with indexing + pooling. Plan a read replica for reporting/search."
                    : "DB scaling plan required: partitioning/sharding, read replicas, aggressive caching, possibly CQRS.";

            string async = (designRps <= 50)
                ? "Optional Service Bus: use for retries/slow tasks (emails, invoices, notifications)."
                : "Recommended Service Bus: offload slow work, keep API latency stable, enable retries/backpressure.";

            double designP95Rps = designRps * p95BurstFactor;

            var sb = new StringBuilder();
            sb.AppendLine("=== Compute Suggestion (metric-driven, directional) ===");
            sb.AppendLine("Tier: " + tier);
            sb.AppendLine();

            sb.AppendLine("Traffic metrics:");
            sb.AppendLine("- Avg RPS:        " + r.AvgRps.ToString("0.00"));
            sb.AppendLine("- Peak RPS:       " + r.PeakRps.ToString("0.00"));
            sb.AppendLine("- Festival RPS:   " + r.FestivalRps.ToString("0.00"));
            sb.AppendLine("- Design RPS:     " + designRps.ToString("0.00") + "  (festival × headroom 1.30)");
            sb.AppendLine("- Design p95:     " + designP95Rps.ToString("0.00") + "  (design × 1.50 burst)");
            sb.AppendLine();

            sb.AppendLine("CPU sizing assumptions:");
            sb.AppendLine("- CPU ms/request: " + cpuMsPerRequest.ToString("0") + " ms (assumed)");
            sb.AppendLine("- Target CPU util: " + (targetCpuUtil * 100).ToString("0") + "%");
            sb.AppendLine("- Est vCPU needed: " + vcpuNeeded.ToString("0.0"));
            sb.AppendLine();

            sb.AppendLine("Edge / API:");
            sb.AppendLine("- " + edge);
            sb.AppendLine();

            sb.AppendLine("Compute:");
            sb.AppendLine(compute);
            sb.AppendLine();

            sb.AppendLine("Cache:");
            sb.AppendLine("- " + cache);
            sb.AppendLine();

            sb.AppendLine("Database:");
            sb.AppendLine("- " + db);
            sb.AppendLine();

            sb.AppendLine("Async:");
            sb.AppendLine("- " + async);
            sb.AppendLine();

            sb.AppendLine("Bandwidth (payload-only, egress rough):");
            sb.AppendLine("- Avg:      " + r.AvgMbps.ToString("0.00") + " Mbps");
            sb.AppendLine("- Peak:     " + r.PeakMbps.ToString("0.00") + " Mbps");
            sb.AppendLine("- Festival: " + r.FestivalMbps.ToString("0.00") + " Mbps");
            sb.AppendLine("Note: real bandwidth is higher (TLS, headers, retries, images/static). Use CDN/Front Door caching.");
            sb.AppendLine();

            sb.AppendLine("Autoscale starter rules:");
            sb.AppendLine("- Scale out: CPU > 60% for 10 min OR RPS/pod above target for 5 min");
            sb.AppendLine("- Scale in : CPU < 40% for 20 min");
            sb.AppendLine("- Min instances/pods >= 2 (HA)");
            sb.AppendLine("- For festivals: scheduled pre-scale 30–60 min before spike");
            sb.AppendLine();

            sb.AppendLine("Inputs used:");
            sb.AppendLine("- Active hours/day: " + inp.ActiveHoursPerDay.ToString("N0"));
            sb.AppendLine("- Sessions/user/day: " + inp.SessionsPerUserPerDay.ToString("0.##"));
            sb.AppendLine("- Requests/session: " + inp.RequestsPerSession.ToString("0.##"));
            sb.AppendLine("- Payload KB/request: " + inp.PayloadKbPerRequest.ToString("0.##"));
            sb.AppendLine("- Peak multiplier: " + inp.PeakHourMultiplier.ToString("0.##"));
            sb.AppendLine("- Festival multiplier: " + inp.FestivalMultiplier.ToString("0.##"));

            return sb.ToString();
        }
    }
}
