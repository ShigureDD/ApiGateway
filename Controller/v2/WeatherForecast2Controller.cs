using Asp.Versioning;
//using Microsoft.Identity.Web.Resource;
//using Microsoft.Graph;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Graph;

namespace MinimalApi.Controllers.v2
{
    //[Authorize]
    [ApiController]
    [ApiVersion("2.0")]
    [Route("api/v{version:apiVersion}/[controller]")]
    [EnableCors("MyPolicy")]
    //[RequiredScope(RequiredScopesConfigurationKey = "AzureAd:Scopes")]
    public class WeatherForecast2Controller : ControllerBase
    {
        //private readonly GraphServiceClient _graphServiceClient;
        private static readonly string[] Summaries = new[]
        {
            "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
        };

        private readonly ILogger<WeatherForecast2Controller> _logger;

        public WeatherForecast2Controller(ILogger<WeatherForecast2Controller> logger, GraphServiceClient graphServiceClient)
        {
            _logger = logger;
            //_graphServiceClient = graphServiceClient;
        }

        [HttpGet(Name = "GetWeatherForecast2")]
        public async Task<IEnumerable<WeatherForecast>> Get()
        {
            //var user = await _graphServiceClient.Me.Request().GetAsync();
            return Enumerable.Range(1, 2).Select(index => new WeatherForecast
            {
                Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                TemperatureC = Random.Shared.Next(-20, 55),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray();
        }
    }


}
