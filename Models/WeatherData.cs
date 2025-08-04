using System.ComponentModel.DataAnnotations;

namespace WeatherAggregator.Models
{
    public class WeatherData
    {
        public DateTime Timestamp { get; set; }
        
        [Required]
        public string Location { get; set; } = string.Empty;
        
        public double TemperatureCelsius { get; set; }
        
        public int HumidityPercent { get; set; }
        
        public double WindSpeedKph { get; set; }
        
        public string Conditions { get; set; } = string.Empty;
        
        public string Source { get; set; } = string.Empty; // Which provider the data came from
        
        public double? PressureHpa { get; set; }
        
        public double? VisibilityKm { get; set; }
        
        public double? FeelsLikeCelsius { get; set; }
        
        public int? CloudCoverPercent { get; set; }
        
        public double? UvIndex { get; set; }
    }

    public class WeatherResponse
    {
        public string Location { get; set; } = string.Empty;
        public DateTime RequestedAt { get; set; }
        public List<WeatherData> Data { get; set; } = new();
        public int TotalProviders { get; set; }
        public int SuccessfulProviders { get; set; }
        public WeatherData? AggregatedData { get; set; }
    }

    public class WeatherError
    {
        public string Message { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
} 