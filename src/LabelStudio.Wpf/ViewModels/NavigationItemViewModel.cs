using System.Windows.Input;
using LabelStudio.Presentation.Common;

namespace LabelStudio.Presentation.ViewModels
{
    public sealed class NavigationItemViewModel : ObservableObject
    {
        private bool _isActive;

        public NavigationItemViewModel(string key, string title, string glyph, ICommand command)
        {
            Key = key;
            Title = title;
            Glyph = glyph;
            Command = command;
        }

        public string Key { get; }
        public string Title { get; }
        public string Glyph { get; }
        public ICommand Command { get; }

        public bool IsActive
        {
            get => _isActive;
            set => SetProperty(ref _isActive, value);
        }
    }

    public sealed class NavigationGroupViewModel
    {
        public NavigationGroupViewModel(string title, System.Collections.Generic.IReadOnlyList<NavigationItemViewModel> items)
        {
            Title = title;
            Items = items;
        }

        public string Title { get; }
        public System.Collections.Generic.IReadOnlyList<NavigationItemViewModel> Items { get; }
    }
}
