namespace ETL.Application.Common.Runtime
{
    public sealed class RuntimeTrackOptions
    {
        public bool EmitTelemetry { get; set; } = false;
        public bool EmitLog { get; set; } = true;
        public bool PersistEvent { get; set; } = false;
        public bool MeasureDuration { get; set; } = true;

        public IReadOnlyDictionary<string, object>? Tags { get; set; }
    }
}