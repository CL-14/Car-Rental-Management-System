# DriveNow

DriveNow is a car rental management system for rental staff, built as a **Blazor Web App (.NET 10)** with Bootstrap. Staff sign in to manage the fleet, create and cancel customer bookings, browse rental branches and see live figures on a dashboard. All data comes from three external REST APIs.

![Dashboard](docs/screenshots/dashboard.png)

## Features

- **Authentication**: login and logout with a custom `AuthenticationStateProvider`, hardcoded staff accounts and encrypted session storage. Every page except login is protected, and the user is sent back to the page they asked for after signing in.
- **Role-based actions**: `Admin` users can delete cars and bookings; `Staff` users can view, add and edit.
- **Dashboard**: Total Cars, Available Cars, Active Bookings and Total Locations, shown with reusable `DashboardCard`s, plus a list of bookings in progress. The figures refresh automatically when cars or bookings change.
- **Cars**: list, search, *Available only* filter, add, edit and delete, with full validation.
- **Bookings**: list, search, status filter (in progress / upcoming / completed), create and delete. Shows an estimated cost and warns about date clashes before the booking is submitted.
- **Locations** (read-only): list, search by branch, city or county, and a details page.
- **Error handling**: loading spinners, friendly API error messages with retry buttons, empty-state messages and validation messages. The app keeps working when an API call fails.
- **Responsive layout** using Bootstrap's grid, with a collapsible sidebar on small screens.

## Business Rules

| Area | Rule |
| --- | --- |
| Cars | Registration number required, 5–20 characters and unique (case-insensitive) |
| Cars | Make and Model required, max 50 characters; Year 1990–2035; Daily rate 1–1000; Fuel type required, max 20 characters |
| Cars | A car with active (in progress or upcoming) bookings cannot be deleted: **409 Conflict** |
| Cars | A car shows as **On rental** (unavailable) while a booking is in progress and becomes available again once the booking ends or is deleted |
| Bookings | Customer name required, max 100 characters; car must exist; start date not in the past; end date after start date |
| Bookings | A car cannot have overlapping bookings: **409 Conflict** |
| Locations | Read-only, with no create, edit or delete |

Rules are checked in the browser (Data Annotations with `EditForm`, `DataAnnotationsValidator` and `ValidationMessage`) and again in the services before any request is sent to the API.

## Tech

- .NET 10, Blazor Web App (Interactive Server render mode)
- Bootstrap 5 and Bootstrap Icons
- `HttpClient` typed clients for REST API consumption
- `ProtectedSessionStorage` for the user session

## APIs

| API | Endpoint | Used for |
| --- | --- | --- |
| Cars | `https://egolance.com/api/cars` | Full CRUD |
| Bookings | `https://egolance.com/api/bookings` | List, details, create, delete |
| Locations | `https://egolance.com/api/locations` | Read-only list and details |

The base URL is set in `appsettings.json` under `Api:BaseUrl`.

**Notes on the live API:**

- Bookings use `pickupDate` and `returnDate`; these map to `StartDate` and `EndDate` in the `Booking` model. Each booking also has a `locationId`.
- Locations expose `branchName`, `city` and `county`; `branchName` maps to `Name` in the `Location` model.
- `GET /api/locations/{id}` currently returns 404, so `LocationService` falls back to looking the location up in the full list.

## Project Structure

```text
Components/
  Layout/        MainLayout (login guard + top bar), LoginLayout, NavMenu
  Pages/         Dashboard, Cars, CarEdit, Bookings, BookingCreate, Locations, LocationDetails, Login, Logout
  Shared/        AppAlert, SearchBox, ConfirmDeleteModal, DashboardCard, LoadingSpinner,
                 EmptyState, CarForm, BookingStatusBadge, RedirectToLogin
Models/          Car, Booking, Location, LoginModel, UserSession
Services/        ApiServiceBase, ApiResult, CarService, BookingService, LocationService, AppState
  Auth/          AuthService, DriveNowAuthStateProvider
```

- **Services** handle all API communication through `ApiServiceBase`. Each call returns an `ApiResult<T>` (success flag, data, error message, status code), so components never deal with raw exceptions.
- **AppState** is a scoped state container. Services raise `OnChange` after any create, update or delete, and the dashboard listens to it to refresh. AppState also carries one-off success messages between pages.
- **Reusable components** take input through `[Parameter]`s and report events through `EventCallback`s (e.g. `CarForm`'s `OnValidSubmit` and `OnCancel`, and `SearchBox`'s two-way binding).

## Setup Instructions

**Requirements:** [.NET 10 SDK](https://dotnet.microsoft.com/download) and internet access, since the APIs are remote.

```bash
git clone <repository-url>
cd <repository-folder>
dotnet run
```

Open the URL printed in the terminal (e.g. `http://localhost:5xxx`).

**Demo accounts:**

| Username | Password | Role |
| --- | --- | --- |
| `admin` | `Admin123!` | Admin (can delete) |
| `staff` | `Staff123!` | Staff |

## Screenshots

| Login | Dashboard |
| --- | --- |
| ![Login](docs/screenshots/login.png) | ![Dashboard](docs/screenshots/dashboard.png) |

| Cars | Bookings |
| --- | --- |
| ![Cars](docs/screenshots/cars.png) | ![Bookings](docs/screenshots/bookings.png) |

| New Booking (clash warning) | Locations |
| --- | --- |
| ![New booking](docs/screenshots/new-booking.png) | ![Locations](docs/screenshots/locations.png) |

## Author

- **Name:** Antonio Cruel
- **Student ID:** 75203
- **Module:** Full Stack Development 1
- **GitHub:** [CL-14](https://github.com/CL-14)
