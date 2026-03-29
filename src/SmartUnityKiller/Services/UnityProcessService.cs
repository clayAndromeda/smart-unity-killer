using System.Diagnostics;
using System.Management;
using SmartUnityKiller.Models;

namespace SmartUnityKiller.Services;

public static class UnityProcessService
{
    public static List<UnityProcessInfo> GetUnityProcesses()
    {
        var processes = Process.GetProcessesByName("Unity");
        var commandLines = GetCommandLines(processes.Select(p => p.Id));
        var result = new List<UnityProcessInfo>();

        foreach (var process in processes)
        {
            try
            {
                var title = process.MainWindowTitle;
                commandLines.TryGetValue(process.Id, out var cmdInfo);
                var commandLine = cmdInfo?.CommandLine ?? string.Empty;
                var executablePath = cmdInfo?.ExecutablePath ?? string.Empty;
                var projectPath = ExtractProjectPath(commandLine);
                var projectName = ExtractProjectName(title, projectPath);
                if (projectName is null)
                    continue;

                result.Add(new UnityProcessInfo
                {
                    ProcessId = process.Id,
                    ProjectName = projectName,
                    WindowTitle = title,
                    CommandLine = commandLine,
                    ProjectPath = projectPath,
                    ExecutablePath = executablePath,
                    MemoryUsageMB = process.WorkingSet64 / (1024 * 1024),
                    Responding = process.Responding,
                });
            }
            catch
            {
                // プロセスが既に終了している場合はスキップ
            }
        }

        return result;
    }

    public static void KillProcess(int processId)
    {
        var process = Process.GetProcessById(processId);
        process.Kill();
    }

    private static string? ExtractProjectName(string windowTitle, string projectPath)
    {
        // まずウィンドウタイトルから試行
        if (!string.IsNullOrWhiteSpace(windowTitle))
        {
            // Unity Editorのタイトル形式: "ProjectName - SceneName - Platform - Unity Version"
            var parts = windowTitle.Split(" - ");
            if (parts.Length > 0 && !string.IsNullOrWhiteSpace(parts[0]))
                return parts[0].Trim();
        }

        // フォールバック: コマンドライン引数の -projectPath からフォルダ名を取得
        if (!string.IsNullOrEmpty(projectPath))
            return System.IO.Path.GetFileName(projectPath.TrimEnd('\\', '/'));

        return null;
    }

    private static string ExtractProjectPath(string commandLine)
    {
        if (string.IsNullOrEmpty(commandLine))
            return string.Empty;

        var index = commandLine.IndexOf("-projectPath", StringComparison.OrdinalIgnoreCase);
        if (index < 0)
            return string.Empty;

        var afterFlag = commandLine[(index + "-projectPath".Length)..].TrimStart();

        // クォートで囲まれたパスに対応
        if (afterFlag.StartsWith('"'))
        {
            var endQuote = afterFlag.IndexOf('"', 1);
            return endQuote > 0 ? afterFlag[1..endQuote] : afterFlag[1..];
        }

        // スペースで区切られたパス
        var endSpace = afterFlag.IndexOf(' ');
        return endSpace > 0 ? afterFlag[..endSpace] : afterFlag;
    }

    private record CommandLineInfo(string CommandLine, string ExecutablePath);

    private static Dictionary<int, CommandLineInfo> GetCommandLines(IEnumerable<int> processIds)
    {
        var result = new Dictionary<int, CommandLineInfo>();
        try
        {
            var idSet = new HashSet<int>(processIds);
            var idList = string.Join(",", idSet);
            using var searcher = new ManagementObjectSearcher(
                $"SELECT ProcessId, CommandLine, ExecutablePath FROM Win32_Process WHERE ProcessId IN ({idList})");

            foreach (var obj in searcher.Get())
            {
                var pid = Convert.ToInt32(obj["ProcessId"]);
                var cmd = obj["CommandLine"]?.ToString() ?? string.Empty;
                var exe = obj["ExecutablePath"]?.ToString() ?? string.Empty;
                result[pid] = new CommandLineInfo(cmd, exe);
            }
        }
        catch
        {
            // WMIへのアクセスに失敗した場合は空の結果を返す
        }

        return result;
    }
}
