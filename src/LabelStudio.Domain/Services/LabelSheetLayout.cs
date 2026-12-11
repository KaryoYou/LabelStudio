using System;

namespace LabelStudio.Domain.Services
{
    public sealed class LabelSheetFit
    {
        public LabelSheetFit(int columns, int rows)
        {
            Columns = Math.Max(1, columns);
            Rows = Math.Max(1, rows);
        }

        public int Columns { get; }

        public int Rows { get; }

        public int Capacity => Columns * Rows;
    }

    public static class LabelSheetLayout
    {
        public static LabelSheetFit Fit(
            int printableWidth,
            int printableHeight,
            int labelWidth,
            int labelHeight)
        {
            int safeLabelWidth = Math.Max(1, labelWidth);
            int safeLabelHeight = Math.Max(1, labelHeight);
            int columns = Math.Max(1, printableWidth / safeLabelWidth);
            int rows = Math.Max(1, printableHeight / safeLabelHeight);
            return new LabelSheetFit(columns, rows);
        }
    }
}
