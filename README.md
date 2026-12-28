# Restaurant Reservation Application 🍽️

A **restaurant reservation system** built with **ASP.NET Core 10 Web API**, **ASP.NET Core 10 MVC** and **Entity Framework Core 10**.

- Guests can book a table without an account
- Registered users can see and cancel their own reservations
- Admins manage tables, menus, users and reservations
- Admins and members get real-time notifications

```mermaid
flowchart LR
    Browser --> Web[MVC app]
    Web -->|HTTP + JWT| Api[Web API]
    Api -->|SignalR| Browser
    Api --> Db[(PostgreSQL)]
    Api --> Cache[(Redis or memory)]
    Api --> Queue[RabbitMQ] --> Consumer[Email consumer]
```

---

## Core Features

### User Management 👤

- Registration and login with **ASP.NET Core Identity**
- Two roles: `Admin` and `Customer`
- The API issues a **JWT** on login. The MVC app keeps it in the server session, so it never reaches the browser.

---

### Reservation System 📅

- Booking for registered users and for guests
- A reservation is `Pending`, `Confirmed` or `Outdated` (set once its time has passed)
- The API picks the smallest free table that fits the party and checks the date, hour and number of guests
- **No double booking:** each reservation takes a row in `ReservedSlots`, which has a unique index on table and hour. When two requests want the same table at the same moment, the database accepts one and the other tries the next free table. Tests send concurrent requests to a real PostgreSQL to check this.

---

### Admin Panel 🔧

- Dashboard with today's reservations, pending and confirmed reservations, and the number of users
- Confirm reservations, take a confirmation back, delete them, and filter them by status
- List and delete users, grant and revoke the admin role
- Manage tables, menus, foods and drinks
- The API checks the admin role on every admin endpoint

---

### Real-time Notifications (SignalR)

- Admins see new and cancelled reservations without refreshing the page
- Members are notified when an admin changes the status of their reservation, and only the owner gets the message
- Both hubs require a login. The browser connects with a one-minute token that works only for notifications.

---

### Caching

- The food, drink and menu lists are cached through `IDistributedCache`, in Redis or in memory
- Changing one of them removes its cached list

---

### Async Messaging (RabbitMQ)

- Creating a reservation or changing its status puts an email message on the `email_notifications` queue
- A background service in the API reads the queue. It does not send real emails: it logs them, and admins can list them at `/api/emaillogs`.

---

## Tech Stack 💻

### Backend

- **.NET 10**
- **ASP.NET Core 10 (Web API and MVC)**
- **Entity Framework Core 10**
- **ASP.NET Core Identity** (roles, users)
- **JWT Bearer Authentication**
- **PostgreSQL**
- **SignalR** for real-time communication
- **Redis** for distributed caching (optional)
- **RabbitMQ** for messaging (optional)
- **xUnit, Moq and Testcontainers** for tests

### Frontend

- Razor views (MVC)
- Bootstrap 5
- Font Awesome
- HTML5, CSS3, JavaScript

---

## Getting Started

You need the .NET 10 SDK (or newer, with the .NET 10 runtime) and Docker. Redis and RabbitMQ are optional.

```bash
git clone https://github.com/OkanKoca/RestaurantReservationApp.git
cd RestaurantReservationApp
docker compose up -d --wait
dotnet dev-certs https --trust
dotnet run --project restaurant_reservation --launch-profile https
```

In a second terminal:

```bash
dotnet run --project restaurant_reservation_system --launch-profile https
```

- Web app: https://localhost:7100
- API (Swagger): https://localhost:7284/swagger

On the first run the API creates the database schema and adds sample tables, menus and a demo admin. The demo login is under `SeedAdmin` in `restaurant_reservation/appsettings.Development.json`.

- **PostgreSQL:** `compose.yaml` starts it on port 5435, with a password that is only meant for local development. To use another server, change `ConnectionStrings:Restaurant`.
- **Tests:** `dotnet test` starts its own temporary PostgreSQL, so Docker has to be running.
- **Redis:** without a connection string the API caches in memory. To use Redis, set `ConnectionStrings:Redis` (for example `localhost:6379`).
- **RabbitMQ:** the API connects to `localhost:5672`. If it is not running, reservations still work but email messages are not queued.
