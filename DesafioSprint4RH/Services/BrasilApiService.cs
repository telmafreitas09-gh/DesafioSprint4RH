using System.Text.Json;

namespace Sprint4RH.Services
{
    public class EnderecoBrasilApiDto
    {
        public string Cep { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Street { get; set; } = string.Empty;
    }

    public class FeriadoBrasilApiDto
    {
        public string Date { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
    }

    public class BrasilApiService
    {
        private readonly HttpClient _httpClient;

        public BrasilApiService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<EnderecoBrasilApiDto?> ConsultarCepAsync(string cep)
        {
            var cepLimpo = new string(cep.Where(char.IsDigit).ToArray());
            if (cepLimpo.Length != 8) return null;

            try
            {
                var response = await _httpClient.GetAsync($"https://brasilapi.com.br/api/cep/v1/{cepLimpo}");
                if (!response.IsSuccessStatusCode) return null;

                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<EnderecoBrasilApiDto>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch
            {
                return null;
            }
        }

        public async Task<List<FeriadoBrasilApiDto>> ObterFeriadosNacionaisAsync(int ano)
        {
            try
            {
                var response = await _httpClient.GetAsync($"https://brasilapi.com.br/api/feriados/v1/{ano}");
                if (!response.IsSuccessStatusCode) return new List<FeriadoBrasilApiDto>();

                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<List<FeriadoBrasilApiDto>>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }) ?? new List<FeriadoBrasilApiDto>();
            }
            catch
            {
                return new List<FeriadoBrasilApiDto>();
            }
        }
    }
}