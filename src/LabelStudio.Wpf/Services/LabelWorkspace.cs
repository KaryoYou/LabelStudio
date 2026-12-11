using LabelStudio.Application.Models;
using LabelStudio.Domain.Models;
using LabelStudio.Presentation.Common;

namespace LabelStudio.Presentation.Services
{
    public sealed class LabelWorkspace : ObservableObject
    {
        private LabelTemplate _template;
        private string _templatePath;
        private LabelData _data = LabelData.Empty;
        private string _dataPath;

        public LabelTemplate Template
        {
            get => _template;
            set
            {
                if (!SetProperty(ref _template, value)) return;
                RaisePropertyChanged(nameof(HasTemplate));
                RaisePropertyChanged(nameof(TemplateSummary));
            }
        }

        public string TemplatePath
        {
            get => _templatePath;
            set => SetProperty(ref _templatePath, value);
        }

        public LabelData Data
        {
            get => _data;
            set
            {
                if (!SetProperty(ref _data, value ?? LabelData.Empty)) return;
                RaisePropertyChanged(nameof(HasData));
                RaisePropertyChanged(nameof(DataSummary));
            }
        }

        public string DataPath
        {
            get => _dataPath;
            set => SetProperty(ref _dataPath, value);
        }

        public bool HasTemplate => _template != null;
        public bool HasData => _data != null && !_data.IsEmpty;

        public string TemplateSummary => _template == null
            ? "未选择模板"
            : string.Format("{0} · {1:0.##}×{2:0.##} mm", _template.Name, _template.WidthMm, _template.HeightMm);

        public string DataSummary => _data == null || _data.IsEmpty
            ? "未加载数据"
            : string.Format("{0} 条数据 · {1} 个字段", _data.Count, _data.Columns.Count);
    }
}
