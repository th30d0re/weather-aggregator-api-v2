using WeatherAggregator.Models;

namespace WeatherAggregator.Services
{
    public interface IWeatherProvider
    {
        string ProviderName { get; }
        Task<WeatherData?> GetWeatherAsync(string location);
        Task<bool> IsAvailableAsync();
    }
} 