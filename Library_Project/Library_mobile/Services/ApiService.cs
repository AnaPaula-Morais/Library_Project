using System;
using System.Collections.Generic;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Library_mobile.Models;

namespace Library_mobile.Services
{
    public class ApiService
    {
        private readonly HttpClient _httpClient;

        private const string TokenKey = "jwt_token";
        private const string ReaderIdKey = "reader_id";

        public ApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
            
            _httpClient.BaseAddress = new Uri("http://localhost:44385/");
        }

        public async Task<bool> LoginAsync(string email, string password)
        {
            var request = new LoginRequest
            {
                Email = email.Trim(),
                Password = password
            };

            
            var response = await _httpClient.PostAsJsonAsync("api/auth/login", request);
            if (!response.IsSuccessStatusCode)
                return false;

            var loginResult = await response.Content.ReadFromJsonAsync<LoginResponse>();
            if (string.IsNullOrWhiteSpace(loginResult?.Token))
                return false;

            await SecureStorage.Default.SetAsync(TokenKey, loginResult.Token);

            if (loginResult.ReaderId.HasValue && loginResult.ReaderId.Value > 0)
            {
                await SecureStorage.Default.SetAsync(ReaderIdKey, loginResult.ReaderId.Value.ToString());
            }

            return true;
        }

        public async Task SaveReaderIdAsync(int readerId)
        {
            await SecureStorage.Default.SetAsync(ReaderIdKey, readerId.ToString());
        }

        public async Task<int?> GetSavedReaderIdAsync()
        {
            var raw = await SecureStorage.Default.GetAsync(ReaderIdKey);
            return int.TryParse(raw, out var id) ? id : null;
        }

        public async Task<List<Reading>> GetReadingsAsync(int readerId)
        {
            var token = await SecureStorage.Default.GetAsync(TokenKey);
            if (string.IsNullOrWhiteSpace(token))
                throw new UnauthorizedAccessException("Token em falta. Faz login novamente.");

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var url = $"api/readings/{readerId}";
            var readings = await _httpClient.GetFromJsonAsync<List<Reading>>(url);

            return readings ?? new List<Reading>();
        }

        public void Logout()
        {
            SecureStorage.Default.Remove(TokenKey);
            SecureStorage.Default.Remove(ReaderIdKey);
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }
    }
}
