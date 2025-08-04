using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using WeatherAggregator.Models;

namespace WeatherAggregator.Services
{
    public class AccuWeatherClient : IWeatherProvider
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<AccuWeatherClient> _logger;
        private readonly string _apiKey;
        private readonly string _baseUrl;

        public string ProviderName => "AccuWeather";

        public AccuWeatherClient(HttpClient httpClient, IConfiguration config, ILogger<AccuWeatherClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiKey = config["WeatherProviders:AccuWeather:ApiKey"] ?? throw new ArgumentNullException("AccuWeather API key not configured");
            _baseUrl = config["WeatherProviders:AccuWeather:BaseUrl"] ?? "http://dataservice.accuweather.com";
        }

        public async Task<WeatherData?> GetWeatherAsync(string location)
        {
            try
            {
                // First, get the location key
                var locationUrl = $"{_baseUrl}/locations/v1/cities/search?apikey={_apiKey}&q={Uri.EscapeDataString(location)}";
                var locationResponse = await _httpClient.GetAsync(locationUrl);
                
                if (!locationResponse.IsSuccessStatusCode)
                {
                    _logger.LogWarning("AccuWeather location API returned status code {StatusCode} for location {Location}", 
                        locationResponse.StatusCode, location);
                    return null;
                }

                var locationJson = await locationResponse.Content.ReadAsStringAsync();
                var locations = JsonConvert.DeserializeObject<dynamic[]>(locationJson);

                if (locations == null || locations.Length == 0)
                {
                    _logger.LogWarning("No location found in AccuWeather for {Location}", location);
                    return null;
                }

                var locationKey = locations[0].Key;
                
                // Then get the current conditions
                var weatherUrl = $"{_baseUrl}/currentconditions/v1/{locationKey}?apikey={_apiKey}&details=true";
                var weatherResponse = await _httpClient.GetAsync(weatherUrl);
                
                if (!weatherResponse.IsSuccessStatusCode)
                {
                    _logger.LogWarning("AccuWeather conditions API returned status code {StatusCode} for location {Location}", 
                        weatherResponse.StatusCode, location);
                    return null;
                }

                var weatherJson = await weatherResponse.Content.ReadAsStringAsync();
                var weatherData = JsonConvert.DeserializeObject<dynamic[]>(weatherJson);

                if (weatherData == null || weatherData.Length == 0)
                {
                    _logger.LogWarning("No weather data found in AccuWeather for location {Location}", location);
                    return null;
                }

                var current = weatherData[0];

                return new WeatherData
                {
                    Timestamp = DateTime.UtcNow,
                    Location = location,
                    TemperatureCelsius = current.Temperature.Metric.Value ?? 0,
                    HumidityPercent = current.RelativeHumidity ?? 0,
                    WindSpeedKph = current.Wind.Speed.Metric.Value ?? 0,
                    Conditions = current.WeatherText ?? "Unknown",
                    Source = ProviderName,
                    PressureHpa = current.Pressure.Metric.Value,
                    VisibilityKm = current.Visibility.Metric.Value,
                    FeelsLikeCelsius = current.ApparentTemperature.Metric.Value,
                    CloudCoverPercent = current.CloudCover,
                    UvIndex = null // AccuWeather doesn't provide UV index in basic response
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching weather data from AccuWeather for location {Location}", location);
                return null;
            }
        }

        public async Task<bool> IsAvailableAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_baseUrl}/locations/v1/cities/search?apikey={_apiKey}&q=London");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
} 