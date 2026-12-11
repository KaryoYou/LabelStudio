using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using LabelStudio.Presentation.ViewModels;

namespace LabelStudio.Presentation.Controls
{
    public partial class PropertyPanel : UserControl
    {
        public PropertyPanel()
        {
            InitializeComponent();
        }

        private LabelDesignerViewModel ViewModel => DataContext as LabelDesignerViewModel;

        private void OnPrintPrinterComboLoaded(object sender, RoutedEventArgs e)
        {
            var combo = sender as ComboBox;
            if (combo == null) return;
            combo.Dispatcher.BeginInvoke(new Action(() =>
            {
                var viewModel = ViewModel;
                if (viewModel != null && combo.Items.Count > 0)
                    combo.SelectedValue = viewModel.SelectedPrinter;
            }), DispatcherPriority.Loaded);
        }

        private void OnPrintPaperComboLoaded(object sender, RoutedEventArgs e)
        {
            var combo = sender as ComboBox;
            if (combo == null) return;
            combo.Dispatcher.BeginInvoke(new Action(() =>
            {
                var viewModel = ViewModel;
                if (viewModel != null && combo.Items.Count > 0)
                    combo.SelectedItem = viewModel.SelectedPaperSize;
            }), DispatcherPriority.Loaded);
        }

        private void OnPrintPrinterSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var combo = sender as ComboBox;
            var viewModel = ViewModel;
            if (combo == null || viewModel == null || combo.SelectedValue == null) return;
            viewModel.SelectedPrinter = combo.SelectedValue.ToString();
        }

        private void OnPrintPaperSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var combo = sender as ComboBox;
            var viewModel = ViewModel;
            if (combo == null || viewModel == null || combo.SelectedItem == null) return;
            viewModel.SelectedPaperSize = combo.SelectedItem.ToString();
        }
    }
}
