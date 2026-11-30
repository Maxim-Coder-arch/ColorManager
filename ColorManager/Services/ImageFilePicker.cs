using Microsoft.Win32;

namespace ColorManager.Services;

public sealed class ImageFilePicker : IImageFilePicker
{
    public string? PickImage()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите изображение",
            Filter = ImageFileSupport.DialogFilter,
            CheckFileExists = true,
            Multiselect = false
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
