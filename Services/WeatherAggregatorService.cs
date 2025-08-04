using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using WeatherAggregator.Models;

namespace WeatherAggregator.Services
{
    public class WeatherAggregatorService
    {
        private readonly IEnumerable<IWeatherProvider> _providers;
        private readonly IMemoryCache _cache;
        private readonly ILogger<WeatherAggregatorService> _logger;
        private readonly TimeSpan _cacheExpiration;

        public WeatherAggregatorService(
            IEnumerable<IWeatherProvider> providers, 
            IMemoryCache cache, 
            ILogger<WeatherAggregatorService> logger,
            IConfiguration config)
        {
            _providers = providers;
            _cache = cache;
            _logger = logger;
            _cacheExpiration = TimeSpan.FromMinutes(
                config.GetValue<int>("Caching:DefaultExpirationMinutes", 10));
        }

        public async Task<WeatherResponse> GetAggregatedWeatherAsync(string location)
        {
            var cacheKey = $"weather_{location.ToLowerInvariant()}";
            
            // Try to get from cache first
            if (_cache.TryGetValue(cacheKey, out WeatherResponse cachedResponse))
            {
                _logger.LogInformation("Returning cached weather data for {Location}", location);
                return cachedResponse;
            }

            _logger.LogInformation("Fetching fresh weather data for {Location} from {ProviderCount} providers", 
                location, _providers.Count());

            var tasks = _providers.Select(p => GetWeatherWithTimeoutAsync(p, location));
            var results = await Task.WhenAll(tasks);

            var successfulResults = results.Where(r => r != null).Cast<WeatherData>().ToList();
            var errors = results.Where(r => r == null).Select((_, index) => 
                new WeatherError 
                { 
                    Message = "Provider failed to return data", 
                    Provider = _providers.ElementAt(index).ProviderName,
                    Timestamp = DateTime.UtcNow 
                }).ToList();

            var response = new WeatherResponse
            {
                Location = location,
                RequestedAt = DateTime.UtcNow,
                Data = successfulResults,
                TotalProviders = _providers.Count(),
                SuccessfulProviders = successfulResults.Count,
                AggregatedData = successfulResults.Any() ? CalculateAggregatedData(successfulResults) : null
            };

            // Cache the response
            _cache.Set(cacheKey, response, _cacheExpiration);
            
            _logger.LogInformation("Successfully aggregated weather data for {Location}: {SuccessCount}/{TotalCount} providers", 
                location, successfulResults.Count, _providers.Count());

            return response;
        }

        private async Task<WeatherData?> GetWeatherWithTimeoutAsync(IWeatherProvider provider, string location)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                return await provider.GetWeatherAsync(location).WaitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Timeout getting weather data from {Provider} for {Location}", 
                    provider.ProviderName, location);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting weather data from {Provider} for {Location}", 
                    provider.ProviderName, location);
                return null;
            }
        }

        private WeatherData CalculateAggregatedData(List<WeatherData> data)
        {
            if (!data.Any()) return null!;

            return new WeatherData
            {
                Timestamp = DateTime.UtcNow,
                Location = data.First().Location,
                TemperatureCelsius = data.Average(d => d.TemperatureCelsius),
                HumidityPercent = (int)data.Average(d => d.HumidityPercent),
                WindSpeedKph = data.Average(d => d.WindSpeedKph),
                Conditions = GetMostCommonCondition(data),
                Source = "Aggregated",
                PressureHpa = data.Where(d => d.PressureHpa.HasValue).Any() ? 
                    data.Where(d => d.PressureHpa.HasValue).Average(d => d.PressureHpa!.Value) : null,
                VisibilityKm = data.Where(d => d.VisibilityKm.HasValue).Any() ? 
                    data.Where(d => d.VisibilityKm.HasValue).Average(d => d.VisibilityKm!.Value) : null,
                FeelsLikeCelsius = data.Where(d => d.FeelsLikeCelsius.HasValue).Any() ? 
                    data.Where(d => d.FeelsLikeCelsius.HasValue).Average(d => d.FeelsLikeCelsius!.Value) : null,
                CloudCoverPercent = data.Where(d => d.CloudCoverPercent.HasValue).Any() ? 
                    (int)data.Where(d => d.CloudCoverPercent.HasValue).Average(d => d.CloudCoverPercent!.Value) : null,
                UvIndex = data.Where(d => d.UvIndex.HasValue).Any() ? 
                    data.Where(d => d.UvIndex.HasValue).Average(d => d.UvIndex!.Value) : null
            };
        }

        private string GetMostCommonCondition(List<WeatherData> data)
        {
            var conditions = data.Select(d => d.Conditions.ToLowerInvariant())
                                .Where(c => !string.IsNullOrEmpty(c))
                                .ToList();

            if (!conditions.Any()) return "Unknown";

            return conditions.GroupBy(c => c)
                           .OrderByDescending(g => g.Count())
                           .First()
                           .Key;
        }

        public async Task<List<string>> GetAvailableProvidersAsync()
        {
            var availableProviders = new List<string>();
            
            foreach (var provider in _providers)
            {
                if (await provider.IsAvailableAsync())
                {
                    availableProviders.Add(provider.ProviderName);
                }
            }

            return availableProviders;
        }

        public void ClearCache(string? location = null)
        {
            if (string.IsNullOrEmpty(location))
            {
                // IMemoryCache doesn't have a Clear method, so we'll just log this
                // In a real implementation, you might want to use a different caching strategy
                _logger.LogInformation("Cache clear requested for all locations (not implemented for IMemoryCache)");
            }
            else
            {
                var cacheKey = $"weather_{location.ToLowerInvariant()}";
                _cache.Remove(cacheKey);
                _logger.LogInformation("Cleared weather cache for {Location}", location);
            }
        }
    }
} 