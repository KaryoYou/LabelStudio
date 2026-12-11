using System.Collections.Generic;

namespace LabelStudio.Application.Abstractions
{
    public interface IPrinterCatalog
    {
        IReadOnlyList<string> GetPrinterNames();
        IReadOnlyList<string> GetPaperSizeNames(string printerName);
    }
}
