using System;
using System.Collections.Generic;
using System.Linq;

namespace LabelStudio.Application.Models
{
    public sealed class LabelData
    {
        public LabelData(IEnumerable<string> columns, IEnumerable<IReadOnlyDictionary<string, string>> rows)
        {
            Columns = (columns ?? Enumerable.Empty<string>()).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().ToList();
            Rows = (rows ?? Enumerable.Empty<IReadOnlyDictionary<string, string>>()).ToList();
        }

        public IReadOnlyList<string> Columns { get; }
        public IReadOnlyList<IReadOnlyDictionary<string, string>> Rows { get; }
        public int Count => Rows.Count;
        public bool IsEmpty => Rows.Count == 0;

        public IReadOnlyDictionary<string, string> FirstRow =>
            Rows.Count == 0 ? EmptyRow : Rows[0];

        public static readonly IReadOnlyDictionary<string, string> EmptyRow =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static readonly LabelData Empty = new LabelData(Array.Empty<string>(),
            Array.Empty<IReadOnlyDictionary<string, string>>());
    }
}
