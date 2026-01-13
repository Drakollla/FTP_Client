using FTP_Client.Enums;
using FTP_Client.Helpers;
using FTP_Client.Services;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;

namespace FTP_Client.ViewModels
{
    public class ServerFilePanelViewModel : FilePanelViewModel
    {
        private readonly IFtpService _ftpService;
        private readonly IDialogService _dialogService;
        private readonly FtpConnectionSettings _connectionSettings;
        private bool _isConnected;

        public ServerFilePanelViewModel(
            IFtpService ftpService,
            ILoggerService logger,
            IDialogService dialogService,
            FtpConnectionSettings settings)
            : base(logger)
        {
            _ftpService = ftpService;
            _dialogService = dialogService;
            _connectionSettings = settings;

            RefreshCommand = new RelayCommand(async _ => await RefreshAsync(), _ => IsConnected);
            DeleteCommand = new RelayCommand(async _ => await DeleteServerItemAsync(), _ => IsConnected && SelectedFileItem != null);
            RenameCommand = new RelayCommand(async _ => await RenameServerItemAsync(), _ => IsConnected && SelectedFileItem != null);
            CreateDirectoryCommand = new RelayCommand(async _ => await CreateServerDirectoryAsync(), _ => IsConnected);

            CurrentPath = HomePath;
        }

        public override string Title => "FTP-Сервер";
        public override string HomePath => "/";

        public override PanelType PanelType => PanelType.Server;

        public bool IsConnected
        {
            get => _isConnected;
            set
            {
                if (SetProperty(ref _isConnected, value))
                {
                    (RefreshCommand as RelayCommand)?.RaiseCanExecuteChanged();
                    (DeleteCommand as RelayCommand)?.RaiseCanExecuteChanged();
                    (RenameCommand as RelayCommand)?.RaiseCanExecuteChanged();
                    (CreateDirectoryCommand as RelayCommand)?.RaiseCanExecuteChanged();
                }
            }
        }

        public override async Task LoadDirectoryAsync(string path)
        {
            if (!IsConnected && path != HomePath)
                return;

            try
            {
                var items = await _ftpService.GetDirectoryListingAsync(path, _connectionSettings);
                LoadItems(items, path);
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка FTP: {ex.Message}", LogLevel.Error);
                
                if (path == HomePath) 
                    IsConnected = false;
            }
        }

        public override ICommand RefreshCommand { get; }
        public override ICommand RenameCommand { get; }
        public override ICommand DeleteCommand { get; }
        public override ICommand CreateDirectoryCommand { get; }

        public override async Task RefreshAsync()
        {
            if (!IsConnected) return;

            try
            {
                var items = await _ftpService.GetDirectoryListingAsync(CurrentPath, _connectionSettings);
                LoadItems(items, CurrentPath);
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка обновления FTP: {ex.Message}", LogLevel.Error);
            }
        }

        protected override string CombinePath(string baseDir, string subDir)
        {
            var path = Path.Combine(baseDir, subDir).Replace('\\', '/');
            return path;
        }

        private async Task CreateServerDirectoryAsync()
        {
            string newFolderName = _dialogService.ShowNewItemDialog("Создать папку на сервере", "Новая папка");

            if (string.IsNullOrWhiteSpace(newFolderName))
                return;

            var newPath = Path.Combine(CurrentPath, newFolderName).Replace('\\', '/');

            try
            {
                await _ftpService.CreateDirectoryAsync(newPath, _connectionSettings);
                Logger.Log($"Папка '{newFolderName}' создана на сервере.", LogLevel.Success);
                await RefreshAsync();
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка создания папки: {ex.Message}", LogLevel.Error);
            }
        }

        private async Task RenameServerItemAsync()
        {
            if (SelectedFileItem == null)
                return;

            string newName = _dialogService.ShowNewItemDialog("Переименовать на сервере", "", SelectedFileItem.FileName);

            if (string.IsNullOrWhiteSpace(newName) || newName == SelectedFileItem.FileName)
                return;

            if (!SelectedFileItem.IsDirectory && !Path.HasExtension(newName))
                newName += Path.GetExtension(SelectedFileItem.FileName);

            var oldPath = Path.Combine(CurrentPath, SelectedFileItem.FileName).Replace('\\', '/');
            var newPath = Path.Combine(CurrentPath, newName).Replace('\\', '/');

            try
            {
                await _ftpService.RenameAsync(oldPath, newPath, _connectionSettings);

                Logger.Log($"'{SelectedFileItem.FileName}' переименован в '{newName}' на сервере.", LogLevel.Success);

                await RefreshAsync();
            }
            catch (Exception ex)
            {
                Logger.Log($"Ошибка переименования: {ex.Message}", LogLevel.Error);
            }
        }

        private async Task DeleteServerItemAsync()
        {
            if (SelectedFileItem == null)
                return;

            var path = Path.Combine(CurrentPath, SelectedFileItem.FileName).Replace('\\', '/');

            if (_dialogService.ShowConfirmation("Подтверждение", $"Удалить '{SelectedFileItem.FileName}' с сервера?"))
            {
                try
                {
                    if (SelectedFileItem.IsDirectory)
                        await _ftpService.DeleteDirectoryAsync(path, _connectionSettings);
                    else
                        await _ftpService.DeleteFileAsync(path, _connectionSettings);

                    Logger.Log($"'{SelectedFileItem.FileName}' удален с сервера.", LogLevel.Success);
                    await RefreshAsync();
                }
                catch (Exception ex)
                {
                    Logger.Log($"Ошибка удаления: {ex.Message}", LogLevel.Error);
                }
            }
        }
    }
}