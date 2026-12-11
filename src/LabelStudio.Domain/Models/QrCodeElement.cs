namespace LabelStudio.Domain.Models
{
    public class QrCodeElement : LabelElement
    {
        private string _data = "{序号}";
        private int _margin = 1;

        public QrCodeElement()
        {
            Name = "二维码";
        }

        public string Data { get => _data; set => SetProperty(ref _data, value); }
        public int Margin { get => _margin; set => SetProperty(ref _margin, value < 0 ? 0 : value); }

        public override LabelElement CreateCopy()
        {
            return CopyBaseTo(new QrCodeElement { Data = Data, Margin = Margin });
        }
    }
}
