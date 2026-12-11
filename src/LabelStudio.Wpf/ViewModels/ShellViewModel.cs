using System.Collections.Generic;
using System.Linq;
using LabelStudio.Presentation.Common;
using LabelStudio.Presentation.Navigation;

namespace LabelStudio.Presentation.ViewModels
{
    public sealed class ShellViewModel : ObservableObject
    {
        private readonly NavigationService _navigation;

        public ShellViewModel(NavigationService navigation)
        {
            _navigation = navigation;
            MenuGroups = BuildMenu();
            _navigation.PropertyChanged += (sender, args) =>
            {
                if (args.PropertyName == nameof(NavigationService.CurrentRoute))
                    UpdateActiveState();
            };
            UpdateActiveState();
        }

        public NavigationService Navigation => _navigation;
        public IReadOnlyList<NavigationGroupViewModel> MenuGroups { get; }
        public string FrameworkText => ProjectInfo.Framework;
        public string ArchitectureText => ProjectInfo.Architecture;
        public string RepositoryText => ProjectInfo.Repository;
        public string AuthorText => ProjectInfo.Author;
        public string VersionText => ProjectInfo.Version;

        public void Navigate(string route) => _navigation.Navigate(route);

        private IReadOnlyList<NavigationGroupViewModel> BuildMenu()
        {
            return MenuCatalog.Routes
                .GroupBy(route => route.Group)
                .Select(group => new NavigationGroupViewModel(
                    group.Key,
                    group.Select(route => new NavigationItemViewModel(
                        route.Key,
                        route.Title,
                        route.Glyph,
                        new RelayCommand(() => Navigate(route.Key)))).ToList()))
                .ToList();
        }

        private void UpdateActiveState()
        {
            foreach (NavigationItemViewModel item in MenuGroups.SelectMany(group => group.Items))
                item.IsActive = string.Equals(item.Key, _navigation.CurrentRoute, System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
