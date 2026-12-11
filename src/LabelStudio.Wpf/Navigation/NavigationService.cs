using System;
using System.Collections.Generic;
using System.ComponentModel;
using LabelStudio.Presentation.ViewModels;

namespace LabelStudio.Presentation.Navigation
{
    public sealed class NavigationService : INavigationService, INotifyPropertyChanged
    {
        private readonly Dictionary<string, Func<PageViewModel>> _factories =
            new Dictionary<string, Func<PageViewModel>>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, PageViewModel> _pages =
            new Dictionary<string, PageViewModel>(StringComparer.OrdinalIgnoreCase);

        private PageViewModel _currentPage;
        private string _currentRoute;

        public event PropertyChangedEventHandler PropertyChanged;

        public PageViewModel CurrentPage
        {
            get => _currentPage;
            private set
            {
                if (ReferenceEquals(_currentPage, value)) return;
                _currentPage = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentPage)));
            }
        }

        public string CurrentRoute
        {
            get => _currentRoute;
            private set
            {
                if (_currentRoute == value) return;
                _currentRoute = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentRoute)));
            }
        }

        public void Register(string route, Func<PageViewModel> factory)
        {
            if (string.IsNullOrWhiteSpace(route)) throw new ArgumentException("路由键不能为空。", nameof(route));
            _factories[route] = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public void Navigate(string route)
        {
            if (string.IsNullOrWhiteSpace(route)) return;

            PageViewModel page;
            if (!_pages.TryGetValue(route, out page))
            {
                Func<PageViewModel> factory;
                if (!_factories.TryGetValue(route, out factory)) return;
                page = factory();
                if (page == null) return;
                _pages[route] = page;
            }

            CurrentRoute = route;
            CurrentPage = page;
            page.OnActivated();
        }
    }
}
