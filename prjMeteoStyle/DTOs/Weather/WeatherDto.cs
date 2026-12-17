namespace prjMeteoStyle.DTOs.Weather
{
    public class WeatherDto
    {
        public string City { get; set; } = "";
        public string CityCode { get; set; } = "";

        public int Temperature { get; set; }
        public int Humidity { get; set; }
        public int Apparent { get; set; }
        public string Condition { get; set; } = "";
        public string ObservedAt { get; set; } = "";

        public bool IsDay { get; set; }
        public DateTime FetchedAt { get; set; }

        public string Source { get; set; } = "";

        public bool Stale { get; set; }

        public List<WeatherDayDto> Forecast { get; set; } = new List<WeatherDayDto>();






    }
}
