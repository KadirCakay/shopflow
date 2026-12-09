using System.ComponentModel.DataAnnotations;

namespace ShopFlow.Worker;

internal sealed class WorkerRabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    [Required]
    public string Host { get; set; } = "localhost";

    [Range(1, 65535)]
    public int Port { get; set; } = 5672;

    [Required]
    public string UserName { get; set; } = "guest";

    /// <summary>"guest" is RabbitMQ's well-known local default; real values come from the environment (.env).</summary>
    [Required]
    public string Password { get; set; } = "guest";

    public string VirtualHost { get; set; } = "/";

    /// <summary>How many unacknowledged messages the broker may push to this worker at once.</summary>
    [Range(1, 1000)]
    public ushort PrefetchCount { get; set; } = 10;
}
