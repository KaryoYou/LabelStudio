using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using LabelStudio.Presentation.ViewModels;

namespace LabelStudio.Presentation.Views
{
    public partial class LabelPrintView : UserControl
    {
        private LabelPrintViewModel _viewModel;
        private bool _syncingSelection;

        public LabelPrintView()
        {
            InitializeComponent();
            Loaded += (sender, args) => Dispatcher.BeginInvoke(new System.Action(SyncSelections), DispatcherPriority.Loaded);
            DataContextChanged += OnDataContextChanged;
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_viewModel != null) _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel = e.NewValue as LabelPrintViewModel;
            if (_viewModel != null) _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            SyncSelections();
        }

        private void OnViewModelPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_viewModel == null) return;
            if (e.PropertyName == nameof(LabelPrintViewModel.SelectedPrinter))
                SetPrinterSelection();
            else if (e.PropertyName == nameof(LabelPrintViewModel.SelectedPaperSize))
                SetPaperSelection();
        }

        private void OnPrinterSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncingSelection || _viewModel == null || PrinterCombo.SelectedValue == null) return;
            _syncingSelection = true;
            try { _viewModel.SelectedPrinter = PrinterCombo.SelectedValue.ToString(); }
            finally { _syncingSelection = false; }
        }

        private void OnPaperSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncingSelection || _viewModel == null || PaperSizeCombo.SelectedItem == null) return;
            _syncingSelection = true;
            try { _viewModel.SelectedPaperSize = PaperSizeCombo.SelectedItem.ToString(); }
            finally { _syncingSelection = false; }
        }

        private void SyncSelections()
        {
            if (_viewModel == null) return;
            SetPrinterSelection();
            SetPaperSelection();
        }

        private void SetPrinterSelection()
        {
            if (_viewModel == null || PrinterCombo.Items.Count == 0) return;
            _syncingSelection = true;
            try { PrinterCombo.SelectedValue = _viewModel.SelectedPrinter; }
            finally { _syncingSelection = false; }
        }

        private void SetPaperSelection()
        {
            if (_viewModel == null || PaperSizeCombo.Items.Count == 0) return;
            _syncingSelection = true;
            try { PaperSizeCombo.SelectedItem = _viewModel.SelectedPaperSize; }
            finally { _syncingSelection = false; }
        }
    }
}
