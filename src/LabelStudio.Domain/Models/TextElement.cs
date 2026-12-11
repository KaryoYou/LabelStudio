namespace LabelStudio.Domain.Models
{
    public class TextElement : LabelElement
    {
        private string _text = "{序号}";
        private string _fontName = "微软雅黑";
        private float _fontSizePt = 10f;
        private bool _bold;
        private bool _italic;
        private string _foreColor = "Black";
        private TextHorizontalAlignment _hAlign = TextHorizontalAlignment.Center;
        private TextVerticalAlignment _vAlign = TextVerticalAlignment.Center;
        private bool _autoWrap = true;
        private bool _autoShrink = true;

        public TextElement()
        {
            Name = "文本: {序号}";
        }

        public string Text
        {
            get => _text;
            set
            {
                if (!SetProperty(ref _text, value)) return;
                if (string.IsNullOrWhiteSpace(Name) || Name.StartsWith("文本"))
                {
                    string text = (value ?? string.Empty).Trim();
                    if (string.IsNullOrWhiteSpace(text)) text = "空白";
                    Name = "文本: " + (text.Length > 15 ? text.Substring(0, 15) + "…" : text);
                }
            }
        }

        public string FontName { get => _fontName; set => SetProperty(ref _fontName, value); }
        public float FontSizePt { get => _fontSizePt; set => SetProperty(ref _fontSizePt, value <= 0 ? 1f : value); }
        public bool Bold { get => _bold; set => SetProperty(ref _bold, value); }
        public bool Italic { get => _italic; set => SetProperty(ref _italic, value); }
        public string ForeColor { get => _foreColor; set => SetProperty(ref _foreColor, value); }
        public TextHorizontalAlignment HAlign { get => _hAlign; set => SetProperty(ref _hAlign, value); }
        public TextVerticalAlignment VAlign { get => _vAlign; set => SetProperty(ref _vAlign, value); }
        public bool AutoWrap { get => _autoWrap; set => SetProperty(ref _autoWrap, value); }
        public bool AutoShrink { get => _autoShrink; set => SetProperty(ref _autoShrink, value); }

        public override LabelElement CreateCopy()
        {
            var copy = new TextElement
            {
                Text = Text,
                FontName = FontName,
                FontSizePt = FontSizePt,
                Bold = Bold,
                Italic = Italic,
                ForeColor = ForeColor,
                HAlign = HAlign,
                VAlign = VAlign,
                AutoWrap = AutoWrap,
                AutoShrink = AutoShrink
            };
            return CopyBaseTo(copy);
        }
    }
}
