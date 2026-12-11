using System;
using System.Collections.Generic;
using System.Drawing.Printing;
using LabelStudio.Application.Abstractions;
using LabelStudio.Domain.Models;

namespace LabelStudio.Infrastructure.Printing
{
    public sealed class PrinterCatalogService : IPrinterCatalog
    {
        public IReadOnlyList<string> GetPrinterNames()
        {
            var names = new List<string>();
            try
            {
                foreach (string name in PrinterSettings.InstalledPrinters)
                {
                    if (!string.IsNullOrWhiteSpace(name)) names.Add(name);
                }
            }
            catch { }
            return names;
        }

        public IReadOnlyList<string> GetPaperSizeNames(string printerName)
        {
            var names = new List<string>
            {
                PrintSettings.TemplatePaperSize,
                PrintSettings.CustomPaperSize
            };

            try
            {
                using (var document = new PrintDocument())
                {
                    if (!string.IsNullOrWhiteSpace(printerName))
                        document.PrinterSettings.PrinterName = printerName;

                    if (!document.PrinterSettings.IsValid) return names;

                    foreach (PaperSize paper in document.PrinterSettings.PaperSizes)
                    {
                        if (paper.Width > 0 && paper.Height > 0 && !string.IsNullOrWhiteSpace(paper.PaperName))
                            names.Add(paper.PaperName);
                    }
                }
            }
            catch { }

            return names;
        }
    }
}
