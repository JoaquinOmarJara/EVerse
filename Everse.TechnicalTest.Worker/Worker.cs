using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Everse.TechnicalTest.Worker.Models;

namespace Everse.TechnicalTest.Worker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private string? _jwtToken = null; 

    // 1. We inject IHttpClientFactory and IConfiguration
    public Worker(ILogger<Worker> logger, 
                  IHttpClientFactory httpClientFactory, 
                  IConfiguration configuration)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // We change the delay to 30 seconds to avoid saturating the API
        var pollInterval = TimeSpan.FromSeconds(30);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // 2. If we don't have a token, we try to authenticate
                if (string.IsNullOrEmpty(_jwtToken))
                {
                    _logger.LogInformation("No auth token. Attempting to login...");
                    bool loginSuccess = await AuthenticateAsync(stoppingToken);
                    
                    if (!loginSuccess)
                    {
                        // If login fails, we wait and retry in the next cycle
                        _logger.LogError("Authentication failed. Retrying in 30 seconds.");
                        await Task.Delay(pollInterval, stoppingToken);
                        continue;
                    }
                }

                // 3. If we have a token, we use it to call the API
                await FetchProjectsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred in the worker.");
                _jwtToken = null; 
            }
            
            await Task.Delay(pollInterval, stoppingToken);
        }
    }

    private async Task<bool> AuthenticateAsync(CancellationToken stoppingToken)
    {
        var httpClient = _httpClientFactory.CreateClient("ProjectsApi");
        
        var authRequest = new AuthRequest
        {
            Username = _configuration["WorkerCredentials:Username"]!,
            Password = _configuration["WorkerCredentials:Password"]!
        };

        try
        {
            var response = await httpClient.PostAsJsonAsync("api/auth/login", authRequest, stoppingToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Login API call failed with status: {StatusCode}", response.StatusCode);
                return false;
            }

            var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>(stoppingToken);
            if (string.IsNullOrEmpty(authResponse?.Token))
            {
                _logger.LogWarning("Login succeeded but token was null or empty.");
                return false;
            }

            _jwtToken = authResponse.Token;
            _logger.LogInformation("Successfully authenticated. Token acquired.");
            return true;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP request failed during authentication.");
            return false;
        }
    }

    private async Task FetchProjectsAsync(CancellationToken stoppingToken)
    {
        var httpClient = _httpClientFactory.CreateClient("ProjectsApi");

        // 4. We add the JWT token to the Authorization header
        httpClient.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", _jwtToken);

        try
        {
            var response = await httpClient.GetAsync("api/projects", stoppingToken);

            // 5. We handle token expiration (401 Unauthorized)
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("Auth token expired or invalid (401). Forcing re-login.");
                _jwtToken = null; // Clear the token to force re-login
                return;
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Failed to fetch projects. Status: {StatusCode}", response.StatusCode);
                return;
            }

            var projects = await response.Content.ReadFromJsonAsync<List<ProjectDto>>(stoppingToken);
            _logger.LogInformation("Successfully fetched {ProjectCount} projects.", projects?.Count ?? 0);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP request failed during project fetch.");
            _jwtToken = null;
        }
    }
}