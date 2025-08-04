# Weather Data Aggregator API

A high-performance ASP.NET Core Web API that aggregates weather data from multiple third-party providers, normalizes it into a consistent format, and provides a unified interface for weather information.

## Features

- **Multi-Provider Support**: Integrates with OpenWeatherMap, WeatherAPI, and AccuWeather
- **Data Normalization**: Converts provider-specific formats into a unified model
- **Intelligent Caching**: Reduces API calls with configurable in-memory caching
- **Resilience**: Implements retry policies and circuit breakers using Polly
- **Security**: API key authentication for all endpoints
- **Comprehensive Logging**: Detailed logging for monitoring and debugging
- **Swagger Documentation**: Interactive API documentation
- **Health Checks**: Built-in health monitoring endpoints

## Architecture

```
[Client] 
   |
   v
[ASP.NET Core Weather Aggregator API]
   |--- [Controller Layer] --> Handles HTTP requests
   |--- [Service Layer] --> Business logic for fetching & aggregating weather
   |--- [Integration Layer] --> API client wrappers for external providers
   |--- [Caching Layer] --> MemoryCache with configurable expiration
   |--- [Resilience Layer] --> Polly retry and circuit breaker policies
   |--- [Security Layer] --> API key middleware
```

## Prerequisites

- .NET 8.0 SDK
- API keys from weather providers:
  - [OpenWeatherMap](https://openweathermap.org/api)
  - [WeatherAPI](https://www.weatherapi.com/)
  - [AccuWeather](https://developer.accuweather.com/)

## Installation

1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd WeatherAggregator
   ```

2. **Configure API Keys**
   
   **⚠️ IMPORTANT: Never commit real API keys to version control!**
   
   For development, copy the template and add your real API keys:
   ```bash
   cp appsettings.Development.json.template appsettings.Development.json
   ```
   
   Then update `appsettings.Development.json` with your real API keys:
   ```json
   {
     "WeatherProviders": {
       "OpenWeatherMap": {
         "ApiKey": "your_actual_openweathermap_key"
       },
       "WeatherAPI": {
         "ApiKey": "your_actual_weatherapi_key"
       },
       "AccuWeather": {
         "ApiKey": "your_actual_accuweather_key"
       }
     },
     "ApiKey": "your_secure_api_key_here"
   }
   ```

   **For production environments:**
   - Use Azure Key Vault
   - Use environment variables
   - Use AWS Secrets Manager
   - Use HashiCorp Vault

3. **Run the application**
   ```bash
   dotnet run
   ```

4. **Access the API**
   - Swagger UI: `https://localhost:7001` (or `http://localhost:5001`)
   - Health Check: `https://localhost:7001/health`

## API Endpoints

### Authentication

All endpoints require an API key in the `X-Api-Key` header:
```
X-Api-Key: your_secure_api_key_here
```

### Get Aggregated Weather Data

```http
GET /api/weather/{location}
```

**Example:**
```bash
curl -H "X-Api-Key: your_api_key" \
     https://localhost:7001/api/weather/London
```

**Response:**
```json
{
  "location": "London",
  "requestedAt": "2024-01-15T10:30:00Z",
  "data": [
    {
      "timestamp": "2024-01-15T10:30:00Z",
      "location": "London",
      "temperatureCelsius": 15.5,
      "humidityPercent": 65,
      "windSpeedKph": 12.3,
      "conditions": "Partly cloudy",
      "source": "OpenWeatherMap",
      "pressureHpa": 1013.25,
      "visibilityKm": 10.0,
      "feelsLikeCelsius": 14.2,
      "cloudCoverPercent": 45,
      "uvIndex": null
    }
  ],
  "totalProviders": 3,
  "successfulProviders": 2,
  "aggregatedData": {
    "timestamp": "2024-01-15T10:30:00Z",
    "location": "London",
    "temperatureCelsius": 15.8,
    "humidityPercent": 67,
    "windSpeedKph": 11.9,
    "conditions": "Partly cloudy",
    "source": "Aggregated"
  }
}
```

### Get Weather from Specific Provider

```http
GET /api/weather/{location}/provider/{provider}
```

**Example:**
```bash
curl -H "X-Api-Key: your_api_key" \
     https://localhost:7001/api/weather/London/provider/OpenWeatherMap
```

### Get Available Providers

```http
GET /api/weather/providers
```

**Example:**
```bash
curl -H "X-Api-Key: your_api_key" \
     https://localhost:7001/api/weather/providers
```

**Response:**
```json
["OpenWeatherMap", "WeatherAPI", "AccuWeather"]
```

### Clear Cache

```http
DELETE /api/weather/cache?location={location}
```

**Examples:**
```bash
# Clear cache for specific location
curl -X DELETE -H "X-Api-Key: your_api_key" \
     https://localhost:7001/api/weather/cache?location=London

# Clear all cache
curl -X DELETE -H "X-Api-Key: your_api_key" \
     https://localhost:7001/api/weather/cache
```

### Health Check

```http
GET /health
```

**Example:**
```bash
curl https://localhost:7001/health
```

**Response:**
```json
{
  "status": "healthy",
  "timestamp": "2024-01-15T10:30:00Z",
  "service": "Weather Aggregator API"
}
```

## Configuration

### Weather Providers

Configure provider settings in `appsettings.json`:

```json
{
  "WeatherProviders": {
    "OpenWeatherMap": {
      "ApiKey": "your_api_key",
      "BaseUrl": "https://api.openweathermap.org/data/2.5"
    },
    "WeatherAPI": {
      "ApiKey": "your_api_key",
      "BaseUrl": "http://api.weatherapi.com/v1"
    },
    "AccuWeather": {
      "ApiKey": "your_api_key",
      "BaseUrl": "http://dataservice.accuweather.com"
    }
  }
}
```

### Caching

```json
{
  "Caching": {
    "DefaultExpirationMinutes": 10,
    "RedisConnectionString": "localhost:6379"
  }
}
```

### Security

```json
{
  "ApiKey": "your_secure_api_key_here"
}
```

## Resilience Features

### Retry Policy
- Exponential backoff with 3 retry attempts
- Handles transient HTTP errors (5xx, 408, 429)

### Circuit Breaker
- Opens after 5 consecutive failures
- Resets after 1 minute
- Prevents cascading failures

### Timeout Handling
- 10-second timeout per provider request
- Graceful degradation when providers are slow

## Data Normalization

The API normalizes data from different providers into a consistent format:

| Field | Unit | Description |
|-------|------|-------------|
| TemperatureCelsius | °C | Temperature in Celsius |
| HumidityPercent | % | Relative humidity |
| WindSpeedKph | km/h | Wind speed in kilometers per hour |
| PressureHpa | hPa | Atmospheric pressure |
| VisibilityKm | km | Visibility distance |
| CloudCoverPercent | % | Cloud coverage percentage |
| UvIndex | - | UV index (0-11+) |

## Error Handling

The API provides comprehensive error handling:

- **400 Bad Request**: Invalid parameters
- **401 Unauthorized**: Missing or invalid API key
- **404 Not Found**: Location not found or no data available
- **500 Internal Server Error**: Server-side errors

## Monitoring and Logging

The application includes structured logging for:

- API requests and responses
- Provider availability and failures
- Cache hits and misses
- Performance metrics
- Error details

## Deployment

### Local Development
```bash
dotnet run --environment Development
```

### Production
```bash
dotnet publish -c Release
dotnet WeatherAggregator.dll --environment Production
```

### Docker
```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["WeatherAggregator.csproj", "./"]
RUN dotnet restore "WeatherAggregator.csproj"
COPY . .
RUN dotnet build "WeatherAggregator.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "WeatherAggregator.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "WeatherAggregator.dll"]
```

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests
5. Submit a pull request

## License

This project is licensed under the MIT License - see the LICENSE file for details.

## Support

For support and questions:
- Create an issue in the repository
- Check the Swagger documentation at `/swagger`
- Review the application logs for detailed error information 