using Microsoft.OpenApi;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Data.Sqlite;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAuthentication("Bearer").AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidIssuer="ticketrush-api",
        ValidAudience="ticketrush-clients",
        ValidateLifetime = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtSettings.Key))
    };
});
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
        {
            ["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT"
            }
        };
        document.Security = new List<OpenApiSecurityRequirement>
        {
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
            }
        };
        return Task.CompletedTask;
    });
});
builder.Services.AddAuthorization();
var app = builder.Build();
app.MapOpenApi();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "v1"));
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/events", () =>
{
    var events = new List<object>();
    using var connection = new SqliteConnection(Database.Path);
    connection.Open();
    var command = connection.CreateCommand();
    command.CommandText = "select id,name,city,price FROM Events";
    using var reader = command.ExecuteReader();
    while (reader.Read())
    {
        events.Add(new
        {
            id = reader.GetInt32(0),
            name = reader.GetString(1),
            city = reader.GetString(2),
            price = reader.GetInt32(3),
        }
           );
    }
    return events;
    });
app.MapPost("/register", (RegisterRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest("Email and password are required");
    }

    using var connection = new SqliteConnection(Database.Path);
    connection.Open();

    var check = connection.CreateCommand();
    check.CommandText = "SELECT COUNT(*) FROM Users WHERE Email = $email";
    check.Parameters.AddWithValue("$email", request.Email);
    long count = (long)check.ExecuteScalar()!;

    if (count > 0)
    {
        return Results.BadRequest("Email already registered");
    }

    string hash = BCrypt.Net.BCrypt.HashPassword(request.Password);

    var insert = connection.CreateCommand();
    insert.CommandText = "INSERT INTO Users (Email, PasswordHash) VALUES ($email, $hash)";
    insert.Parameters.AddWithValue("$email", request.Email);
    insert.Parameters.AddWithValue("$hash", hash);
    insert.ExecuteNonQuery();

    return Results.Ok("Registered");
});
app.MapPost("/login", (RegisterRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest("Email and password are required");
    }

    using var connection = new SqliteConnection(Database.Path);
    connection.Open();

    var command = connection.CreateCommand();
    command.CommandText = "SELECT PasswordHash FROM Users WHERE Email = $email";
    command.Parameters.AddWithValue("$email", request.Email);
    var storedHash = command.ExecuteScalar() as string;

    if (storedHash == null || !BCrypt.Net.BCrypt.Verify(request.Password, storedHash))
    {
        return Results.BadRequest("Invalid email or password");
    }

    var tokenDescriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(new[] { new Claim("email", request.Email) }),
        Expires = DateTime.UtcNow.AddHours(1),
        Issuer="ticketrush-api",
        Audience="ticketrush-clients",
        SigningCredentials = new SigningCredentials(
         new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtSettings.Key)),
         SecurityAlgorithms.HmacSha256)
    };

    string token = new JsonWebTokenHandler().CreateToken(tokenDescriptor);

    return Results.Ok(new { token });
});
app.MapPost("/tickets", (TicketRequest request, ClaimsPrincipal user) =>
{
        if (string.IsNullOrWhiteSpace(request.BuyerName))
        {
            return Results.BadRequest("Buyer name is required");
        }

        using var connection = new SqliteConnection(Database.Path);
        connection.Open();

        var check = connection.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM Events WHERE Id = $eventId";
        check.Parameters.AddWithValue("$eventId", request.EventId);
        long count = (long)check.ExecuteScalar()!;

        if (count == 0)
        {
            return Results.NotFound("Event not found");
        }
        var capacityCommand = connection.CreateCommand();
        capacityCommand.CommandText = "SELECT Capacity FROM Events WHERE Id = $eventId";
        capacityCommand.Parameters.AddWithValue("$eventId", request.EventId);
        long capacity = (long)capacityCommand.ExecuteScalar()!;

        var soldCommand = connection.CreateCommand();
        soldCommand.CommandText = "SELECT COUNT(*) FROM Tickets WHERE EventId = $eventId";
        soldCommand.Parameters.AddWithValue("$eventId", request.EventId);
        long sold = (long)soldCommand.ExecuteScalar()!;

        if (sold >= capacity)
        {
            return Results.BadRequest("Sold out");
        }

    var insert = connection.CreateCommand();
    insert.CommandText = "INSERT INTO Tickets (EventId, BuyerName, UserEmail) VALUES ($eventId, $buyerName, $userEmail)";
    insert.Parameters.AddWithValue("$eventId", request.EventId);
    insert.Parameters.AddWithValue("$buyerName", request.BuyerName);
    insert.Parameters.AddWithValue("$userEmail", user.FindFirst(ClaimTypes.Email)?.Value ?? "");
    insert.ExecuteNonQuery();

    return Results.Ok("Ticket booked");
    }).RequireAuthorization();
app.MapGet("/tickets/mine", (ClaimsPrincipal user) =>
{
    string email = user.FindFirst(ClaimTypes.Email)?.Value ?? "";

    var tickets = new List<object>();
    using var connection = new SqliteConnection(Database.Path);
    connection.Open();

    var command = connection.CreateCommand();
    command.CommandText = "SELECT Id, EventId, BuyerName FROM Tickets WHERE UserEmail = $email";
    command.Parameters.AddWithValue("$email", email);
    using var reader = command.ExecuteReader();
    while (reader.Read())
    {
        tickets.Add(new
        {
            id = reader.GetInt32(0),
            eventId = reader.GetInt32(1),
            buyerName = reader.GetString(2)
        });
    }

    return Results.Ok(tickets);
}).RequireAuthorization();





app.MapGet("/events/{id}", (int id) =>
{
    using var connection = new SqliteConnection(Database.Path);
    connection.Open();

    var command = connection.CreateCommand();
    command.CommandText = "SELECT Id, Name, City, Price FROM Events WHERE Id = $id";
    command.Parameters.AddWithValue("$id", id);

    using var reader = command.ExecuteReader();
    if (!reader.Read())
    {
        return Results.NotFound();
    }

    return Results.Ok(new
    {
        Id = reader.GetInt32(0),
        Name = reader.GetString(1),
        City = reader.GetString(2),
        Price = reader.GetInt32(3)
    });
});
app.MapGet("/events/{id}/tickets", (int id) =>
{
    using var connection = new SqliteConnection(Database.Path);
    connection.Open();

    var command = connection.CreateCommand();
    command.CommandText = "SELECT COUNT(*) FROM Tickets WHERE EventId = $id";
    command.Parameters.AddWithValue("$id", id);

    var count = Convert.ToInt32(command.ExecuteScalar());
    return Results.Ok(new { EventId = id, TicketsSold = count });
});
app.Run();
