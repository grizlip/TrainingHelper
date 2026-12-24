
namespace TrainingHelper.App.Settings;

internal sealed class AppSettings
{
    public TimeSpan WorkTime { get; set; } = TimeSpan.FromSeconds(30);
    public TimeSpan BreakTime { get; set; } = TimeSpan.FromSeconds(3);
    public TimeSpan CountdownStart { get; set; } = TimeSpan.FromSeconds(3);
    public string PluginsPath { get; set; } = "Plugins";
}
