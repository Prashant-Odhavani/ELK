using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace EmailService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmailController : ControllerBase
{
    private readonly ILogger<EmailController> _logger;
    private static readonly List<EmailRecord> _sentEmails = new();

    public EmailController(ILogger<EmailController> logger)
    {
        _logger = logger;
    }

    [HttpPost("send")]
    public async Task<IActionResult> SendEmail([FromBody] EmailRequest request)
    {
        var emailId = Guid.NewGuid().ToString();
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation("Starting email send process for recipient: {Recipient}", request.To);

        try
        {
            // Validate request
            if (string.IsNullOrWhiteSpace(request.To) || !request.To.Contains("@"))
            {
                _logger.LogWarning("Invalid email address provided: {EmailAddress}", request.To);
                return BadRequest(new { error = "Invalid email address" });
            }

            // Simulate email processing delay
            await Task.Delay(Random.Shared.Next(100, 500));

            // Simulate occasional failures
            if (Random.Shared.Next(100) < 5) // 5% failure rate
            {
                throw new InvalidOperationException("SMTP server connection failed");
            }

            var emailRecord = new EmailRecord
            {
                Id = emailId,
                To = request.To,
                Subject = request.Subject,
                Status = "Sent",
                SentAt = DateTime.UtcNow
            };

            _sentEmails.Add(emailRecord);
            stopwatch.Stop();

            _logger.LogInformation(
                "Email sent successfully. EmailId: {EmailId}, Recipient: {Recipient}, Subject: {Subject}, Duration: {Duration}ms",
                emailId, request.To, request.Subject, stopwatch.ElapsedMilliseconds);

            // Log with business context
            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["business.operation"] = "send_email",
                ["business.outcome"] = "success",
                ["email.id"] = emailId,
                ["email.recipient"] = request.To,
                ["performance.duration_ms"] = stopwatch.ElapsedMilliseconds
            }))
            {
                _logger.LogInformation("Email delivery completed");
            }

            return Ok(new { emailId, status = "sent", sentAt = emailRecord.SentAt });
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex, 
                "Failed to send email. Recipient: {Recipient}, Error: {ErrorMessage}, Duration: {Duration}ms",
                request.To, ex.Message, stopwatch.ElapsedMilliseconds);

            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["business.operation"] = "send_email",
                ["business.outcome"] = "error",
                ["email.recipient"] = request.To,
                ["error.type"] = ex.GetType().Name
            }))
            {
                _logger.LogError("Email delivery failed");
            }

            return StatusCode(500, new { error = "Failed to send email", details = ex.Message });
        }
    }

    [HttpGet("{emailId}/status")]
    public IActionResult GetEmailStatus(string emailId)
    {
        _logger.LogInformation("Checking email status for EmailId: {EmailId}", emailId);

        var email = _sentEmails.FirstOrDefault(e => e.Id == emailId);

        if (email == null)
        {
            _logger.LogWarning("Email not found. EmailId: {EmailId}", emailId);
            return NotFound(new { error = "Email not found" });
        }

        _logger.LogInformation("Email status retrieved. EmailId: {EmailId}, Status: {Status}", 
            emailId, email.Status);

        return Ok(email);
    }

    [HttpGet("history")]
    public IActionResult GetEmailHistory([FromQuery] int limit = 10)
    {
        _logger.LogInformation("Fetching email history. Limit: {Limit}", limit);

        var history = _sentEmails
            .OrderByDescending(e => e.SentAt)
            .Take(limit)
            .ToList();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "fetch_email_history",
            ["query.limit"] = limit,
            ["result.count"] = history.Count
        }))
        {
            _logger.LogInformation("Email history retrieved successfully");
        }

        return Ok(new { count = history.Count, emails = history });
    }

    [HttpPost("bulk-send")]
    public async Task<IActionResult> BulkSendEmails([FromBody] BulkEmailRequest request)
    {
        var stopwatch = Stopwatch.StartNew();
        var results = new List<object>();

        _logger.LogInformation("Starting bulk email send. Recipients count: {Count}", 
            request.Recipients.Count);

        foreach (var recipient in request.Recipients)
        {
            try
            {
                await Task.Delay(Random.Shared.Next(50, 150)); // Simulate processing

                var emailId = Guid.NewGuid().ToString();
                _sentEmails.Add(new EmailRecord
                {
                    Id = emailId,
                    To = recipient,
                    Subject = request.Subject,
                    Status = "Sent",
                    SentAt = DateTime.UtcNow
                });

                results.Add(new { recipient, emailId, status = "sent" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {Recipient}", recipient);
                results.Add(new { recipient, status = "failed", error = ex.Message });
            }
        }

        stopwatch.Stop();

        var successCount = results.Count(r => ((dynamic)r).status == "sent");
        var failureCount = results.Count - successCount;

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "bulk_send_email",
            ["business.outcome"] = failureCount == 0 ? "success" : "partial_success",
            ["email.bulk.total"] = request.Recipients.Count,
            ["email.bulk.success"] = successCount,
            ["email.bulk.failed"] = failureCount,
            ["performance.duration_ms"] = stopwatch.ElapsedMilliseconds
        }))
        {
            _logger.LogInformation(
                "Bulk email send completed. Total: {Total}, Success: {Success}, Failed: {Failed}, Duration: {Duration}ms",
                request.Recipients.Count, successCount, failureCount, stopwatch.ElapsedMilliseconds);
        }

        return Ok(new { totalSent = successCount, totalFailed = failureCount, results });
    }
}

public record EmailRequest(string To, string Subject, string Body);
public record BulkEmailRequest(List<string> Recipients, string Subject, string Body);

public class EmailRecord
{
    public string Id { get; set; } = string.Empty;
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}
