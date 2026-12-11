namespace LabelStudio.Domain.Models
{
    public class ImageElement : LabelElement
    {
        private string _filePath = string.Empty;
        private bool _stretch = true;

        public ImageElement()
        {
            Name = "图片";
        }

        public string FilePath { get => _filePath; set => SetProperty(ref _filePath, value); }
        public bool Stretch { get => _stretch; set => SetProperty(ref _stretch, value); }

        public override LabelElement CreateCopy()
        {
            return CopyBaseTo(new ImageElement { FilePath = FilePath, Stretch = Stretch });
        }
    }
}
