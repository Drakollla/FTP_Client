using FTP_Client.Enums;
using FTP_Client.Helpers;
using FTP_Client.Models;
using FTP_Client.Services;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;

namespace FTP_Client.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        private readonly ILoggerService _logger = new LoggerService();
        private readonly ILocalFileService _localFileService = new LocalFileService();
        private readonly IFtpService _ftpService = new FtpService();
        private readonly IDialogService _dialogService = new DialogService();
        private readonly IFileEditorService _fileEditorService;

        public MainViewModel()
        {
            LocalPanel = new LocalFilePanelViewModel(_localFileService, _logger, _dialogService);
            ServerPanel = new ServerFilePanelViewModel(_ftpService, _logger, _dialogService, FtpConnectionSettings);

            _fileEditorService = new FileEditorService(_ftpService, _logger);

            LocalPanel.NavigateRequested += async (path) => await LocalPanel.LoadDirectoryAsync(path);
            ServerPanel.NavigateRequested += async (path) => await ServerPanel.LoadDirectoryAsync(path);

            ConnectCommand = new RelayCommand(async _ => await ConnectAsync(), _ => CanConnect());
            UploadCommand = new RelayCommand(async _ => await UploadAsync(), _ => CanUpload());
            DownloadCommand = new RelayCommand(async _ => await DownloadAsync(), _ => CanDownload());
            EditServerFileCommand = new RelayCommand(async _ => await EditServerFileAsync(), _ => CanEditServerFile());
        }

        #region Properties

        public LocalFilePanelViewModel LocalPanel { get; }
        public ServerFilePanelViewModel ServerPanel { get; }
        public FtpConnectionSettings FtpConnectionSettings { get; } = new();
        public ObservableCollection<LogMessage> LogMessages => _logger.Messages;

        private bool _isTransferInProgress;
        public bool IsTransferInProgress
        {
            get => _isTransferInProgress;
            set => SetProperty(ref _isTransferInProgress, value);
        }

        private double _currentProgress;
        public double CurrentProgress
        {
            get => _currentProgress;
            set => SetProperty(ref _currentProgress, value);
        }

        private string _statusText;
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        #endregion

        #region Commands

        public ICommand ConnectCommand { get; }
        public ICommand UploadCommand { get; }
        public ICommand DownloadCommand { get; }
        public ICommand EditServerFileCommand { get; }

        private async Task ConnectAsync()
        {
            ServerPanel.IsConnected = false;
            _logger.Log($"Подключение к {FtpConnectionSettings.Host}...", LogLevel.Info);

            try
            {
                await ServerPanel.LoadDirectoryAsync("/");
                ServerPanel.IsConnected = true;
                _logger.Log("Подключение успешно.", LogLevel.Success);
            }
            catch (Exception ex)
            {
                _logger.Log($"Ошибка подключения: {ex.Message}", LogLevel.Error);
            }
        }

        private async Task UploadAsync()
        {
            var selectedLocalItem = LocalPanel.SelectedFileItem;
            if (selectedLocalItem == null) return;

            IsTransferInProgress = true;
            StatusText = $"Загрузка: {selectedLocalItem.FileName}";

            try
            {
                var localPath = Path.Combine(LocalPanel.CurrentPath, selectedLocalItem.FileName);
                var remoteDir = ServerPanel.CurrentPath;
                var progress = new Progress<double>(p => CurrentProgress = p);

                if (selectedLocalItem.IsDirectory)
                    await _ftpService.UploadDirectoryAsync(localPath, remoteDir, FtpConnectionSettings, progress);
                else
                    await _ftpService.UploadFileAsync(localPath, Path.Combine(remoteDir, selectedLocalItem.FileName).Replace('\\', '/'), FtpConnectionSettings, progress);

                _logger.Log($"'{selectedLocalItem.FileName}' успешно загружен.", LogLevel.Success);
                await ServerPanel.RefreshAsync();
            }
            catch (Exception ex) 
            { 
                _logger.Log($"Ошибка загрузки: {ex.Message}", LogLevel.Error); 
            }
            finally 
            { 
                IsTransferInProgress = false; 
            }
        }

        private async Task DownloadAsync()
        {
            var selectedRemoteItem = ServerPanel.SelectedFileItem;
            
            if (selectedRemoteItem == null) 
                return;

            IsTransferInProgress = true;
            StatusText = $"Скачивание: {selectedRemoteItem.FileName}";

            try
            {
                var remotePath = Path.Combine(ServerPanel.CurrentPath, selectedRemoteItem.FileName).Replace('\\', '/');
                var localDir = LocalPanel.CurrentPath;
                var progress = new Progress<double>(p => CurrentProgress = p);

                if (selectedRemoteItem.IsDirectory)
                    await _ftpService.DownloadDirectoryAsync(remotePath, localDir, FtpConnectionSettings, progress);
                else
                    await _ftpService.DownloadFileAsync(remotePath, localDir, FtpConnectionSettings, progress);

                _logger.Log($"'{selectedRemoteItem.FileName}' успешно скачан.", LogLevel.Success);
                await LocalPanel.RefreshAsync();
            }
            catch (Exception ex) 
            { 
                _logger.Log($"Ошибка скачивания: {ex.Message}", LogLevel.Error);
            }
            finally 
            { 
                IsTransferInProgress = false; 
            }
        }

        private async Task EditServerFileAsync()
        {
            if (ServerPanel.SelectedFileItem == null) 
                return;

            await _fileEditorService.EditRemoteFileAsync(ServerPanel.SelectedFileItem, ServerPanel.CurrentPath, FtpConnectionSettings);
            await ServerPanel.RefreshAsync();
        }

        #endregion

        #region Predicates

        private bool CanConnect() => !string.IsNullOrEmpty(FtpConnectionSettings.Host) && !string.IsNullOrEmpty(FtpConnectionSettings.Username);
        private bool CanUpload() => LocalPanel.SelectedFileItem != null && ServerPanel.IsConnected && !IsTransferInProgress;
        private bool CanDownload() => ServerPanel.SelectedFileItem != null && ServerPanel.IsConnected && !IsTransferInProgress;
        private bool CanEditServerFile()
        {
            if (ServerPanel.SelectedFileItem == null || ServerPanel.SelectedFileItem.IsDirectory || !ServerPanel.IsConnected)
                return false;
           
            var ext = Path.GetExtension(ServerPanel.SelectedFileItem.FileName).ToLower();

            return ext == ".txt" || ext == ".json" || ext == ".xml" || ext == ".log";
        }

        #endregion
    }
}