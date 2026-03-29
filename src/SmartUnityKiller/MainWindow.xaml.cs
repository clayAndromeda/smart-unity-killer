using System.Windows;
using System.Windows.Controls;
using SmartUnityKiller.Models;
using SmartUnityKiller.Services;

namespace SmartUnityKiller;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        RefreshProcessList();
    }

    private void RefreshProcessList()
    {
        var processes = UnityProcessService.GetUnityProcesses();
        ProcessGrid.ItemsSource = processes;
        KillButton.IsEnabled = false;

        StatusText.Text = processes.Count > 0
            ? $"{processes.Count} 件のUnity Editorプロセスが見つかりました"
            : "Unity Editorプロセスが見つかりません";
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshProcessList();
    }

    private void KillButton_Click(object sender, RoutedEventArgs e)
    {
        if (ProcessGrid.SelectedItem is not UnityProcessInfo selected)
            return;

        var result = MessageBox.Show(
            $"プロジェクト「{selected.ProjectName}」(PID: {selected.ProcessId}) を終了しますか？",
            "確認",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result == MessageBoxResult.Yes)
        {
            try
            {
                UnityProcessService.KillProcess(selected.ProcessId);
                MessageBox.Show("プロセスを終了しました。", "完了", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"プロセスの終了に失敗しました:\n{ex.Message}", "エラー", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            RefreshProcessList();
        }
    }

    private void ProcessGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        KillButton.IsEnabled = ProcessGrid.SelectedItem is not null;
    }
}
