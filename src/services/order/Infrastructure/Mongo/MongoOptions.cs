namespace OrderService.Infrastructure.Mongo;

public sealed class MongoOptions
{
    public const string SectionName = "Mongo";

    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string Database { get; set; } = "mini_ecommerce";
    public string OrderTimelinesCollection { get; set; } = "order_timelines";
    public string IntegrationEventLogsCollection { get; set; } = "integration_event_logs";
}
