## Entity Framework Core Migrations Guide
What is a Migration?
A migration in Entity Framework Core (EF Core) is a way to keep the database schema synchronized with the application's C# models and DbContext.

Instead of manually writing SQL scripts every time a model changes, EF Core can automatically generate the required database changes and apply them to PostgreSQL.


Why Do We Need Migrations?
Migrations provide several benefits:

Maintain database schema version history.
Automatically create and update tables.
Create relationships, indexes, and constraints.
Keep database changes under source control.
Eliminate the need to manually write SQL scripts.
Ensure consistency between development, testing, and production environments.
Project Configuration
For this project, all tables must be created under the PostgreSQL dev schema instead of the default public schema.

## The following configuration was added to ApplicationDbContext:
```
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.HasDefaultSchema("dev");

    base.OnModelCreating(modelBuilder);

    modelBuilder.ApplyConfigurationsFromAssembly(
        typeof(ApplicationDbContext).Assembly);
}

```
What Does This Do?
modelBuilder.HasDefaultSchema("dev");
sets the default schema for all entities managed by Entity Framework.


## After creating or updating entities, generate a migration using:
```
dotnet ef migrations add InitialCreate

```

## Applying the Migration
```

dotnet ef database update

```
This command:

Creates the dev schema if it does not exist.
Creates all tables defined in the models.
Creates indexes, relationships, and constraints.
Updates the __EFMigrationsHistory table.

## Removing the Latest Migration

## If a migration was created by mistake and has not been applied to the database, it can be removed using:
```
dotnet ef migrations remove

```
This removes:

Migration file
Designer file
Snapshot updates
Reverting All Applied Migrations
## To roll back all applied migrations and return the database to its initial state:

```

dotnet ef database update 0

```
This command reverses all migrations tracked by EF Core.

## Migration Workflow Followed in This Project
1. Configure Default Schema
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.HasDefaultSchema("dev");

    base.OnModelCreating(modelBuilder);

    modelBuilder.ApplyConfigurationsFromAssembly(
        typeof(ApplicationDbContext).Assembly);
}
2. Create Migration
dotnet ef migrations add InitialCreate
3. Apply Migration
dotnet ef database update
4. Remove Migration (If Required)
dotnet ef migrations remove
5. Roll Back All Migrations (If Required)
dotnet ef database update 0
Common Commands
Command	Purpose
dotnet ef migrations add InitialCreate	Create a new migration
dotnet ef database update	Apply migrations to database
dotnet ef migrations remove	Remove the latest migration
dotnet ef database update 0	Roll back all migrations
dotnet ef migrations list	List all migrations
dotnet ef migrations script	Generate SQL script from migrations