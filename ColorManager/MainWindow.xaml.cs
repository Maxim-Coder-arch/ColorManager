using System.Windows;
using ColorManager.Interop;
using ColorManager.Services;
using ColorManager.ViewModels;

namespace ColorManager;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel(new ImageColorExtractor(), new PaletteExportService(), new ImageFilePicker());
        DataContext = _viewModel;

        SourceInitialized += (_, _) => WindowTheme.ApplyDarkTitleBar(this);
    }

    private void OnWindowDragOver(object sender, DragEventArgs e)
    {
        var file = GetDroppedFile(e);
        var accepted = file is not null && ImageFileSupport.IsSupported(file);

        e.Effects = accepted ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;

        _viewModel.IsDraggingOver = accepted;
    }

    private void OnWindowDragLeave(object sender, DragEventArgs e)
    {
        _viewModel.IsDraggingOver = false;
    }

    private async void OnWindowDrop(object sender, DragEventArgs e)
    {
        _viewModel.IsDraggingOver = false;

        var file = GetDroppedFile(e);

        if (file is null)
        {
            return;
        }

        e.Handled = true;

        await _viewModel.LoadImageAsync(file);
    }

    private static string? GetDroppedFile(DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return null;
        }

        return e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files
            ? files[0]
            : null;
    }
}
