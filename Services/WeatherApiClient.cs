using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using WeatherAggregator.Models;

namespace WeatherAggregator.Services
{
    public class WeatherApiClient : IWeatherProvider
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<WeatherApiClient> _logger;
        private readonly string _apiKey;
        private readonly string _baseUrl;

        public string ProviderName => "WeatherAPI";

        public WeatherApiClient(HttpClient httpClient, IConfiguration config, ILogger<WeatherApiClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiKey = config["WeatherProviders:WeatherAPI:ApiKey"] ?? throw new ArgumentNullException("WeatherAPI key not configured");
            _baseUrl = config["WeatherProviders:WeatherAPI:BaseUrl"] ?? "http://api.weatherapi.com/v1";
        }

        public async Task<WeatherData?> GetWeatherAsync(string location)
        {
            try
            {
                var url = $"{_baseUrl}/current.json?key={_apiKey}&q={Uri.EscapeDataString(location)}&aqi=no";
                var response = await _httpClient.GetAsync(url);
                
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("WeatherAPI returned status code {StatusCode} for location {Location}", 
                        response.StatusCode, location);
                    return null;
                }

                var json = await response.Content.ReadAsStringAsync();
                var data = JsonConvert.DeserializeObject<dynamic>(json);

                if (data == null)
                {
                    _logger.LogError("Failed to deserialize WeatherAPI response for location {Location}", location);
                    return null;
                }

                return new WeatherData
                {
                    Timestamp = DateTime.UtcNow,
                    Location = location,
                    TemperatureCelsius = data.current.temp_c ?? 0,
                    HumidityPercent = data.current.humidity ?? 0,
                    WindSpeedKph = data.current.wind_kph ?? 0,
                    Conditions = data.current.condition.text ?? "Unknown",
                    Source = ProviderName,
                    PressureHpa = data.current.pressure_mb,
                    VisibilityKm = data.current.vis_km,
                    FeelsLikeCelsius = data.current.feelslike_c,
                    CloudCoverPercent = data.current.cloud,
                    UvIndex = data.current.uv
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching weather data from WeatherAPI for location {Location}", location);
                return null;
            }
        }

        public async Task<bool> IsAvailableAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/current.json?key={_apiKey}&q=London&aqi=no");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
} 