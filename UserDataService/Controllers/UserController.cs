using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace UserDataService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly ILogger<UserController> _logger;
    private static readonly List<UserRecord> _users = new();

    public UserController(ILogger<UserController> logger)
    {
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> CreateUser([FromBody] UserRequest request)
    {
        var userId = Guid.NewGuid().ToString();
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation(
            "Creating new user. Email: {Email}, Username: {Username}",
            request.Email, request.Username);

        try
        {
            // Validation
            if (string.IsNullOrWhiteSpace(request.Email) || !request.Email.Contains("@"))
            {
                _logger.LogWarning("Invalid email address: {Email}", request.Email);
                return BadRequest(new { error = "Invalid email address" });
            }

            if (_users.Any(u => u.Email.Equals(request.Email, StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning("User creation failed - email already exists: {Email}", request.Email);
                return Conflict(new { error = "Email already exists" });
            }

            // Simulate user creation processing
            await Task.Delay(Random.Shared.Next(100, 400));

            var user = new UserRecord
            {
                Id = userId,
                Username = request.Username,
                Email = request.Email,
                FirstName = request.FirstName,
                LastName = request.LastName,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            _users.Add(user);
            stopwatch.Stop();

            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["business.operation"] = "create_user",
                ["business.outcome"] = "success",
                ["user.id"] = userId,
                ["user.email"] = request.Email,
                ["user.username"] = request.Username,
                ["performance.duration_ms"] = stopwatch.ElapsedMilliseconds
            }))
            {
                _logger.LogInformation(
                    "User created successfully. UserId: {UserId}, Email: {Email}, Duration: {Duration}ms",
                    userId, request.Email, stopwatch.ElapsedMilliseconds);
            }

            return CreatedAtAction(nameof(GetUser), new { userId }, 
                new { userId, username = user.Username, email = user.Email, createdAt = user.CreatedAt });
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["business.operation"] = "create_user",
                ["business.outcome"] = "error",
                ["user.email"] = request.Email,
                ["error.type"] = ex.GetType().Name
            }))
            {
                _logger.LogError(ex,
                    "User creation failed. Email: {Email}, Error: {ErrorMessage}",
                    request.Email, ex.Message);
            }

            return StatusCode(500, new { error = "Failed to create user", details = ex.Message });
        }
    }

    [HttpGet("{userId}")]
    public IActionResult GetUser(string userId)
    {
        _logger.LogInformation("Fetching user details for UserId: {UserId}", userId);

        var user = _users.FirstOrDefault(u => u.Id == userId);

        if (user == null)
        {
            _logger.LogWarning("User not found. UserId: {UserId}", userId);
            return NotFound(new { error = "User not found" });
        }

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "fetch_user",
            ["user.id"] = userId,
            ["user.email"] = user.Email
        }))
        {
            _logger.LogInformation("User details retrieved successfully");
        }

        return Ok(user);
    }

    [HttpPut("{userId}")]
    public async Task<IActionResult> UpdateUser(string userId, [FromBody] UserUpdateRequest request)
    {
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation("Updating user. UserId: {UserId}", userId);

        var user = _users.FirstOrDefault(u => u.Id == userId);

        if (user == null)
        {
            _logger.LogWarning("Cannot update - user not found. UserId: {UserId}", userId);
            return NotFound(new { error = "User not found" });
        }

        // Simulate update processing
        await Task.Delay(Random.Shared.Next(100, 300));

        var changes = new List<string>();

        if (!string.IsNullOrWhiteSpace(request.FirstName) && user.FirstName != request.FirstName)
        {
            user.FirstName = request.FirstName;
            changes.Add("FirstName");
        }

        if (!string.IsNullOrWhiteSpace(request.LastName) && user.LastName != request.LastName)
        {
            user.LastName = request.LastName;
            changes.Add("LastName");
        }

        user.UpdatedAt = DateTime.UtcNow;
        stopwatch.Stop();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "update_user",
            ["business.outcome"] = "success",
            ["user.id"] = userId,
            ["user.email"] = user.Email,
            ["user.fields_updated"] = changes,
            ["performance.duration_ms"] = stopwatch.ElapsedMilliseconds
        }))
        {
            _logger.LogInformation(
                "User updated successfully. UserId: {UserId}, Fields: {Fields}, Duration: {Duration}ms",
                userId, string.Join(", ", changes), stopwatch.ElapsedMilliseconds);
        }

        return Ok(new { userId, updatedFields = changes, updatedAt = user.UpdatedAt });
    }

    [HttpDelete("{userId}")]
    public async Task<IActionResult> DeleteUser(string userId)
    {
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation("Deleting user. UserId: {UserId}", userId);

        var user = _users.FirstOrDefault(u => u.Id == userId);

        if (user == null)
        {
            _logger.LogWarning("Cannot delete - user not found. UserId: {UserId}", userId);
            return NotFound(new { error = "User not found" });
        }

        // Simulate deletion processing
        await Task.Delay(Random.Shared.Next(150, 400));

        // Soft delete
        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;
        stopwatch.Stop();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "delete_user",
            ["business.outcome"] = "success",
            ["user.id"] = userId,
            ["user.email"] = user.Email,
            ["performance.duration_ms"] = stopwatch.ElapsedMilliseconds
        }))
        {
            _logger.LogInformation(
                "User deleted successfully. UserId: {UserId}, Duration: {Duration}ms",
                userId, stopwatch.ElapsedMilliseconds);
        }

        return Ok(new { userId, status = "deleted", deletedAt = user.UpdatedAt });
    }

    [HttpGet]
    public IActionResult GetUsers([FromQuery] bool includeInactive = false, [FromQuery] int limit = 20)
    {
        _logger.LogInformation(
            "Fetching users list. IncludeInactive: {IncludeInactive}, Limit: {Limit}",
            includeInactive, limit);

        var query = _users.AsEnumerable();

        if (!includeInactive)
        {
            query = query.Where(u => u.IsActive);
        }

        var users = query
            .OrderByDescending(u => u.CreatedAt)
            .Take(limit)
            .ToList();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "fetch_users_list",
            ["query.include_inactive"] = includeInactive,
            ["query.limit"] = limit,
            ["result.count"] = users.Count
        }))
        {
            _logger.LogInformation("Users list retrieved successfully. Count: {Count}", users.Count);
        }

        return Ok(new { count = users.Count, users });
    }

    [HttpGet("search")]
    public IActionResult SearchUsers([FromQuery] string? email, [FromQuery] string? username)
    {
        _logger.LogInformation(
            "Searching users. Email: {Email}, Username: {Username}",
            email ?? "null", username ?? "null");

        var query = _users.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(email))
        {
            query = query.Where(u => u.Email.Contains(email, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(username))
        {
            query = query.Where(u => u.Username.Contains(username, StringComparison.OrdinalIgnoreCase));
        }

        var results = query.ToList();

        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["business.operation"] = "search_users",
            ["search.email"] = email ?? "null",
            ["search.username"] = username ?? "null",
            ["result.count"] = results.Count
        }))
        {
            _logger.LogInformation(
                "User search completed. Results: {Count}",
                results.Count);
        }

        return Ok(new { count = results.Count, users = results });
    }
}

public record UserRequest(string Username, string Email, string FirstName, string LastName);
public record UserUpdateRequest(string? FirstName, string? LastName);

public class UserRecord
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
