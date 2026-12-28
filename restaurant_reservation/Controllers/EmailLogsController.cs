using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using restaurant_reservation_api.Messaging;

namespace restaurant_reservation_api.Controllers
{
    /// <summary>
    /// RabbitMQ üzerinden gönderilen email'lerin loglarını gösteren controller.
    /// Bu sayede RabbitMQ'nun çalıştığını doğrulayabiliriz.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class EmailLogsController : ControllerBase
    {
        private readonly IRabbitMQPublisher _publisher;
        private readonly ILogger<EmailLogsController> _logger;

        public EmailLogsController(IRabbitMQPublisher publisher, ILogger<EmailLogsController> logger)
        {
            _publisher = publisher;
            _logger = logger;
        }

        /// <summary>
        /// RabbitMQ Consumer tarafından işlenen tüm email loglarını döner.
        /// Bu endpoint sayesinde RabbitMQ'nun çalışıp çalışmadığını görebilirsiniz.
        /// </summary>
        /// 

        [HttpGet]
        public ActionResult<IEnumerable<EmailLog>> GetEmailLogs()
        {
            var logs = EmailConsumerService.SentEmails
                .OrderByDescending(e => e.SentAt)
          .ToList();

            return Ok(new
            {
                TotalEmailsSent = logs.Count,
                Message = logs.Count > 0
             ? "RabbitMQ çalışıyor! Aşağıda gönderilen email logları var."
               : "Henüz email gönderilmedi. Bir rezervasyon oluşturun.",
                Emails = logs
            });
        }

        /// <summary>
        /// Test amaçlı manuel email gönderir.
        /// RabbitMQ'nun çalışıp çalışmadığını test etmek için kullanabilirsiniz.
        /// </summary>
        [HttpPost("test")]
        public async Task<ActionResult> SendTestEmail([FromBody] TestEmailRequest? request)
        {
            var emailMessage = new EmailMessage
            {
                To = request?.Email ?? "test@example.com",
                Subject = "Test Email - RabbitMQ Çalışıyor!",
                Body = $"Bu bir test emailidir. Gönderilme zamanı: {DateTime.Now:dd.MM.yyyy HH:mm:ss}"
            };

            await _publisher.PublishEmailAsync(emailMessage);

            return Ok(new
            {
                Message = "Test email mesajı RabbitMQ queue'suna gönderildi!",
                Note = "Birkaç saniye içinde /api/emaillogs endpoint'inden email logunu görebilirsiniz.",
                EmailMessage = emailMessage
            });
        }

        /// <summary>
        /// Email loglarını temizler
        /// </summary>
        /// 
        [HttpDelete]
        public ActionResult ClearLogs()
        {
            EmailConsumerService.SentEmails.Clear();
            return Ok(new { Message = "Email logları temizlendi." });
        }
    }

    public class TestEmailRequest
    {
        public string? Email { get; set; }
    }
}
