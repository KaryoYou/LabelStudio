namespace LabelStudio.Application.Models
{
    public sealed class ExportResult
    {
        public ExportResult(int count, string outputDirectory)
        {
            Count = count;
            OutputDirectory = outputDirectory;
        }

        public int Count { get; }
        public string OutputDirectory { get; }
    }
}
