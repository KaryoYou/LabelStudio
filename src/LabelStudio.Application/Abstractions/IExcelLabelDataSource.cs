using System.Collections.Generic;
using LabelStudio.Application.Models;

namespace LabelStudio.Application.Abstractions
{
    public interface IExcelLabelDataSource
    {
        LabelData Load(string filePath, int sheetIndex = 0);
        IReadOnlyList<string> GetSheetNames(string filePath);
    }
}
