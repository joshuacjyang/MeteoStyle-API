namespace prjMeteoStyle.DTOs.Weather
{
    public class WeatherDayDto
    {
        public string Date { get; set; } = "";

        public int High { get; set; }
        public int Low { get; set; }
        public int RainChance { get; set; }
        public string Condition { get; set; } = "";


    }
}
