
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Memory;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System.Text;
using System.Text.Json;
using WatermarkApp.Services;
using SixLabors.ImageSharp.Drawing.Processing;

namespace WatermarkApp.BackgroundServices
{
    public class ImageWatermarkProcessBackgroundService : BackgroundService
    {
        private readonly ILogger<ImageWatermarkProcessBackgroundService> _logger;
        private readonly RabbitMQClientService _rabbitMQClientService;
        private IChannel _channel;

        public ImageWatermarkProcessBackgroundService(RabbitMQClientService rabbitMQClientService)
        {
            _rabbitMQClientService = rabbitMQClientService;
        }
        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            _channel = await _rabbitMQClientService.Connect();
            await _channel.BasicQosAsync(0, 1, false);

            await base.StartAsync(cancellationToken);
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var consumer = new AsyncEventingBasicConsumer(_channel);

            await _channel.BasicConsumeAsync(
                queue: RabbitMQClientService.QUEUE_WATERMARK,
                autoAck: false,
                consumer: consumer);

            consumer.ReceivedAsync += Consumer_Received;

            return;
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            return base.StopAsync(cancellationToken);
        }

        private async Task Consumer_Received(object sender, BasicDeliverEventArgs @event)
        {

            try
            {
                var productImageCreatedEvent = JsonSerializer.Deserialize<productImageCreatedEvent>(Encoding.UTF8.GetString(@event.Body.ToArray()));

                var siteName = "www.watermark.com";

                var path = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot/Images",
                    productImageCreatedEvent.ImageName
                );

                using var image = Image.Load<Rgba32>(path);

                // FONT
                var fontCollection = new FontCollection();
                fontCollection.AddSystemFonts();

                var fontFamily = fontCollection.Get("Arial");
                var font = fontFamily.CreateFont(32, FontStyle.Bold);

                // TEXT OPTIONS
                var textOptions = new RichTextOptions(font)
                {
                    Origin = new PointF(
                        image.Width - 30,
                        image.Height - 30
                    ),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Bottom
                };

                // COLOR (yarı saydam beyaz)
                var color = Color.White.WithAlpha(0.5f);

                // DRAW
                image.Mutate(ctx =>
                {
                    ctx.DrawText(textOptions, siteName, color);
                });

                // SAVE
                var outputPath = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot/Images/Watermarks",
                    productImageCreatedEvent.ImageName
                );

                image.Save(outputPath);

                await _channel.BasicAckAsync(@event.DeliveryTag, false);

            }
            catch (Exception)
            {

                _logger.LogError("hataaaaaa");
            }

            return;

        }
    }
}
