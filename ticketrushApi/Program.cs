using Microsoft.Data.Sqlite;
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
string dbpath = "Data source=D:\\ticketrush.db";
app.MapGet("/events", () =>
{
    var events = new List<object>();
    using var connection = new SqliteConnection(dbpath);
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
    app.MapPost("/tickets", (TicketRequest request) =>
    {
        if (string.IsNullOrWhiteSpace(request.BuyerName))
        {
            return Results.BadRequest("Buyer name is required");
        }

        using var connection = new SqliteConnection(dbpath);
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
        insert.CommandText = "INSERT INTO Tickets (EventId, BuyerName) VALUES ($eventId, $buyerName)";
        insert.Parameters.AddWithValue("$eventId", request.EventId);
        insert.Parameters.AddWithValue("$buyerName", request.BuyerName);
        insert.ExecuteNonQuery();

        return Results.Ok("Ticket booked");
    });

   
        
    

app.MapGet("/events/{id}", (int id) =>
{
    using var connection = new SqliteConnection(dbpath);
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
    var buyers = new List<string>();
    using var connection = new SqliteConnection(dbpath);
    connection.Open();

    var command = connection.CreateCommand();
    command.CommandText = "SELECT BuyerName FROM Tickets WHERE EventId = $id";
    command.Parameters.AddWithValue("$id", id);

    using var reader = command.ExecuteReader();
    while (reader.Read())
    {
        buyers.Add(reader.GetString(0));
    }

    return buyers;
});
app.Run();
record TicketRequest(int EventId, string BuyerName);