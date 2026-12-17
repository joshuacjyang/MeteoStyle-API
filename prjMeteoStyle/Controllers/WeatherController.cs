using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.Common;
using prjMeteoStyle.Services.Weather;

namespace prjMeteoStyle.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class WeatherController : ControllerBase
    {
        private readonly IWeatherService _weather;
        public WeatherController(IWeatherService weather)
        {
            _weather = weather;
        }
        [HttpGet]

        public async Task<IActionResult> GetWeather(string? city )
        {
            var response = await _weather.GetWeatherAsync(city);
            if (response.Result == ServiceResult.NotFound) return Problem(detail: response.Message, statusCode: 404);
            if (response.Result == ServiceResult.ServiceUnavailable) return Problem(detail: response.Message, statusCode: 503);
            return Ok(response.Data);

        }
    }
}
