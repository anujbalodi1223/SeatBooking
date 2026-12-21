# SeatBooking

[![CI](https://github.com/anujbalodi1223/SeatBooking/actions/workflows/ci.yml/badge.svg)](https://github.com/anujbalodi1223/SeatBooking/actions/workflows/ci.yml)
![.NET 8](https://img.shields.io/badge/.NET-8-512BD4)
![React 19](https://img.shields.io/badge/React-19-61DAFB)
![SQL Server](https://img.shields.io/badge/SQL%20Server-EF%20Core-CC2927)
![Docker](https://img.shields.io/badge/Docker-compose-2496ED)

Event ticketing app. Users pick seats on a seat map, the seats are held for 10 minutes while they pay with Razorpay, and they get a QR code ticket that is scanned at the entry. Two people can never end up with the same seat.

Built on the Visual Studio "React and ASP.NET Core" template: `SeatBooking.Server` (Web API) and `seatbooking.client` (React + Vite). Running the server also starts the React dev server.

## Screenshots

![Intro screen](docs/intro.png)

| Events | Seat map |
|---|---|
| ![Events](docs/events.png) | ![Seat map](docs/seat-map.png) |

| Ticket with QR code | Admin dashboard |
|---|---|
| ![Ticket](docs/ticket.png) | ![Dashboard](docs/dashboard.png) |

## Tech

- ASP.NET Core Web API (.NET 8)
- JWT authentication
- Entity Framework Core + SQL Server
- Background services (hold expiry, email queue with `Channel<T>`)
- Razorpay payments (orders, signature check, refunds)
- React + Vite, React Router, Axios
- Hooks: useState, useEffect, useReducer, useMemo, useCallback, useRef, useContext, useDeferredValue, useTransition, useId, custom hooks (useFetch, useLocalStorage)
- QR codes (`qrcode`) and camera scanning (`jsqr`)
- React.memo, Context API, React.lazy + Suspense, error boundary, portals, React Router (protected routes, URL search params)

## Features

**Booking**
- Seat categories per event (e.g. VIP / Gold / Silver) with their own price and rows
- Seats are held for 10 minutes at checkout, with a countdown. A background service puts expired holds back on sale
- Optimistic concurrency (EF Core `RowVersion`) so a seat can't be held or booked twice
- If someone takes your seat first, the seat map reloads and flashes the seat you lost
- Cancel up to 2 hours before the event, seats go back on sale and Razorpay payments are refunded

**Payments**
- Razorpay checkout: the server creates the order and verifies the payment signature before confirming
- If the browser never reports back after paying, the server asks Razorpay whether the order was paid and confirms the booking. Paid holds that expire are refunded automatically
- Demo mode when no Razorpay keys are set, so the app works out of the box

**Tickets and entry**
- QR code on every ticket. The code is signed (HMAC), so a ticket can't be faked by guessing a booking reference
- Admin check-in page: scan with the camera or type the code. A ticket works once, a second scan shows "already checked in"

**Admin**
- Dashboard: revenue, tickets sold, check-ins, revenue per day (last 14 days), revenue per category, sales per event
- Create and edit events with an image, categories and seat layout

**Other**
- Register / login with JWT (roles: User, Admin), users only see their own bookings
- Forgot password: a one-time reset link valid for 30 minutes. Only a SHA-256 hash of the token is stored, the response never says whether an email has an account, and the endpoints are rate limited per IP
- Confirmation, cancellation and password emails, sent from a background queue
- Global exception handler returning ProblemDetails
- Swagger with Bearer token support

## Running locally

Needs Visual Studio 2022, SQL Server LocalDB and Node.js (v20.19+ or 22+).

1. Open `SeatBooking.sln`, set `SeatBooking.Server` as startup project
2. Press F5

On first run in Development the app applies migrations, creates an admin account, adds two sample events, runs `npm install` for the React app and starts it.

- App: http://localhost:5173
- API / Swagger: http://localhost:5005/swagger
- Admin login (dev): `admin@seatbooking.dev` / `Admin@123`

The JWT and ticket keys in `appsettings.Development.json` are only for local use. Set real ones with user secrets or environment variables (`Jwt__Key`, `Tickets__Key`).

### Razorpay (optional)

Without keys the checkout runs in demo mode. To take test payments, create a free Razorpay account, switch to Test Mode, generate API keys and add them:

```
dotnet user-secrets set "Razorpay:KeyId" "rzp_test_..." --project src/SeatBooking.Server
dotnet user-secrets set "Razorpay:KeySecret" "..." --project src/SeatBooking.Server
```

In test mode, pay with UPI ID `success@razorpay` or one of the [Razorpay test cards](https://razorpay.com/docs/payments/payments/test-card-details/). No real money moves.

### Email (optional)

Without SMTP settings, emails are saved as `.eml` files in `src/SeatBooking.Server/emails` (open them with Outlook or any mail app). To send real emails with Gmail, turn on 2-step verification, create an App Password and set:

```
dotnet user-secrets set "Email:Host" "smtp.gmail.com" --project src/SeatBooking.Server
dotnet user-secrets set "Email:UserName" "you@gmail.com" --project src/SeatBooking.Server
dotnet user-secrets set "Email:Password" "<app password>" --project src/SeatBooking.Server
dotnet user-secrets set "Email:From" "you@gmail.com" --project src/SeatBooking.Server
```

## Running with Docker

Needs [Docker Desktop](https://www.docker.com/products/docker-desktop/). This starts the app and a SQL Server container,
creates the database and seeds the demo data.

```bash
cp .env.example .env      # then fill in SQL_PASSWORD, JWT_KEY and TICKETS_KEY
docker compose up --build
```

Open http://localhost:8080 and log in as `admin@seatbooking.dev` / `Admin@123`.
Stop with `Ctrl+C`; `docker compose down -v` also deletes the database.

## Project structure

```
src/
  SeatBooking.Domain          entities and enums
  SeatBooking.Application     DTOs, service interfaces, exceptions
  SeatBooking.Infrastructure  EF Core, services, Razorpay, email, background jobs
  SeatBooking.Server          API controllers, JWT setup, startup, exception handler
  seatbooking.client          React app (Vite)
tests/
  SeatBooking.Tests           xUnit tests for booking, payment, cancel, check-in and ticket codes
```

## Tests

```bash
dotnet test
```

The booking tests run `BookingService` against the EF Core in-memory database with a fake
payment gateway and email queue, so they need no SQL Server, Razorpay account or SMTP server.
They cover seat holds and conflicts, expired holds, Razorpay signature checks, refunds,
the payment status sync, cancellation rules and ticket check-in.

## Planned

- Live seat updates with SignalR
