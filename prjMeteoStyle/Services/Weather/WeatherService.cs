using Microsoft.Extensions.Caching.Memory;
using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Weather;

namespace prjMeteoStyle.Services.Weather
{
    public class WeatherService : IWeatherService
    {
        private readonly HttpClient _http;
        private readonly IMemoryCache _cache;

        public WeatherService(HttpClient http, IMemoryCache cache)
        {
            _http = http;
            _cache = cache;
        }


        public async Task<ServiceResponse<WeatherDto>> GetWeatherAsync(string? cityCode)
        {

            if (string.IsNullOrWhiteSpace(cityCode))
            {
                cityCode = WeatherCities.DefaultCode;
            }
            var city = WeatherCities.All.FirstOrDefault(c => c.Code == cityCode);
            if (city == null)
            {
                return new ServiceResponse<WeatherDto>
                {
                    Result = ServiceResult.NotFound,
                    Message = "城市不存在"
                };
            }
            var cacheKey = $"weather:{city.Code}";
            // 查便利貼：有沒有叫 "weather:tainan" 的紙條？有的話放進 cached
            if (_cache.TryGetValue(cacheKey, out WeatherDto? cached))
            {
                return new ServiceResponse<WeatherDto>
                {
                    Result = ServiceResult.Success,
                    Data = cached
                };
            }



            var url = $"https://api.open-meteo.com/v1/forecast?latitude={city.Lat}&longitude={city.Lon}&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,is_day&daily=temperature_2m_max,temperature_2m_min,precipitation_probability_max,weather_code&timezone=Asia/Taipei&forecast_days=7";
            OpenMeteoResponse? data;   // 先宣告，還沒有值
            try
            {
                data = await _http.GetFromJsonAsync<OpenMeteoResponse>(url);   // 這裡不寫 var
            }
            catch
            {
                return new ServiceResponse<WeatherDto>
                {
                    Result = ServiceResult.ServiceUnavailable,
                    Message = "天氣服務暫時無法使用"
                };
            }
            if (data == null || data.Current == null || data.Daily == null)
            {
                return new ServiceResponse<WeatherDto>
                {
                    Result = ServiceResult.ServiceUnavailable,
                    Message = "天氣服務暫時無法使用"
                };
            }

            var dto = new WeatherDto
            {
                City = city.Name,
                CityCode = city.Code,
                Temperature = ToInt(data.Current.Temperature),
                Humidity = ToInt(data.Current.Humidity),
                Apparent = ToInt(data.Current.Apparent),
                Condition = ConditionOf(data.Current.WeatherCode),
                IsDay = (data.Current.IsDay == 1),
                ObservedAt = $"{data.Current.Time}:00+08:00",
                FetchedAt = DateTime.UtcNow,
                Source = "open-meteo",
                Stale = false,

            };
            for (int i = 0; i < data.Daily.Time.Count; i++)
            {
                dto.Forecast.Add(new WeatherDayDto
                {
                    Date = data.Daily.Time[i],
                    Condition = ConditionOf(data.Daily.WeatherCode[i]),
                    High = ToInt(data.Daily.MaxTemperature[i]),
                    Low = ToInt(data.Daily.MinTemperature[i]),
                    RainChance = data.Daily.RainChance[i] ?? 0
                });
            }

            // 貼便利貼：把 dto 貼上去，30 分鐘後自動撕掉
            _cache.Set(cacheKey,dto,TimeSpan.FromMinutes(30));

            return new ServiceResponse<WeatherDto>
            {
                Result = ServiceResult.Success,
                Data = dto
            };

        }
        // 17.6 → 18；16.5 → 17（跟前端一樣，.5 往上進位）
        private static int ToInt(double value)
        {
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
        private static string ConditionOf(int code)
        {
            if (code <= 1) { return "clear"; }
            else if (code <= 3 || code == 45 || code == 48)
            { return "cloudy"; }
            else { return "rain"; }
        }
    }
}
