using Everse.TechnicalTest.Worker;
using System.Net.Http.Headers;

IHost host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((hostContext, services) =>
    {
        var apiBaseUrl = hostContext.Configuration["ApiBaseUrl"];
        if (string.IsNullOrEmpty(apiBaseUrl))
        {
            throw new InvalidOperationException("The API base URL has not been configured.");
        }

        services.AddHttpClient("ProjectsApi", client =>
        {
            client.BaseAddress = new Uri(apiBaseUrl);
            client.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
        });

        services.AddHostedService<Worker>();
    })
    .Build();

host.Run();