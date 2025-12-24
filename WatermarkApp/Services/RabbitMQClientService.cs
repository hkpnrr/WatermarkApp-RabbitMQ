using RabbitMQ.Client;

namespace WatermarkApp.Services
{
    public class RabbitMQClientService : IAsyncDisposable
    {
        private readonly ConnectionFactory _connectionFactory;
        private IConnection _connection;
        private IChannel _channel;
        public static string EXCHANGE_NAME = "ImageDirectExchange";
        public static string ROUTING_WATERMARK = "watermark-route-image";
        public static string QUEUE_WATERMARK = "queue-watermark-image";


        private readonly ILogger<RabbitMQClientService> _logger;


        public RabbitMQClientService(ConnectionFactory connectionFactory, ILogger<RabbitMQClientService> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }


        public async Task<IChannel> Connect()
        {
            _connection = await _connectionFactory.CreateConnectionAsync();

            if (_channel is { IsOpen: true })
                return _channel;

            _channel = await _connection.CreateChannelAsync();
            await _channel.ExchangeDeclareAsync(exchange: EXCHANGE_NAME, type: ExchangeType.Direct, durable: true, autoDelete: false);
            await _channel.QueueDeclareAsync(queue: QUEUE_WATERMARK, durable: true, exclusive: false, autoDelete: false);
            await _channel.QueueBindAsync(queue: QUEUE_WATERMARK, exchange: EXCHANGE_NAME, routingKey: ROUTING_WATERMARK);

            _logger.LogInformation("Successfully connected to RabbitMQ.");

            return _channel;
        }

        public async ValueTask DisposeAsync()
        {
            if (_channel != null)
            {
                try
                {
                    if (_channel.IsOpen)
                        await _channel.CloseAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error while closing RabbitMQ channel.");
                }

                try
                {
                    await _channel.DisposeAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error while disposing RabbitMQ channel.");
                }

                _channel = null;
            }

            if (_connection != null)
            {
                try
                {
                    if (_connection.IsOpen)
                        await _connection.CloseAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error while closing RabbitMQ connection.");
                }

                try
                {
                    if (_connection is IAsyncDisposable asyncDisposable)
                        await asyncDisposable.DisposeAsync();
                    else
                        _connection.Dispose();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error while disposing RabbitMQ connection.");
                }

                _connection = null;
            }

            _logger.LogInformation("RabbitMQ connection and channel disposed.");
        }
    }
}
