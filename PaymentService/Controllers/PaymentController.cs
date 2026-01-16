using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace PaymentService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentController : ControllerBase
{
    private readonly ILogger<PaymentController> _logger;
    private static readonly List<PaymentRecord> _payments = new();

    public PaymentController(ILogger<PaymentController> logger)
    {
        _logger = logger;
    }

    [HttpPost("process")]
    public async Task<IActionResult> ProcessPayment([FromBody] PaymentRequest request)
    {
        var paymentId = Guid.NewGuid().ToString();
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation(
            "Starting payment processing. Amount: {Amount}, Currency: {Currency}, Method: {Method}",
            request.Amount, request.Currency, request.Method);

        try
        {
            // Validate payment amount
            if (request.Amount <= 0)
            {
                _logger.LogWarning("Invalid payment amount: {Amount}", request.Amount);
                return BadRequest(new { error = "Amount must be greater than zero" });
            }

            if (request.Amount > 100000)
            {
                _logger.LogWarning("Payment amount exceeds limit: {Amount}", request.Amount);
                return BadRequest(new { error = "Amount exceeds maximum limit" });
            }

            // Simulate payment gateway interaction
            await Task.Delay(Random.Shared.Next(200, 800));

            // Simulate payment failures (10% failure rate)
            var random = Random.Shared.Next(100);
            var status = random < 10 ? "Failed" : "Success";

            if (status == "Failed")
            {
                throw new InvalidOperationException("Payment gateway declined the transaction");
            }

            var payment = new PaymentRecord
            {
                Id = paymentId,
                Amount = request.Amount,
                Currency = request.Currency,
                Method = request.Method,
                Status = status,
                TransactionDate = DateTime.UtcNow
            };

            _payments.Add(payment);
            stopwatch.Stop();

            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["business.operation"] = "process_payment",
                ["business.outcome"] = "success",
                ["payment.id"] = paymentId,
                ["payment.amount"] = request.Amount,
                ["payment.currency"] = request.Currency,
                ["payment.method"] = request.Method,
                ["performance.duration_ms"] = stopwatch.ElapsedMilliseconds
            }))
            {
                _logger.LogInformation(
                    "Payment processed successfully. PaymentId: {PaymentId}, Amount: {Amount} {Currency}, Duration: {Duration}ms",
                    paymentId, request.Amount, request.Currency, stopwatch.ElapsedMilliseconds);
            }

            return Ok(new { paymentId, status, transactionDate = payment.TransactionDate });
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            var failedPayment = new PaymentRecord
            {
                Id = paymentId,
                Amount = request.Amount,
                Currency = request.Currency,
                Method = request.Method,
                Status = "Failed",
                TransactionDate = DateTime.UtcNow
            };
            _payments.Add(failedPayment);

            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["business.operation"] = "process_payment",
                ["business.outcome"] = "error",
                ["payment.id"] = paymentId,
                ["payment.amount"] = request.Amount,
                ["error.type"] = ex.GetType().Name
            }))
            {
                _logger.LogError(ex,
                    "Payment processing failed. PaymentId: {PaymentId}, Amount: {Amount}, Error: {ErrorMessage}",
                    paymentId, request.Amount, ex.Message);
            }

            return StatusCode(500, new { paymentId, status = "failed", error = ex.Message });
        }
    }

    [HttpPost("{paymentId}/refund")]
    public async Task<IActionResult> RefundPayment(string paymentId)
    {
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation("Starting refund process for PaymentId: {PaymentId}", paymentId);

        var payment = _payments.FirstOrDefault(p => p.Id == paymentId);

        if (payment == null)
        {
            _logger.LogWarning("Payment not found for refund. PaymentId: {PaymentId}", paymentId);
            return NotFound(new { error = "Payment not found" });
        }

        if (payment.Status == "Refunded")
        {
            _logger.LogWarning("Payment already refunded. PaymentId: {PaymentId}", paymentId);
            return BadRequest(new { error = "Payment already refunded" });
        }

        // Simulate refund processing
        await Task.Delay(Random.Shared.Next(300, 700));

        payment.Status = "Refunded";
        stopwatch.Stop();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "refund_payment",
            ["business.outcome"] = "success",
            ["payment.id"] = paymentId,
            ["payment.amount"] = payment.Amount,
            ["performance.duration_ms"] = stopwatch.ElapsedMilliseconds
        }))
        {
            _logger.LogInformation(
                "Refund processed successfully. PaymentId: {PaymentId}, Amount: {Amount}, Duration: {Duration}ms",
                paymentId, payment.Amount, stopwatch.ElapsedMilliseconds);
        }

        return Ok(new { paymentId, status = "refunded", amount = payment.Amount });
    }

    [HttpGet("{paymentId}")]
    public IActionResult GetPaymentStatus(string paymentId)
    {
        _logger.LogInformation("Fetching payment status for PaymentId: {PaymentId}", paymentId);

        var payment = _payments.FirstOrDefault(p => p.Id == paymentId);

        if (payment == null)
        {
            _logger.LogWarning("Payment not found. PaymentId: {PaymentId}", paymentId);
            return NotFound(new { error = "Payment not found" });
        }

        return Ok(payment);
    }

    [HttpGet("transactions")]
    public IActionResult GetTransactions([FromQuery] string? status = null, [FromQuery] int limit = 20)
    {
        _logger.LogInformation("Fetching transactions. Status filter: {Status}, Limit: {Limit}", 
            status ?? "all", limit);

        var query = _payments.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(p => p.Status.Equals(status, StringComparison.OrdinalIgnoreCase));
        }

        var transactions = query
            .OrderByDescending(p => p.TransactionDate)
            .Take(limit)
            .ToList();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "fetch_transactions",
            ["query.status_filter"] = status ?? "all",
            ["query.limit"] = limit,
            ["result.count"] = transactions.Count
        }))
        {
            _logger.LogInformation("Transactions retrieved successfully. Count: {Count}", transactions.Count);
        }

        return Ok(new { count = transactions.Count, transactions });
    }
}

public record PaymentRequest(decimal Amount, string Currency, string Method);

public class PaymentRecord
{
    public string Id { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; }
}
