using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace OrderService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrderController : ControllerBase
{
    private readonly ILogger<OrderController> _logger;
    private static readonly List<OrderRecord> _orders = new();

    public OrderController(ILogger<OrderController> logger)
    {
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] OrderRequest request)
    {
        var orderId = Guid.NewGuid().ToString();
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation(
            "Creating new order. Customer: {CustomerId}, Items count: {ItemsCount}, Total: {TotalAmount}",
            request.CustomerId, request.Items.Count, request.TotalAmount);

        try
        {
            // Validation
            if (request.Items.Count == 0)
            {
                _logger.LogWarning("Order creation failed - no items provided");
                return BadRequest(new { error = "Order must contain at least one item" });
            }

            if (request.TotalAmount <= 0)
            {
                _logger.LogWarning("Order creation failed - invalid total amount: {Amount}", request.TotalAmount);
                return BadRequest(new { error = "Total amount must be greater than zero" });
            }

            // Simulate order processing
            await Task.Delay(Random.Shared.Next(150, 500));

            // Simulate occasional inventory issues
            if (Random.Shared.Next(100) < 8) // 8% failure rate
            {
                throw new InvalidOperationException("Insufficient inventory for one or more items");
            }

            var order = new OrderRecord
            {
                Id = orderId,
                CustomerId = request.CustomerId,
                Items = request.Items,
                TotalAmount = request.TotalAmount,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            _orders.Add(order);
            stopwatch.Stop();

            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["business.operation"] = "create_order",
                ["business.outcome"] = "success",
                ["order.id"] = orderId,
                ["order.customer_id"] = request.CustomerId,
                ["order.items_count"] = request.Items.Count,
                ["order.total_amount"] = request.TotalAmount,
                ["performance.duration_ms"] = stopwatch.ElapsedMilliseconds
            }))
            {
                _logger.LogInformation(
                    "Order created successfully. OrderId: {OrderId}, Total: {TotalAmount}, Duration: {Duration}ms",
                    orderId, request.TotalAmount, stopwatch.ElapsedMilliseconds);
            }

            return Ok(new { orderId, status = order.Status, createdAt = order.CreatedAt });
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["business.operation"] = "create_order",
                ["business.outcome"] = "error",
                ["order.customer_id"] = request.CustomerId,
                ["error.type"] = ex.GetType().Name
            }))
            {
                _logger.LogError(ex,
                    "Order creation failed. Customer: {CustomerId}, Error: {ErrorMessage}",
                    request.CustomerId, ex.Message);
            }

            return StatusCode(500, new { error = "Failed to create order", details = ex.Message });
        }
    }

    [HttpGet("{orderId}")]
    public IActionResult GetOrder(string orderId)
    {
        _logger.LogInformation("Fetching order details for OrderId: {OrderId}", orderId);

        var order = _orders.FirstOrDefault(o => o.Id == orderId);

        if (order == null)
        {
            _logger.LogWarning("Order not found. OrderId: {OrderId}", orderId);
            return NotFound(new { error = "Order not found" });
        }

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "fetch_order",
            ["order.id"] = orderId,
            ["order.status"] = order.Status
        }))
        {
            _logger.LogInformation("Order details retrieved successfully");
        }

        return Ok(order);
    }

    [HttpPut("{orderId}/status")]
    public async Task<IActionResult> UpdateOrderStatus(string orderId, [FromBody] StatusUpdateRequest request)
    {
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation(
            "Updating order status. OrderId: {OrderId}, NewStatus: {NewStatus}",
            orderId, request.Status);

        var order = _orders.FirstOrDefault(o => o.Id == orderId);

        if (order == null)
        {
            _logger.LogWarning("Cannot update status - order not found. OrderId: {OrderId}", orderId);
            return NotFound(new { error = "Order not found" });
        }

        var oldStatus = order.Status;

        // Validate status transition
        if (!IsValidStatusTransition(oldStatus, request.Status))
        {
            _logger.LogWarning(
                "Invalid status transition. OrderId: {OrderId}, From: {OldStatus}, To: {NewStatus}",
                orderId, oldStatus, request.Status);
            return BadRequest(new { error = $"Cannot transition from {oldStatus} to {request.Status}" });
        }

        // Simulate status update processing
        await Task.Delay(Random.Shared.Next(100, 300));

        order.Status = request.Status;
        order.UpdatedAt = DateTime.UtcNow;
        stopwatch.Stop();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "update_order_status",
            ["business.outcome"] = "success",
            ["order.id"] = orderId,
            ["order.status.old"] = oldStatus,
            ["order.status.new"] = request.Status,
            ["performance.duration_ms"] = stopwatch.ElapsedMilliseconds
        }))
        {
            _logger.LogInformation(
                "Order status updated. OrderId: {OrderId}, {OldStatus} -> {NewStatus}, Duration: {Duration}ms",
                orderId, oldStatus, request.Status, stopwatch.ElapsedMilliseconds);
        }

        return Ok(new { orderId, status = order.Status, updatedAt = order.UpdatedAt });
    }

    [HttpGet("customer/{customerId}")]
    public IActionResult GetCustomerOrders(string customerId, [FromQuery] int limit = 10)
    {
        _logger.LogInformation(
            "Fetching orders for customer. CustomerId: {CustomerId}, Limit: {Limit}",
            customerId, limit);

        var orders = _orders
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.CreatedAt)
            .Take(limit)
            .ToList();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "fetch_customer_orders",
            ["customer.id"] = customerId,
            ["query.limit"] = limit,
            ["result.count"] = orders.Count
        }))
        {
            _logger.LogInformation(
                "Customer orders retrieved. CustomerId: {CustomerId}, Count: {Count}",
                customerId, orders.Count);
        }

        return Ok(new { customerId, count = orders.Count, orders });
    }

    [HttpDelete("{orderId}")]
    public async Task<IActionResult> CancelOrder(string orderId)
    {
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation("Cancelling order. OrderId: {OrderId}", orderId);

        var order = _orders.FirstOrDefault(o => o.Id == orderId);

        if (order == null)
        {
            _logger.LogWarning("Cannot cancel - order not found. OrderId: {OrderId}", orderId);
            return NotFound(new { error = "Order not found" });
        }

        if (order.Status == "Shipped" || order.Status == "Delivered")
        {
            _logger.LogWarning(
                "Cannot cancel order in current status. OrderId: {OrderId}, Status: {Status}",
                orderId, order.Status);
            return BadRequest(new { error = $"Cannot cancel order with status: {order.Status}" });
        }

        await Task.Delay(Random.Shared.Next(150, 400));

        order.Status = "Cancelled";
        order.UpdatedAt = DateTime.UtcNow;
        stopwatch.Stop();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "cancel_order",
            ["business.outcome"] = "success",
            ["order.id"] = orderId,
            ["performance.duration_ms"] = stopwatch.ElapsedMilliseconds
        }))
        {
            _logger.LogInformation(
                "Order cancelled successfully. OrderId: {OrderId}, Duration: {Duration}ms",
                orderId, stopwatch.ElapsedMilliseconds);
        }

        return Ok(new { orderId, status = "cancelled", cancelledAt = order.UpdatedAt });
    }

    private static bool IsValidStatusTransition(string oldStatus, string newStatus)
    {
        return (oldStatus, newStatus) switch
        {
            ("Pending", "Processing") => true,
            ("Processing", "Shipped") => true,
            ("Shipped", "Delivered") => true,
            ("Pending", "Cancelled") => true,
            ("Processing", "Cancelled") => true,
            _ => false
        };
    }
}

public record OrderRequest(string CustomerId, List<OrderItem> Items, decimal TotalAmount);
public record OrderItem(string ProductId, int Quantity, decimal Price);
public record StatusUpdateRequest(string Status);

public class OrderRecord
{
    public string Id { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public List<OrderItem> Items { get; set; } = new();
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
