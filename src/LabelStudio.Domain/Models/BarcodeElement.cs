namespace LabelStudio.Domain.Models
{
    public class BarcodeElement : LabelElement
    {
        private string _data = "{序号}";
        private string _formatName = "CODE_128";
        private bool _showText = true;

        public BarcodeElement()
        {
            Name = "条码";
        }

        public string Data { get => _data; set => SetProperty(ref _data, value); }
        public string FormatName { get => _formatName; set => SetProperty(ref _formatName, value); }
        public bool ShowText { get => _showText; set => SetProperty(ref _showText, value); }

        public override LabelElement CreateCopy()
        {
            return CopyBaseTo(new BarcodeElement { Data = Data, FormatName = FormatName, ShowText = ShowText });
        }
    }
}
