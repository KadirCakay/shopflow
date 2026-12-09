using System.ComponentModel.DataAnnotations;

namespace ShopFlow.Infrastructure.Messaging;

/// <summary>
/// "RabbitMq" section. The defaults ("guest") are RabbitMQ's well-known local account;
/// real credentials come from the environment (.env in Docker Compose), never from appsettings.json.
/// </summary>
public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    /// <summary>When false, events stay in the outbox table and nothing is published.</summary>
    public bool Enabled { get; set; } = true;

    [Required]
    public string Host { get; set; } = "localhost";

    [Range(1, 65535)]
    public int Port { get; set; } = 5672;

    [Required]
    public string UserName { get; set; } = "guest";

    [Required]
    public string Password { get; set; } = "guest";

    public string VirtualHost { get; set; } = "/";

    /// <summary>How often the outbox publisher looks for new events.</summary>
    [Range(typeof(TimeSpan), "00:00:00.100", "00:10:00")]
    public TimeSpan OutboxPollInterval { get; set; } = TimeSpan.FromSeconds(2);

    [Range(1, 1000)]
    public int OutboxBatchSize { get; set; } = 20;
}
