using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Input;
using Library_mobile.Models;
using Library_mobile.Services;
using Library_mobile.Views;

namespace Library_mobile.ViewModels
{
    public class HistoryViewModel : INotifyPropertyChanged
    {
        private readonly ApiService _apiService;
        private bool _isBusy;
        private string _errorMessage = string.Empty;
        private string _readerIdInput = string.Empty;

        public HistoryViewModel(ApiService apiService)
        {
            _apiService = apiService;
            Readings = new ObservableCollection<Reading>();
            LoadReadingsCommand = new Command(async () => await LoadReadingsAsync());
            LogoutCommand = new Command(async () => await LogoutAsync());
        }

        public ObservableCollection<Reading> Readings { get; }

        public string ReaderIdInput
        {
            get => _readerIdInput;
            set { _readerIdInput = value; OnPropertyChanged(); }
        }

        public string ErrorMessage
        {
            get => _errorMessage;
            set { _errorMessage = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasError)); }
        }

        public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); }
        }

        public ICommand LoadReadingsCommand { get; }
        public ICommand LogoutCommand { get; }

        public async Task InitializeAsync()
        {
            var savedId = await _apiService.GetSavedReaderIdAsync();
            if (savedId.HasValue)
            {
                ReaderIdInput = savedId.Value.ToString();
                await LoadReadingsAsync();
            }
        }

        public async Task LoadReadingsAsync()
        {
            if (IsBusy) return;
            ErrorMessage = string.Empty;

            if (!int.TryParse(ReaderIdInput, out var readerId) || readerId <= 0)
            {
                ErrorMessage = "Indica um Reader ID válido.";
                return;
            }

            try
            {
                IsBusy = true;
                await _apiService.SaveReaderIdAsync(readerId);

                var list = await _apiService.GetReadingsAsync(readerId);
                Readings.Clear();
                foreach (var item in list)
                    Readings.Add(item);
            }
            catch (UnauthorizedAccessException)
            {
                await Shell.Current.GoToAsync($"//{nameof(LoginPage)}");
            }
            catch (HttpRequestException ex)
            {
                ErrorMessage = $"Falha ao obter histórico ({ex.StatusCode}): {ex.Message}";
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Erro: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task LogoutAsync()
        {
            _apiService.Logout();
            await Shell.Current.GoToAsync($"//{nameof(LoginPage)}");
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
