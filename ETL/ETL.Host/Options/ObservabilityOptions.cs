namespace ETL.Host.Options
{
    public class ObservabilityOptions
    {
        public string ServiceName { get; set; } = "ETL";
        public string ServiceVersion { get; set; } = "1.0.0";
        public bool OtlpEnabled { get; set; }
        public GrafanaOtlpOptions GrafanaOtlp { get; set; } = new();
    }

    public class GrafanaOtlpOptions
    {
        public string LogEndpoint { get; set; } = string.Empty;
        public string TraceEndpoint { get; set; } = string.Empty;
        public string MetricEndpoint { get; set; } = string.Empty;
        public string AuthHeader { get; set; } = string.Empty;
    }
}
