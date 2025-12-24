
using RabbitMQ.Client;
using System.Text.Json;

namespace WatermarkApp.Services
{
    public class RabbitMQPublisher
    {
        private readonly RabbitMQClientService _rabbitMQClientService;
        public RabbitMQPublisher(RabbitMQClientService rabbitMQClientService)
        {
            _rabbitMQClientService = rabbitMQClientService;
        }

        public async void Publish(productImageCreatedEvent productImageCreatedEvent)
        {
            var channel = await _rabbitMQClientService.Connect();

            var body = JsonSerializer.Serialize(productImageCreatedEvent);

            var bodyBytes = System.Text.Encoding.UTF8.GetBytes(body);

            var props = new BasicProperties
            {
                Persistent = true
            };

            await channel.BasicPublishAsync(
                exchange: RabbitMQClientService.EXCHANGE_NAME,
                routingKey: RabbitMQClientService.ROUTING_WATERMARK,
                false,
                basicProperties: props,
                body: bodyBytes);
        }
    }
}
