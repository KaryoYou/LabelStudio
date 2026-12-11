using LabelStudio.Application.Abstractions;
using LabelStudio.Application.Models;

namespace LabelStudio.Application.Services
{
    public sealed class LabelDataService
    {
        private readonly IExcelLabelDataSource _source;

        public LabelDataService(IExcelLabelDataSource source)
        {
            _source = source;
        }

        public LabelData Load(string filePath, int sheetIndex = 0) => _source.Load(filePath, sheetIndex);
    }
}
