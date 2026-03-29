namespace SmartUnityKiller.Models;

public class UnityProcessInfo
{
    public int ProcessId { get; init; }
    public string ProjectName { get; init; } = string.Empty;
    public string WindowTitle { get; init; } = string.Empty;
    public string CommandLine { get; init; } = string.Empty;
    public string ProjectPath { get; init; } = string.Empty;
    public string ExecutablePath { get; init; } = string.Empty;
    public long MemoryUsageMB { get; init; }
    public bool Responding { get; init; }

    public string StatusText => Responding ? "応答あり" : "応答なし";
}
