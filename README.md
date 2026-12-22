# DriveNow: Car Rental Management System

[![CI](https://github.com/CL-14/DriveNow/actions/workflows/ci.yml/badge.svg)](https://github.com/CL-14/DriveNow/actions/workflows/ci.yml)

**Live demo: [drivenow.velvetlogic.dev](https://drivenow.velvetlogic.dev)** (one-click sign-in, made-up data that resets every night)

A full-stack .NET 10 application for car rental staff: manage the fleet, take bookings without
double-booking a car, and see what is out on rental today. A **Blazor** front end talks to an
**ASP.NET Core REST API** backed by **EF Core and SQLite**.

I have worked in the car rental industry for around three years, which is why I chose to take this project
further. It started as a college assignment (a front end for a shared API). I then built its own API and
database, moved the business rules to the server, and added tests, CI and Docker.

![Dashboard](docs/screenshots/dashboard.png)

| Cars | Bookings |
| --- | --- |
| ![Cars](docs/screenshots/cars.png) | ![Bookings](docs/screenshots/bookings.png) |
| **New booking, with a clash warning** | **Login** |
| ![New booking](docs/screenshots/new-booking.png) | ![Login](docs/screenshots/login.png) |

## Run it

**With Docker:**

```bash
git clone https://github.com/CL-14/DriveNow.git
cd DriveNow
docker compose up --build
```

Open <http://localhost:8080>.

**With the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)**, in two terminals:

```bash
dotnet run --project src/DriveNow.Api    # http://localhost:5200
dotnet run --project src/DriveNow.Web    # http://localhost:5116  <- open this one
```

The database is created and filled with made-up demo data on first run. No keys or accounts are needed.

| Username | Password | Role |
| --- | --- | --- |
| `admin` | `Admin123!` | Admin: everything, including deleting cars and bookings |
| `staff` | `Staff123!` | Staff: view, add and edit |

To start again with fresh data, run `docker compose down --volumes`, or delete `src/DriveNow.Api/drivenow.db`.

## Features

- **Dashboard** with fleet and booking figures, and the rentals in progress
- **Cars**: search, filter by availability, add, edit, delete
- **Bookings**: search, filter by status, create with a cost estimate and a live clash warning, delete
- **Locations**: search branches and see their active bookings
- **Sign-in with roles**, and a return to the requested page afterwards
- Loading, empty and error states throughout, with retry when the API can't be reached

## Architecture

```mermaid
flowchart LR
    Browser <-->|SignalR| Web["DriveNow.Web<br/>Blazor Server"]
    Web -->|"REST + JWT"| Api["DriveNow.Api<br/>ASP.NET Core"]
    Api -->|EF Core| DB[(SQLite)]
```

```text
src/DriveNow.Api/      Controllers, EF Core model and migrations, demo data, token service
src/DriveNow.Web/      Blazor pages and components, typed API clients, auth state
tests/DriveNow.Api.Tests/   Integration tests that run the real API
```

### API

| Endpoint | Methods | Who |
| --- | --- | --- |
| `/api/auth/login` | POST | Anyone |
| `/api/cars`, `/api/cars/{id}` | GET, POST, PUT | Signed in |
| `/api/cars/{id}` | DELETE | Admin |
| `/api/bookings`, `/api/bookings/{id}` | GET, POST | Signed in |
| `/api/bookings/{id}` | DELETE | Admin |
| `/api/locations`, `/api/locations/{id}` | GET | Signed in |

## Business rules

All of these are enforced by the API. The front end checks some of them too, but only to give faster feedback.

| Rule | Response |
| --- | --- |
| A car can't have overlapping bookings. Back-to-back bookings are fine. | 409 |
| A car withdrawn by staff can't be booked. | 409 |
| Registration numbers are unique, ignoring case and surrounding spaces. | 409 |
| A car with bookings in progress or upcoming can't be deleted. | 409 |
| Bookings can't start in the past, and must end after they start. | 400 |
| Only admins can delete. | 403 |

## Design decisions

- **No double bookings, even at the same instant.** Checking for a clash and then saving leaves a gap in which
  a second request can slip through. The API does both inside one transaction that holds SQLite's write lock.
  A test sends ten identical bookings at once and expects exactly one to succeed.
- **Closed by default.** Every API endpoint needs a signed-in user unless it opts out, so a new endpoint can't
  be left open by accident. Hiding the *Delete* button is only for convenience; the API checks the role.
- **No secrets to manage.** Passwords are stored hashed. The key that signs tokens is generated when the API
  starts, unless `Jwt:Key` is set. Restarting the API therefore signs everyone out, and the front end sends
  them back to the login page.
- **Errors are values.** API clients return an `ApiResult<T>` with either data or a message for the user, so
  pages never handle exceptions or status codes.

## Tests

```bash
dotnet test
```

31 tests run the real API against a throwaway SQLite database, signing in through the real login endpoint.
They cover the business rules above, access by role, password storage and simultaneous bookings.
CI also builds the containers, starts them and checks that the app loads.

## Known limitations

- There are only the two demo accounts: no user management, and no lockout after repeated failed sign-ins.
- SQLite allows one write at a time. That suits a demo or a single branch; a larger system would need a
  server database and a different way to lock bookings.
- Deleting a car also deletes its completed bookings.
