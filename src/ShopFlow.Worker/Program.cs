using ShopFlow.Worker;

// A separate process from the API: slow or failing e-mail work never delays checkout,
// and the worker can be scaled or restarted on its own.
var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<WorkerRabbitMqOptions>()
    .Bind(builder.Configuration.GetSection(WorkerRabbitMqOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddHostedService<OrderConfirmationConsumer>();

await builder.Build().RunAsync();
