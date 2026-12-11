namespace LabelStudio.Presentation.Common
{
    public sealed class FieldValueItem
    {
        public FieldValueItem(string field, string value)
        {
            Field = field;
            Value = value;
        }

        public string Field { get; }
        public string Value { get; }
    }

    public sealed class OptionItem
    {
        public OptionItem(object value, string display)
        {
            Value = value;
            Display = display;
        }

        public object Value { get; }
        public string Display { get; }
    }
}
