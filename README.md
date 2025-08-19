# ApiGateway

This project is an Template of using ASP.NET Core API Gateway using YARP Reverse Proxy, JWT and OpenID authentication, rate limiting, and Swagger documentation.
In cloud environments, using Azure API Management or AWS API Gateway is recommended for production scenarios, but this project serves as a lightweight alternative for local development and testing.

## Features

- Reverse proxy with YARP
- JWT and OpenID Connect authentication
- Rate limiting
- CORS support
- Swagger/OpenAPI documentation

## Getting Started

1. **Requirements**
   - .NET 9 SDK

2. **Setup**
   - Clone the repository.
   - Restore NuGet packages:  
     `dotnet restore`
   - Update `appsettings.json` with your authentication and proxy configuration.

3. **Run**
   - Start the API Gateway:  
     `dotnet run`

4. **Swagger UI**
   - Access API docs at `https://localhost:<port>/swagger`

## Configuration

- Reverse proxy settings: `appsettings.json` under `ReverseProxy`
- Authentication: `AzureAd` and `oidc` sections in `appsettings.json`

## License

MIT
