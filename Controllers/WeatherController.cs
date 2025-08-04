using Microsoft.AspNetCore.Mvc;
using WeatherAggregator.Models;
using WeatherAggregator.Services;

namespace WeatherAggregator.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WeatherController : ControllerBase
    {
        private readonly WeatherAggregatorService _service;
        private readonly ILogger<WeatherController> _logger;

        public WeatherController(WeatherAggregatorService service, ILogger<WeatherController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>
        /// Get aggregated weather data for a specific location
        /// </summary>
        /// <param name="location">The location to get weather for (e.g., "London", "New York")</param>
        /// <returns>Aggregated weather data from multiple providers</returns>
        [HttpGet("{location}")]
        [ProducesResponseType(typeof(WeatherResponse), 200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetWeather(string location)
        {
            if (string.IsNullOrWhiteSpace(location))
            {
                return BadRequest("Location parameter is required");
            }

            try
            {
                var data = await _service.GetAggregatedWeatherAsync(location);
                
                if (!data.Data.Any())
                {
                    return NotFound($"No weather data available for location: {location}");
                }

                return Ok(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting weather data for location {Location}", location);
                return StatusCode(500, "An error occurred while fetching weather data");
            }
        }

        /// <summary>
        /// Get weather data from a specific provider
        /// </summary>
        /// <param name="location">The location to get weather for</param>
        /// <param name="provider">The specific provider name</param>
        /// <returns>Weather data from the specified provider</returns>
        [HttpGet("{location}/provider/{provider}")]
        [ProducesResponseType(typeof(WeatherData), 200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetWeatherFromProvider(string location, string provider)
        {
            if (string.IsNullOrWhiteSpace(location) || string.IsNullOrWhiteSpace(provider))
            {
                return BadRequest("Location and provider parameters are required");
            }

            try
            {
                var data = await _service.GetAggregatedWeatherAsync(location);
                var providerData = data.Data.FirstOrDefault(d => 
                    string.Equals(d.Source, provider, StringComparison.OrdinalIgnoreCase));

                if (providerData == null)
                {
                    return NotFound($"No data available from provider '{provider}' for location '{location}'");
                }

                return Ok(providerData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting weather data from provider {Provider} for location {Location}", 
                    provider, location);
                return StatusCode(500, "An error occurred while fetching weather data");
            }
        }

        /// <summary>
        /// Get list of available weather providers
        /// </summary>
        /// <returns>List of available provider names</returns>
        [HttpGet("providers")]
        [ProducesResponseType(typeof(List<string>), 200)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetAvailableProviders()
        {
            try
            {
                var providers = await _service.GetAvailableProvidersAsync();
                return Ok(providers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting available providers");
                return StatusCode(500, "An error occurred while fetching available providers");
            }
        }

        /// <summary>
        /// Clear the weather cache for a specific location or all locations
        /// </summary>
        /// <param name="location">Optional location to clear cache for. If not provided, clears all cache.</param>
        /// <returns>Success message</returns>
        [HttpDelete("cache")]
        [ProducesResponseType(200)]
        [ProducesResponseType(500)]
        public IActionResult ClearCache([FromQuery] string? location = null)
        {
            try
            {
                _service.ClearCache(location);
                var message = string.IsNullOrEmpty(location) 
                    ? "All weather cache cleared successfully" 
                    : $"Weather cache cleared for location: {location}";
                
                return Ok(new { message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing cache for location {Location}", location);
                return StatusCode(500, "An error occurred while clearing cache");
            }
        }

        /// <summary>
        /// Health check endpoint
        /// </summary>
        /// <returns>Service health status</returns>
        [HttpGet("health")]
        [ProducesResponseType(200)]
        public IActionResult Health()
        {
            return Ok(new 
            { 
                status = "healthy", 
                timestamp = DateTime.UtcNow,
                service = "Weather Aggregator API"
            });
        }
    }
} 