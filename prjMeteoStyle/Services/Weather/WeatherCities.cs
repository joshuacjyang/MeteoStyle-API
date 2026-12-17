namespace prjMeteoStyle.Services.Weather
{
    // 一個縣市：代碼、中文名、緯度、經度
    public record WeatherCity(string Code, string Name, double Lat, double Lon);

    public static class WeatherCities
    {
        public const string DefaultCode = "taipei";

        public static readonly List<WeatherCity> All = new()
        {
            new("taipei",    "臺北", 25.04, 121.56),
            new("newtaipei", "新北", 25.01, 121.46),
            new("keelung",   "基隆", 25.13, 121.74),
            new("taoyuan",   "桃園", 24.99, 121.31),
            new("hsinchu",   "新竹", 24.80, 120.97),
            new("taichung",  "臺中", 24.15, 120.67),
            new("changhua",  "彰化", 24.08, 120.54),
            new("chiayi",    "嘉義", 23.48, 120.45),
            new("tainan",    "臺南", 22.99, 120.21),
            new("kaohsiung", "高雄", 22.63, 120.30),
            new("pingtung",  "屏東", 22.68, 120.49),
            new("yilan",     "宜蘭", 24.76, 121.75),
            new("hualien",   "花蓮", 23.99, 121.60),
            new("taitung",   "臺東", 22.76, 121.14),
        };
    }
}