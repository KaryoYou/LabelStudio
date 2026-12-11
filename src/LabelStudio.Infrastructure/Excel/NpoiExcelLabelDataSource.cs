using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using LabelStudio.Application.Abstractions;
using LabelStudio.Application.Models;

namespace LabelStudio.Infrastructure.Excel
{
    public sealed class NpoiExcelLabelDataSource : IExcelLabelDataSource
    {
        public LabelData Load(string filePath, int sheetIndex = 0)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("Excel 路径不能为空。", nameof(filePath));
            if (!File.Exists(filePath)) throw new FileNotFoundException("找不到 Excel 文件。", filePath);

            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                IWorkbook workbook = CreateWorkbook(stream, filePath);
                try
                {
                    if (workbook.NumberOfSheets == 0) return LabelData.Empty;

                    ISheet sheet = workbook.GetSheetAt(Math.Max(0, Math.Min(sheetIndex, workbook.NumberOfSheets - 1)));
                    if (sheet == null) return LabelData.Empty;

                    var formatter = new DataFormatter(CultureInfo.CurrentCulture);
                    IFormulaEvaluator evaluator = null;
                    try { evaluator = workbook.GetCreationHelper().CreateFormulaEvaluator(); }
                    catch { }

                    IRow headerRow = sheet.GetRow(sheet.FirstRowNum);
                    if (headerRow == null) return LabelData.Empty;

                    var headers = new List<string>();
                    var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    int lastCell = Math.Max((int)headerRow.LastCellNum, 0);
                    for (int column = 0; column < lastCell; column++)
                    {
                        string header = SafeText(headerRow.GetCell(column), formatter, evaluator);
                        if (string.IsNullOrWhiteSpace(header)) header = "列" + (column + 1);
                        header = MakeUnique(header.Trim(), used);
                        headers.Add(header);
                    }

                    var rows = new List<IReadOnlyDictionary<string, string>>();
                    for (int rowIndex = sheet.FirstRowNum + 1; rowIndex <= sheet.LastRowNum; rowIndex++)
                    {
                        IRow row = sheet.GetRow(rowIndex);
                        if (row == null) continue;

                        var values = new Dictionary<string, string>(headers.Count, StringComparer.OrdinalIgnoreCase);
                        bool hasValue = false;
                        for (int column = 0; column < headers.Count; column++)
                        {
                            string value = SafeText(row.GetCell(column), formatter, evaluator);
                            if (!string.IsNullOrWhiteSpace(value)) hasValue = true;
                            values[headers[column]] = value;
                        }

                        if (hasValue) rows.Add(values);
                    }

                    return new LabelData(headers, rows);
                }
                finally
                {
                    SafeDispose(workbook);
                }
            }
        }

        public IReadOnlyList<string> GetSheetNames(string filePath)
        {
            if (!File.Exists(filePath)) return Array.Empty<string>();
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                IWorkbook workbook = CreateWorkbook(stream, filePath);
                try
                {
                    var names = new List<string>();
                    for (int i = 0; i < workbook.NumberOfSheets; i++)
                        names.Add(workbook.GetSheetName(i));
                    return names;
                }
                finally
                {
                    SafeDispose(workbook);
                }
            }
        }

        private static void SafeDispose(IWorkbook workbook)
        {
            if (workbook == null) return;
            try { workbook.Dispose(); }
            catch (NotImplementedException) { }
            catch (Exception) { }
        }

        private static IWorkbook CreateWorkbook(Stream stream, string filePath)
        {
            string extension = Path.GetExtension(filePath) ?? string.Empty;
            if (extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ||
                extension.Equals(".xlsm", StringComparison.OrdinalIgnoreCase))
            {
                return new XSSFWorkbook(stream);
            }
            return new HSSFWorkbook(stream);
        }

        private static string MakeUnique(string header, HashSet<string> used)
        {
            if (used.Add(header)) return header;
            int suffix = 2;
            while (!used.Add(header + "_" + suffix)) suffix++;
            return header + "_" + suffix;
        }

        private static string SafeText(ICell cell, DataFormatter formatter, IFormulaEvaluator evaluator)
        {
            if (cell == null) return string.Empty;
            try
            {
                string text = evaluator != null
                    ? formatter.FormatCellValue(cell, evaluator)
                    : formatter.FormatCellValue(cell);
                return text != null ? text.Trim() : string.Empty;
            }
            catch
            {
                try
                {
                    if (cell.CellType == CellType.Formula)
                    {
                        switch (cell.CachedFormulaResultType)
                        {
                            case CellType.String:
                                return cell.StringCellValue != null ? cell.StringCellValue.Trim() : string.Empty;
                            case CellType.Numeric:
                                double value = cell.NumericCellValue;
                                return Math.Abs(value - Math.Floor(value)) < double.Epsilon && Math.Abs(value) < 1e15
                                    ? ((long)value).ToString(CultureInfo.InvariantCulture)
                                    : value.ToString(CultureInfo.InvariantCulture);
                            case CellType.Boolean:
                                return cell.BooleanCellValue ? "TRUE" : "FALSE";
                        }
                    }
                }
                catch { }
                return string.Empty;
            }
        }
    }
}
