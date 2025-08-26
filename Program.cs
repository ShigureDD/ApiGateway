
using ApiGateway.Infrastructure.Swagger;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;
using Microsoft.IdentityModel.Logging;
using Microsoft.OpenApi.Models;
using Scalar.AspNetCore;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;
using System.Threading.RateLimiting;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container
//builder.Services.AddReverseProxy()
//    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddRequestTimeouts(
//options =>
//{
//    options.DefaultPolicy = new RequestTimeoutPolicy
//    {
//        Timeout = TimeSpan.FromSeconds(5)
//    };
//}
);

builder.Services.AddCors(options =>
{
    options.AddPolicy(name: "MyPolicy",
                      policy =>
                      {
                          policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
                      });
});

// Add services to the container.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"))
        .EnableTokenAcquisitionToCallDownstreamApi()
            .AddMicrosoftGraph(builder.Configuration.GetSection("MicrosoftGraph")) // Fixed typo here
            .AddInMemoryTokenCaches();

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
})
    .AddCookie()
    .AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
    {
        options.Authority = builder.Configuration["oidc:Authority"];
        options.ClientId = builder.Configuration["oidc:ClientId"];
        options.ClientSecret = builder.Configuration["oidc:ClientSecret"];
    });

builder.Services.AddControllers().AddNewtonsoftJson();
builder.Services.AddProblemDetails();
//builder.Services.AddEndpointsApiExplorer(); //https://stackoverflow.com/questions/71932980/what-is-addendpointsapiexplorer-in-asp-net-core-6

builder.Services.AddApiVersioning(options =>
{   // Core API Versioning services with support for Minimal APIs
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new HeaderApiVersionReader("api-version");
}).AddMvc()             // API version-aware extensions for MVC Core with controllers (not full MVC)
  .AddApiExplorer(options =>
  {
      // add the versioned api explorer, which also adds IApiVersionDescriptionProvider service
      // note: the specified format code will format the version as "'v'major[.minor][-status]"
      options.GroupNameFormat = "'v'VVV";

      // note: this option is only necessary when versioning by url segment. the SubstitutionFormat
      // can also be used to control the format of the API version in route templates
      options.SubstituteApiVersionInUrl = true;
  });    // API version-aware API Explorer extensions

//builder.Services.AddOpenApi();
builder.Services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();
builder.Services.AddSwaggerGen(s =>
{
    //s.SwaggerDoc("v1", new OpenApiInfo
    //{
    //    Version = "v1",
    //    Title = "Minimal API",
    //    Description = "Minimal API Swagger Surface"
    //});

    s.OperationFilter<SwaggerDefaultValues>();

    s.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme (Example: 'Bearer 12345abcdef')",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    s.AddSecurityRequirement(new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "Bearer"
                                }
                            },
                            Array.Empty<string>()
                        }
                    });
});

builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.User.Identity?.Name ?? httpContext.Request.Headers.Host.ToString(),
            factory: partition => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,
                PermitLimit = 10,
                QueueLimit = 0,
                Window = TimeSpan.FromMinutes(1)
            }));
});


var app = builder.Build();

//var weather = app.NewVersionedApi("weather");

//app.UseIpRateLimiting();
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    // Enable middleware to serve generated Swagger as a JSON endpoint.
    app.UseSwagger(options =>
    {
        options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi2_0;
        //options.SerializeAsV2 = true;
    });

    // Enable middleware to serve swagger-ui (HTML, JS, CSS, etc.),
    // specifying the Swagger JSON endpoint.
    app.UseSwaggerUI(c =>
    {
        //IIS or reverse proxy
        //string swaggerJsonBasePath = string.IsNullOrWhiteSpace(c.RoutePrefix) ? "." : "..";
        //c.SwaggerEndpoint($"{swaggerJsonBasePath}/swagger/v2/swagger.json", "My API");

        //c.SwaggerEndpoint("v1/swagger.json", "My API");

        var descriptions = app.DescribeApiVersions();

        // build a swagger endpoint for each discovered API version
        foreach (var description in descriptions)
        {
            var url = $"/swagger/{description.GroupName}/swagger.json";
            var name = description.GroupName.ToUpperInvariant();
            c.SwaggerEndpoint(url, name);
        }

    });


    IdentityModelEventSource.ShowPII = true;
    IdentityModelEventSource.LogCompleteSecurityArtifact = true;
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();
app.UseCors("MyPolicy");
app.UseRateLimiter();

app.UseRequestTimeouts();

//app.UseAuthentication();

//app.UseAuthorization();



app.Use(async (context, next) =>
{
    context.Request.Headers.TryAdd("X-Correlation-ID", Guid.NewGuid().ToString());
    await next();
});

//app.MapReverseProxy();

//app.MapScalarApiReference();
//app.MapControllers();
app.UseEndpoints(endpoints =>
{
    _ = endpoints.MapControllers().RequireCors("MyPolicy");
});

// Example of a simple endpoint with request timeout, should start without debugging for test
app.MapGet("/time-out", [RequestTimeout(1000)] async (HttpContext context) =>
{
    try
    {
        await Task.Delay(TimeSpan.FromSeconds(10), context.RequestAborted);
    }
    catch (TaskCanceledException)
    {
        return Results.Content("Timeout!", "text/plain");
    }

    return Results.Content("No timeout.", "text/plain");
});
//.WithRequestTimeout(TimeSpan.FromSeconds(1));

app.Run();
