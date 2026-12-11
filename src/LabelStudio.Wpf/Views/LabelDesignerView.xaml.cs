using System.Windows;
using System.Windows.Controls;
using LabelStudio.Presentation.ViewModels;

namespace LabelStudio.Presentation.Views
{
    public partial class LabelDesignerView : UserControl
    {
        public LabelDesignerView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            DataContextChanged += OnDataContextChanged;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            AttachCanvas();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            AttachCanvas();
        }

        private void AttachCanvas()
        {
            var viewModel = DataContext as LabelDesignerViewModel;
            if (viewModel != null) viewModel.CanvasHost = Surface;
        }
    }
}
