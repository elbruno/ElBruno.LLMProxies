namespace Analytics.Web.Services;

public sealed class DashboardSettingsState
{
    private const int MinAutoRefreshSeconds = 5;
    private const int MaxAutoRefreshSeconds = 300;
    private int _autoRefreshIntervalSeconds = 15;

    public bool AutoRefreshEnabled { get; set; } = true;

    public int AutoRefreshIntervalSeconds
    {
        get => _autoRefreshIntervalSeconds;
        set => _autoRefreshIntervalSeconds = Math.Clamp(value, MinAutoRefreshSeconds, MaxAutoRefreshSeconds);
    }
}
