using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ColorManager.Models;
using ColorManager.Services;

namespace ColorManager.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private const int PaletteColorCount = 12;
    private const int FeedbackDurationMilliseconds = 1800;

    private readonly IImageColorExtractor _colorExtractor;
    private readonly IPaletteExportService _exportService;
    private readonly IImageFilePicker _filePicker;
    private readonly RelayCommand _copyExportCommand;

    private ColorPalette? _palette;
    private ImageSource? _imagePreview;
    private string _imageFileName = "Файл не выбран";
    private string _imageDetails = "PNG, JPG, BMP, GIF или TIFF";
    private bool _isBusy;
    private bool _isDraggingOver;
    private ExportFormat _exportFormat = ExportFormat.Css;
    private string _exportCode = string.Empty;
    private bool _isFeedbackVisible;
    private string _feedbackText = string.Empty;
    private string _errorMessage = string.Empty;
    private int _feedbackVersion;

    public MainViewModel(
        IImageColorExtractor colorExtractor,
        IPaletteExportService exportService,
        IImageFilePicker filePicker)
    {
        _colorExtractor = colorExtractor;
        _exportService = exportService;
        _filePicker = filePicker;

        LoadImageCommand = new RelayCommand(_ => PickImageAndLoad());
        SelectCssCommand = new RelayCommand(_ => SelectFormat(ExportFormat.Css));
        SelectScssCommand = new RelayCommand(_ => SelectFormat(ExportFormat.Scss));
        CopyColorCommand = new RelayCommand(parameter => CopyColor(parameter as ExtractedColor));

        _copyExportCommand = new RelayCommand(_ => CopyExport(), _ => ExportCode.Length > 0);
        CopyExportCommand = _copyExportCommand;
    }

    public ICommand LoadImageCommand { get; }

    public ICommand SelectCssCommand { get; }

    public ICommand SelectScssCommand { get; }

    public ICommand CopyExportCommand { get; }

    public ICommand CopyColorCommand { get; }

    public ColorPalette? Palette
    {
        get => _palette;
        private set
        {
            if (!SetProperty(ref _palette, value))
            {
                return;
            }

            OnPropertyChanged(nameof(HasPalette));
            OnPropertyChanged(nameof(PaletteSummary));
            RefreshExportCode();
        }
    }

    public bool HasPalette => _palette is { Colors.Count: > 0 };

    public string PaletteSummary => HasPalette ? FormatColorCount(_palette!.Colors.Count) : "Пока пусто";

    public ImageSource? ImagePreview
    {
        get => _imagePreview;
        private set => SetProperty(ref _imagePreview, value);
    }

    public string ImageFileName
    {
        get => _imageFileName;
        private set => SetProperty(ref _imageFileName, value);
    }

    public string ImageDetails
    {
        get => _imageDetails;
        private set => SetProperty(ref _imageDetails, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public bool IsDraggingOver
    {
        get => _isDraggingOver;
        set => SetProperty(ref _isDraggingOver, value);
    }

    public bool IsCssSelected => _exportFormat == ExportFormat.Css;

    public bool IsScssSelected => _exportFormat == ExportFormat.Scss;

    public string ExportCode
    {
        get => _exportCode;
        private set => SetProperty(ref _exportCode, value);
    }

    public bool IsFeedbackVisible
    {
        get => _isFeedbackVisible;
        private set => SetProperty(ref _isFeedbackVisible, value);
    }

    public string FeedbackText
    {
        get => _feedbackText;
        private set => SetProperty(ref _feedbackText, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (!SetProperty(ref _errorMessage, value))
            {
                return;
            }

            OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => _errorMessage.Length > 0;

    public async Task LoadImageAsync(string path)
    {
        if (IsBusy || string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        if (!ImageFileSupport.IsSupported(path))
        {
            ErrorMessage = "Формат файла не поддерживается";
            return;
        }

        if (!File.Exists(path))
        {
            ErrorMessage = "Файл не найден";
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var palette = await _colorExtractor.ExtractAsync(path, PaletteColorCount);

            ImagePreview = CreatePreview(path);
            ImageFileName = Path.GetFileName(path);
            ImageDetails = FormatImageDetails(path, palette);
            Palette = palette;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            ErrorMessage = exception.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void PickImageAndLoad()
    {
        var path = _filePicker.PickImage();

        if (path is not null)
        {
            _ = LoadImageAsync(path);
        }
    }

    private void SelectFormat(ExportFormat format)
    {
        if (_exportFormat != format)
        {
            _exportFormat = format;
            RefreshExportCode();
        }

        OnPropertyChanged(nameof(IsCssSelected));
        OnPropertyChanged(nameof(IsScssSelected));
    }

    private void RefreshExportCode()
    {
        if (_palette is not { Colors.Count: > 0 })
        {
            ExportCode = string.Empty;
            _copyExportCommand.NotifyCanExecuteChanged();
            return;
        }

        ExportCode = _exportFormat == ExportFormat.Css
            ? _exportService.CreateCssVariables(_palette)
            : _exportService.CreateScssVariables(_palette);

        _copyExportCommand.NotifyCanExecuteChanged();
    }

    private void CopyExport()
    {
        _ = CopyToClipboardAsync(ExportCode, "Переменные скопированы в буфер обмена");
    }

    private void CopyColor(ExtractedColor? color)
    {
        if (color is null)
        {
            return;
        }

        _ = CopyToClipboardAsync(color.Hex, $"Цвет {color.Hex} скопирован");
    }

    private async Task CopyToClipboardAsync(string text, string feedbackText)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        try
        {
            Clipboard.SetText(text);
        }
        catch (Exception)
        {
            return;
        }

        var feedbackVersion = ++_feedbackVersion;

        FeedbackText = feedbackText;
        IsFeedbackVisible = true;

        await Task.Delay(FeedbackDurationMilliseconds);

        if (feedbackVersion == _feedbackVersion)
        {
            IsFeedbackVisible = false;
        }
    }

    private static ImageSource CreatePreview(string path)
    {
        var preview = new BitmapImage();

        preview.BeginInit();
        preview.CacheOption = BitmapCacheOption.OnLoad;
        preview.UriSource = new Uri(path, UriKind.Absolute);
        preview.EndInit();
        preview.Freeze();

        return preview;
    }

    private static string FormatImageDetails(string path, ColorPalette palette)
    {
        var extension = Path.GetExtension(path).TrimStart('.').ToUpperInvariant();

        return $"{palette.PixelWidth} × {palette.PixelHeight} px · {extension}";
    }

    private static string FormatColorCount(int count)
    {
        var lastTwoDigits = count % 100;
        var lastDigit = count % 10;

        var word = lastTwoDigits is >= 11 and <= 14
            ? "цветов"
            : lastDigit switch
            {
                1 => "цвет",
                2 or 3 or 4 => "цвета",
                _ => "цветов"
            };

        return $"{count} {word}";
    }
}
