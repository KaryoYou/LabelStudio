using System.ComponentModel;
using System.Windows.Input;
using LabelStudio.Presentation.Common;
using LabelStudio.Presentation.Navigation;
using LabelStudio.Presentation.Services;

namespace LabelStudio.Presentation.ViewModels
{
    public sealed class HomeViewModel : PageViewModel
    {
        private readonly INavigationService _navigation;
        private readonly LabelWorkspace _workspace;

        public HomeViewModel(INavigationService navigation, LabelWorkspace workspace)
        {
            _navigation = navigation;
            _workspace = workspace;
            OpenDesignerCommand = new RelayCommand(() => _navigation.Navigate(MenuCatalog.Designer));
            OpenPrinterCommand = new RelayCommand(() => _navigation.Navigate(MenuCatalog.Printer));
            _workspace.PropertyChanged += WorkspaceOnPropertyChanged;
        }

        public override string Title => "首页";
        public override string Subtitle => "从模板到数据，再到打印，三步完成标签生产";

        public ICommand OpenDesignerCommand { get; }
        public ICommand OpenPrinterCommand { get; }

        public string TemplateName => _workspace.Template == null ? "尚未创建模板" : _workspace.Template.Name;
        public string TemplateSize => _workspace.Template == null
            ? "-"
            : string.Format("{0:0.##} × {1:0.##} mm", _workspace.Template.WidthMm, _workspace.Template.HeightMm);
        public string ElementSummary => _workspace.Template == null ? "0 个元素" : _workspace.Template.Elements.Count + " 个元素";
        public string DataSummary => _workspace.HasData ? _workspace.DataSummary : "未加载 Excel 数据";
        public string TemplatePath => string.IsNullOrWhiteSpace(_workspace.TemplatePath) ? "内置示例模板" : _workspace.TemplatePath;

        public override void OnActivated()
        {
            RaiseAll();
        }

        private void WorkspaceOnPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            RaiseAll();
        }

        private void RaiseAll()
        {
            RaisePropertyChanged(nameof(TemplateName));
            RaisePropertyChanged(nameof(TemplateSize));
            RaisePropertyChanged(nameof(ElementSummary));
            RaisePropertyChanged(nameof(DataSummary));
            RaisePropertyChanged(nameof(TemplatePath));
        }
    }
}
