using prjMeteoStyle.Common;
using prjMeteoStyle.DTOs.Weather;

namespace prjMeteoStyle.Services.Weather
{
    public interface IWeatherService
    {
        Task<ServiceResponse<WeatherDto>> GetWeatherAsync(string? cityCode);
    }
}
