# Cinema Ticket Reservation System

A server-rendered cinema ticket reservation system built with ASP.NET Core MVC and Entity Framework Core.

The application allows users to register, manage their profiles, browse movie screenings, view seat availability, and reserve or release seats. Administrators can manage users and screenings.

## Features

- User registration and profile management
- Administrator user management
- Cinema and screening management
- Seat availability visualization
- Seat reservation and cancellation
- Protection against concurrent reservations of the same seat
- Concurrency handling when editing user accounts
- Session-based authentication
- Password hashing with BCrypt
- Relational database persistence using Entity Framework Core

## Tech Stack

- **C#**
- **ASP.NET Core MVC**
- **Entity Framework Core**
- **MySQL**
- **Razor Views**
- **Tailwind CSS**
- **BCrypt**
- **HTML/CSS**

## Architecture

The application follows the MVC pattern:

- **Models** — application entities and data models
- **Views** — server-rendered Razor views
- **Controllers** — request handling and application logic
- **Data** — Entity Framework Core database context

## Concurrency Handling

The application implements optimistic concurrency control for both seat reservations and user management.

### Seat Reservations

Seat reservations are protected against concurrent booking attempts using a unique database constraint on the combination of screening, row, and seat.

If multiple users attempt to reserve the same seat concurrently, the database allows only one reservation. A failed database update is caught and handled so the user is informed that the seat is no longer available.

### User Management

User profile editing uses Entity Framework Core's optimistic concurrency mechanism with a `RowVersion` concurrency token.

When a user opens the edit form, the current row version is stored with the submitted data. When the update is saved, Entity Framework Core compares this original version with the current database version.

If another user has modified the same account in the meantime, the versions no longer match and `DbUpdateConcurrencyException` is raised. The application catches the exception, reloads the current record, and asks the user to review the changes and try again.

## Running Locally

### Requirements

- .NET SDK
- MySQL

### Setup

1. Clone the repository:

```bash
git clone https://github.com/markztmr/cinema-ticket-system-mvc.git
cd cinema-ticket-system-mvc
```
2. Configure the MySQL connection string.

3. Make sure MySQL is running.

4. Run the application:

```bash
dotnet run
```

5. Open the HTTPS address shown in the terminal.

## Project Context

This project was developed as part of university coursework focused on web application development, database integration, and concurrent operations.
