using LabelStudio.Presentation.Common;

namespace LabelStudio.Presentation.ViewModels
{
    public abstract class PageViewModel : ObservableObject
    {
        public abstract string Title { get; }
        public abstract string Subtitle { get; }

        public virtual void OnActivated()
        {
        }
    }
}
