using FTP_Client.Enums;
using FTP_Client.Services;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;

namespace FTP_Client.ViewModels
{
    public class LocalFilePanelViewModel : FilePanelViewModel
    {
        private readonly ILocalFileService _localFileService;
        private readonly IDialogService _dialogService;

        public LocalFilePanelViewModel(ILocalFileService localFileService, ILoggerService logger, IDialogService dialogService)
               : base(logger)
        {
            _localFileService = localFileService;
            _dialogService = dialogService;

            RenameCommand = new RelayCommand(_ => RenameLocalItem(), _ => SelectedFileItem != null);
            DeleteCommand = new RelayCommand(_ => DeleteLocalItem(), _ => SelectedFileItem != null);
            CreateDirectoryCommand = new RelayCommand(_ => CreateLocalDirectory(), _ => CurrentPath != HomePath);
            RefreshCommand = new RelayCommand(_ => RefreshAsync());

            CurrentPath = HomePath;
            LoadInitialDrives();
        }

        public override string HomePath => "Мой компьютер";
        public override string Title => "Локальный диск";
        public override PanelType PanelType => PanelType.Local;

        public override ICommand RenameCommand { get; }
        public override ICommand CreateDirectoryCommand { get; }
        public override ICommand DeleteCommand { get; }
        public override ICommand RefreshCommand { get; }

        public override async Task LoadDirectoryAsync(string path)
        {
            try
            {
                if (path == HomePath)
                {
                    var drives = _localFileService.GetDrives();
                    LoadItems(drives, HomePath);
                }
                else
                {
                    var items = _localFileService.GetDirectoryListing(path);
                    LoadItems(items, path);
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка загрузки папки {path}: {ex.Message}", LogLevel.Error);
            }
        }

        private void LoadInitialDrives()
        {
            try
            {
                var drives = _localFileService.GetDrives();
                LoadItems(drives, HomePath);
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка загрузки дисков: {ex.Message}", LogLevel.Error);
            }
        }

        public override Task RefreshAsync()
        {
            if (CurrentPath == HomePath)
            {
                LoadInitialDrives();
                return Task.CompletedTask;
            }

            try
            {
                var items = _localFileService.GetDirectoryListing(CurrentPath);
                LoadItems(items, CurrentPath);
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка обновления локальной панели: {ex.Message}", LogLevel.Error);
            }

            return Task.CompletedTask;
        }

        private void CreateLocalDirectory()
        {
            string newFolderName = _dialogService.ShowNewItemDialog("Создать папку", "Новая папка");

            if (string.IsNullOrWhiteSpace(newFolderName))
                return;

            var newPath = Path.Combine(CurrentPath, newFolderName);

            try
            {
                _localFileService.CreateDirectory(newPath);

                Logger.Log($"Папка '{newFolderName}' создана.", LogLevel.Success);

                _ = RefreshAsync();
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка создания: {ex.Message}", LogLevel.Error);
            }
        }

        private void RenameLocalItem()
        {
            if (SelectedFileItem == null)
                return;

            string newName = _dialogService.ShowNewItemDialog("Переименовать", "", SelectedFileItem.FileName);

            if (string.IsNullOrWhiteSpace(newName) || newName == SelectedFileItem.FileName)
                return;

            if (!SelectedFileItem.IsDirectory && !Path.HasExtension(newName))
                newName += Path.GetExtension(SelectedFileItem.FileName);

            var oldPath = Path.Combine(CurrentPath, SelectedFileItem.FileName);
            var newPath = Path.Combine(CurrentPath, newName);

            try
            {
                _localFileService.RenameItem(oldPath, newPath);

                Logger.Log($"'{SelectedFileItem.FileName}' переименован.", LogLevel.Success);

                _ = RefreshAsync();
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка: {ex.Message}", LogLevel.Error);
            }
        }

        private void DeleteLocalItem()
        {
            if (SelectedFileItem == null)
                return;

            var path = Path.Combine(CurrentPath, SelectedFileItem.FileName);

            if (_dialogService.ShowConfirmation("Подтверждение", $"Удалить '{SelectedFileItem.FileName}'?"))
            {
                try
                {
                    _localFileService.DeleteItem(path);

                    Logger.Log($"'{SelectedFileItem.FileName}' удален.", LogLevel.Success);

                    _ = RefreshAsync();
                }
                catch (Exception ex)
                {
                    Logger.Log($"Ошибка: {ex.Message}", LogLevel.Error);
                }
            }
        }
    }
}