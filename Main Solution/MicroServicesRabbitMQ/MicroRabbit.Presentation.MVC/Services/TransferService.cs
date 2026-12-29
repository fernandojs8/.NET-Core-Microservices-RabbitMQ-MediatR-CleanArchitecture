using MicroRabbit.Presentation.MVC.Models;
using MicroRabbit.Presentation.MVC.Models.DTO;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace MicroRabbit.Presentation.MVC.Services
{
    public class TransferService : ITransferService
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly IHttpClientFactory _httpClientFactory;

        public TransferService(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public async Task<IReadOnlyList<AccountDto>> GetAccounts()
        {
            var client = _httpClientFactory.CreateClient("banking");
            var accounts = await client.GetFromJsonAsync<List<AccountDto>>("/api/Banking", JsonOptions);
            return accounts ?? new List<AccountDto>();
        }

        public async Task<IReadOnlyList<TransferLogDto>> GetTransferLogs()
        {
            var client = _httpClientFactory.CreateClient("transfer");
            var logs = await client.GetFromJsonAsync<List<TransferLogDto>>("/api/Transfer", JsonOptions);
            return logs ?? new List<TransferLogDto>();
        }

        public async Task Transfer(TransferDTO transferDTO)
        {
            var client = _httpClientFactory.CreateClient("banking");
            using var response = await client.PostAsJsonAsync("/api/Banking", transferDTO);
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            var problem = await TryReadProblemTitle(response);
            throw new InvalidOperationException(problem ?? $"Transfer failed with status {(int)response.StatusCode}.");
        }

        private static async Task<string> TryReadProblemTitle(HttpResponseMessage response)
        {
            try
            {
                using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                if (document.RootElement.TryGetProperty("title", out var title))
                {
                    return title.GetString();
                }
            }
            catch (JsonException)
            {
            }

            return null;
        }
    }
}
