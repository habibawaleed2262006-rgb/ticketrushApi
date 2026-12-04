# TicketRush API

A small ticket booking backend built with ASP.NET Core minimal API and SQLite.

## Endpoints

- GET /events : list all events
- GET /events/{id} : get one event (404 if not found)
- GET /events/{id}/tickets : buyer names for an event
- POST /tickets : book a ticket. Body: { "eventId": 2, "buyerName": "Nour" }
  - returns 400 if the name is empty or the event is sold out
  - returns 404 if the event does not exist

## Database

The app reads a local SQLite file at D:\ticketrush.db (path set in Program.cs).
The file is not in this repository.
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