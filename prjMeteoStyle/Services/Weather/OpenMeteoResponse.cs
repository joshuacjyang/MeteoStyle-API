using System.Text.Json.Serialization;

namespace prjMeteoStyle.Services.Weather
{
    // 最外層：{ "current": {...}, "daily": {...} }
    public class OpenMeteoResponse
    {
        [JsonPropertyName("current")]
        public OpenMeteoCurrent? Current { get; set; }

        [JsonPropertyName("daily")]
        public OpenMeteoDaily? Daily { get; set; }
    }

    // "current": { "time": "...", "temperature_2m": 17.6, ... }
    public class OpenMeteoCurrent
    {
        [JsonPropertyName("time")]
        public string Time { get; set; } = "";

        [JsonPropertyName("temperature_2m")]
        public double Temperature { get; set; }

        [JsonPropertyName("relative_humidity_2m")]
        public double Humidity { get; set; }

        [JsonPropertyName("apparent_temperature")]
        public double Apparent { get; set; }

        [JsonPropertyName("weather_code")]
        public int WeatherCode { get; set; }

        [JsonPropertyName("is_day")]
        public int IsDay { get; set; }
    }

    // "daily": 換你寫
    public class OpenMeteoDaily
    {
        [JsonPropertyName("time")]
        public List<string> Time { get; set; } = [];
        [JsonPropertyName("temperature_2m_max")]
        public List<double> MaxTemperature { get; set; } = [];
        [JsonPropertyName("temperature_2m_min")]
        public List<double> MinTemperature { get; set; } = [];
        [JsonPropertyName("precipitation_probability_max")]
        public List<int?> RainChance { get; set; } = [];
        [JsonPropertyName("weather_code")]
        public List<int> WeatherCode { get; set; } = [];



    }
}