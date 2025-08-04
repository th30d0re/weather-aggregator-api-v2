using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using WeatherAggregator.Models;

namespace WeatherAggregator.Services
{
    public class OpenWeatherMapClient : IWeatherProvider
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<OpenWeatherMapClient> _logger;
        private readonly string _apiKey;
        private readonly string _baseUrl;

        public string ProviderName => "OpenWeatherMap";

        public OpenWeatherMapClient(HttpClient httpClient, IConfiguration config, ILogger<OpenWeatherMapClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiKey = config["WeatherProviders:OpenWeatherMap:ApiKey"] ?? throw new ArgumentNullException("OpenWeatherMap API key not configured");
            _baseUrl = config["WeatherProviders:OpenWeatherMap:BaseUrl"] ?? "https://api.openweathermap.org/data/2.5";
        }

        public async Task<WeatherData?> GetWeatherAsync(string location)
        {
            try
            {
                var url = $"{_baseUrl}/weather?q={Uri.EscapeDataString(location)}&appid={_apiKey}&units=metric";
                var response = await _httpClient.GetAsync(url);
                
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("OpenWeatherMap API returned status code {StatusCode} for location {Location}", 
                        response.StatusCode, location);
                    return null;
                }

                var json = await response.Content.ReadAsStringAsync();
                var data = JsonConvert.DeserializeObject<dynamic>(json);

                if (data == null)
                {
                    _logger.LogError("Failed to deserialize OpenWeatherMap response for location {Location}", location);
                    return null;
                }

                return new WeatherData
                {
                    Timestamp = DateTime.UtcNow,
                    Location = location,
                    TemperatureCelsius = data.main.temp ?? 0,
                    HumidityPercent = data.main.humidity ?? 0,
                    WindSpeedKph = (data.wind.speed ?? 0) * 3.6, // Convert m/s to km/h
                    Conditions = data.weather[0].description ?? "Unknown",
                    Source = ProviderName,
                    PressureHpa = data.main.pressure,
                    VisibilityKm = data.visibility != null ? (double)data.visibility / 1000 : null,
                    FeelsLikeCelsius = data.main.feels_like,
                    CloudCoverPercent = data.clouds.all,
                    UvIndex = null // OpenWeatherMap doesn't provide UV index in basic plan
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching weather data from OpenWeatherMap for location {Location}", location);
                return null;
            }
        }

        public async Task<bool> IsAvailableAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/weather?q=London&appid={_apiKey}&units=metric");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
} 