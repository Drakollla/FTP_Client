using FTP_Client.Enums;
using FTP_Client.Models;
using FTP_Client.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace FTP_Client.ViewModels
{
    public abstract class FilePanelViewModel : ObservableObject
    {
        protected readonly ILoggerService Logger;

        public event Action<string> NavigateRequested;

        protected FilePanelViewModel(ILoggerService logger)
        {
            Logger = logger;

            GoBackCommand = new RelayCommand(_ => GoBack(), _ => CanGoBack());
            GoForwardCommand = new RelayCommand(_ => GoForward(), _ => CanGoForward());
            GoHomeCommand = new RelayCommand(_ => NavigateHome());
            ItemDoubleClickCommand = new RelayCommand(_ => NavigateToSelected(), _ => CanNavigateToSelected());
        }

        #region Properties

        private FileItem _selectedFileItem;
        private string _currentPath;

        public ObservableCollection<FileItem> FilesAndFolders { get; } = new();
        public Stack<string> BackStack { get; } = new();
        public Stack<string> ForwardStack { get; } = new();

        public FileItem SelectedFileItem
        {
            get => _selectedFileItem;
            set => SetProperty(ref _selectedFileItem, value);
        }

        public string CurrentPath
        {
            get => _currentPath;
            set => SetProperty(ref _currentPath, value);
        }

        #endregion

        #region Abstract Members
        public abstract PanelType PanelType { get; }
        public abstract string Title { get; }
        public abstract string HomePath { get; }

        public abstract Task RefreshAsync();
        public abstract Task LoadDirectoryAsync(string path);
        #endregion

        #region Navigation Logic

        private void GoBack()
        {
            if (BackStack.Count > 0)
            {
                ForwardStack.Push(CurrentPath);
                var path = BackStack.Pop();
                NotifyNavigation(path);
            }
        }

        private void GoForward()
        {
            if (ForwardStack.Count > 0)
            {
                BackStack.Push(CurrentPath);
                var path = ForwardStack.Pop();
                NotifyNavigation(path);
            }
        }

        private void NavigateHome()
        {
            if (CurrentPath == HomePath) return;

            BackStack.Push(CurrentPath);
            ForwardStack.Clear();
            NotifyNavigation(HomePath);
        }

        private void NavigateToSelected()
        {
            if (SelectedFileItem != null && SelectedFileItem.IsDirectory)
            {
                BackStack.Push(CurrentPath);
                ForwardStack.Clear();

                var newPath = CombinePath(CurrentPath, SelectedFileItem.FileName);
                NotifyNavigation(newPath);
            }
        }

        private void NotifyNavigation(string path)
        {
            NavigateRequested?.Invoke(path);
            
            UpdateNavButtons();
        }

        private void UpdateNavButtons()
        {
            (GoBackCommand as RelayCommand)?.RaiseCanExecuteChanged();
            (GoForwardCommand as RelayCommand)?.RaiseCanExecuteChanged();
        }

        protected virtual string CombinePath(string baseDir, string subDir)
        {
            return Path.Combine(baseDir, subDir);
        }

        #endregion

        #region Helpers

        public void LoadItems(IEnumerable<FileItem> items, string newPath)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                FilesAndFolders.Clear();
                if (items != null)
                {
                    foreach (var item in items)
                    {
                        FilesAndFolders.Add(item);
                    }
                }
            });

            CurrentPath = newPath;
            UpdateNavButtons();
        }

        private bool CanGoBack() => BackStack.Count > 0;
        private bool CanGoForward() => ForwardStack.Count > 0;
        private bool CanNavigateToSelected() => SelectedFileItem != null && SelectedFileItem.IsDirectory;

        #endregion

        #region Command Properties
        public ICommand GoBackCommand { get; }
        public ICommand GoForwardCommand { get; }
        public ICommand GoHomeCommand { get; }
        public ICommand ItemDoubleClickCommand { get; }
        public abstract ICommand DeleteCommand { get; }
        public abstract ICommand RenameCommand { get; }
        public abstract ICommand CreateDirectoryCommand { get; }
        public abstract ICommand RefreshCommand { get; }
        #endregion
    }
}
