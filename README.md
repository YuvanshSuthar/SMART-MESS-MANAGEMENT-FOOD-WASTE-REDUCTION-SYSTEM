# Smart Mess Management

An ASP.NET Core MVC application for managing mess meals, attendance, feedback, ratings, and food waste.

## Requirements

- .NET 10 SDK

## Run locally

From the repository root, run:

```sh
dotnet run --project SmartMessManagement/SmartMessManagement.csproj
```

The app uses SQLite by default. It creates or updates its local database at `SmartMessManagement/smartmess.db`; that database is intentionally excluded from Git.
