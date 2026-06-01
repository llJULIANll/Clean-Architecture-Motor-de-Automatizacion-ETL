namespace ETL.Application.Common.Runtime
{
    public class ProcessRuntimeConfiguration
    {
        private TimeSpan _heartbeatInterval = TimeSpan.FromSeconds(10);
        private TimeSpan _zombieThreshold = TimeSpan.FromSeconds(30);
        private int _cleanupBatchSize = 10;

        private TimeSpan _cleanupWindow = TimeSpan.FromDays(7);
        private TimeSpan _recoveryWindow = TimeSpan.FromDays(7);

        private static readonly TimeSpan MinHeartbeat = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan MinZombie = TimeSpan.FromSeconds(30);
        private const int _minBatchSize = 1;

        public TimeSpan HeartbeatInterval
        {
            get => _heartbeatInterval;
            set => _heartbeatInterval = value >= MinHeartbeat ? value : MinHeartbeat;
        }

        public TimeSpan ZombieThreshold
        {
            get => _zombieThreshold;
            set => _zombieThreshold = value >= MinZombie ? value : MinZombie;
        }

        public int CleanupBatchSize
        {
            get => _cleanupBatchSize;
            set => _cleanupBatchSize = value >= _minBatchSize ? value : _minBatchSize;
        }

        public TimeSpan CleanupWindow
        {
            get => _cleanupWindow;
            set => _cleanupWindow = value > TimeSpan.Zero ? value : TimeSpan.FromDays(7);
        }

        public TimeSpan RecoveryWindow
        {
            get => _recoveryWindow;
            set => _recoveryWindow = value > TimeSpan.Zero ? value : TimeSpan.FromDays(7);
        }

        public DateTime EffectiveCleanupCutoff()
        {
            return DateTime.UtcNow - CleanupWindow;
        }

        public DateTime EffectiveRecoveryCutoff()
        {
            return DateTime.UtcNow - RecoveryWindow;
        }
    }
}
