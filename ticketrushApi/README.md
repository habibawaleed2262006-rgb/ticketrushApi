
# TicketRush API
Live demo: https://ticketrush-api.runasp.net/events

A small ticket booking backend built with ASP.NET Core minimal API and SQLite.

## Endpoints

- GET /events : list all events
- GET /events/{id} : get one event (404 if not found)
- GET /events/{id}/tickets : number of tickets sold for an event (no buyer names)
- POST /tickets : book a ticket. Body: { "eventId": 2, "buyerName": "Nour" }
  - returns 400 if the name is empty or the event is sold out
  - returns 404 if the event does not exist

## Database

The app reads a SQLite file. The path comes from the DB_PATH environment variable (default: D:\ticketrush.db), set in Database.cs.
The database file is not in this repository. Create the tables with schema.sql.

Tables:
- Events: id, Name, city, price, Capacity
- Tickets:Id, EventId, BuyerName, UserEmail
- Users: Id, Email, PasswordHash

## Run

Open the project in Visual Studio and press the green https button.

## Authentication

- `POST /register`: body `{ "email": "...", "password": "..." }`. Stores the user with a BCrypt-hashed password.
- `POST /login`: same body. Returns `{ "token": "..." }`, a JWT valid for 1 hour.
- `POST /tickets` requires the header `Authorization: Bearer <token>`. Without it, it returns 401.
- `GET /tickets/mine` requires the header `Authorization: Bearer <token>`. It returns only the tickets booked by the logged-in user.