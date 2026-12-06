using Azure.Identity;
using Microsoft.Azure.StackExchangeRedis;
using StackExchange.Redis;

namespace OazaDlaAutyzmu.Web.Services;

public sealed class RedisConnectionService : IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly SemaphoreSlim _connectionSemaphore = new(1, 1);
    private ConnectionMultiplexer? _connectionMultiplexer;

    public RedisConnectionService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<IConnectionMultiplexer> GetConnectionMultiplexerAsync()
    {
        if (_connectionMultiplexer is { IsConnected: true })
        {
            return _connectionMultiplexer;
        }

        await _connectionSemaphore.WaitAsync();
        try
        {
            if (_connectionMultiplexer is not { IsConnected: true })
            {
                await InitializeConnectionAsync();
            }

            return _connectionMultiplexer!;
        }
        finally
        {
            _connectionSemaphore.Release();
        }
    }

    public async Task<IDatabase> GetDatabaseAsync()
    {
        var connectionMultiplexer = await GetConnectionMultiplexerAsync();
        return connectionMultiplexer.GetDatabase();
    }

    private async Task InitializeConnectionAsync()
    {
        var hostName = _configuration["Redis:HostName"];
        if (string.IsNullOrWhiteSpace(hostName))
        {
            throw new InvalidOperationException("Redis:HostName must be configured before Azure Cache for Redis can be used.");
        }

        var azureCacheOptions = new AzureCacheOptions
        {
            TokenCredential = new DefaultAzureCredential()
        };

        var configurationOptions = await ConfigurationOptions
            .Parse($"{hostName}:6380")
            .ConfigureForAzureAsync(azureCacheOptions);
        configurationOptions.AbortOnConnectFail = false;

        var oldConnection = _connectionMultiplexer;
        _connectionMultiplexer = await ConnectionMultiplexer.ConnectAsync(configurationOptions);
        oldConnection?.Dispose();
    }

    public void Dispose()
    {
        _connectionMultiplexer?.Dispose();
        _connectionSemaphore.Dispose();
    }
}
