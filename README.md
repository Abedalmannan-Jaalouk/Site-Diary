\# SiteDiary



SiteDiary is a construction site daily reporting and issue tracking web application built with \*\*ASP.NET Core (.NET 10)\*\*, \*\*Entity Framework Core (SQL Server)\*\*, and \*\*React 19 (TypeScript, Vite, Bootstrap 5)\*\*.



\## Documentation

\- \*\*PRD:\*\* \[Product Requirements Document](https://app.notion.com/p/PRD-41d3fca60a7280bc8d6eccf0117810d4?source=copy\_link)

\- \*\*TDD:\*\* Technical Design Document (v1.0)



\## Prerequisites

\- \[.NET 10 SDK](https://dotnet.microsoft.com/)

\- SQL Server (Express or LocalDB)

\- \[Node.js](https://nodejs.org/) (LTS)



\## Local Setup \& Running



\### 1. Backend Secrets (Never commit secrets to Git)

Configure the database connection string and seed passwords using .NET User Secrets:

```bash

cd backend/SiteDiary.Api

dotnet user-secrets init

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\\\\mssqllocaldb;Database=SiteDiaryDb;Trusted\_Connection=True;"

dotnet user-secrets set "Seed:EngineerPassword" "<password>"

dotnet user-secrets set "Seed:ManagerPassword" "<password>"

