using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Admin.IndustryApproval;
using backend.DTOs.Admin.Sector;
using backend.DTOs.Admin.Unit;
using backend.DTOs.Admin.WasteCategory;
using backend.DTOs.Roles;
using backend.DTOs.Users;
using backend.Modules.Identity;
using backend.Services.Admin;
using backend.Services.Roles;
using backend.Services.Users;
using Microsoft.Extensions.DependencyInjection;

namespace backend.ConsoleApp.Modules;

public sealed class AdminConsoleModule
{
    private readonly IServiceProvider _services;

    public AdminConsoleModule(IServiceProvider services)
    {
        _services = services
            ?? throw new ArgumentNullException(nameof(services));
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            ConsoleRenderer.Header("PLATFORM ADMINISTRATION");
            var selection = ConsolePrompt.Menu(
                "ADMIN MODULES",
                "Back",
                "User management",
                "Roles",
                "Sectors",
                "Units",
                "Waste categories",
                "Industry approval queue");

            switch (selection)
            {
                case 0:
                    return;
                case 1:
                    await RunUsersAsync(cancellationToken);
                    break;
                case 2:
                    await RunRolesAsync(cancellationToken);
                    break;
                case 3:
                    await RunSectorsAsync();
                    break;
                case 4:
                    await RunUnitsAsync();
                    break;
                case 5:
                    await RunWasteCategoriesAsync();
                    break;
                case 6:
                    await RunIndustryApprovalsAsync();
                    break;
            }
        }
    }

    private async Task RunIndustryApprovalsAsync()
    {
        using var scope = _services.CreateScope();
        var service =
            scope.ServiceProvider.GetRequiredService<IIndustryApprovalService>();

        while (true)
        {
            var pending = await ConsoleRenderer.WithLoadingAsync(
                "Loading pending industries",
                service.GetPendingIndustriesAsync);
            ConsoleRenderer.Header("INDUSTRY APPROVAL QUEUE");
            System.Console.WriteLine(
                "Direct industry approval is retired. Use the Government registration-application review workflow to approve applications.");

            if (pending.Count == 0)
            {
                System.Console.WriteLine("\nNo pending industries.");
            }
            else
            {
                for (var index = 0; index < pending.Count; index++)
                {
                    var industry = pending[index];
                    System.Console.WriteLine(
                        $"{index + 1}. {industry.CompanyName} | " +
                        $"{industry.RegistrationId} | {industry.Status}");
                }
            }

            var options = new List<string> { "Back", "Refresh" };
            options.AddRange(pending.Select(industry =>
                $"{industry.CompanyName} ({industry.RegistrationId})"));
            var selection = ConsolePrompt.Menu(
                "INDUSTRY APPROVAL ACTIONS",
                options.ToArray());

            if (selection == 0) return;
            if (selection == 1) continue;

            await OpenPendingIndustryAsync(
                pending[selection - 2],
                service);
        }
    }

    private static async Task OpenPendingIndustryAsync(
        PendingIndustryResponse industry,
        IIndustryApprovalService service)
    {
        var detail = await ConsoleRenderer.WithLoadingAsync(
            "Loading industry details",
            () => service.GetIndustryDetailsAsync(industry.IndustryId));
        ConsoleRenderer.Header("INDUSTRY DETAILS");
        System.Console.WriteLine($"Company          : {detail.CompanyName}");
        System.Console.WriteLine($"Registration ID  : {detail.RegistrationId}");
        System.Console.WriteLine($"GSTIN            : {detail.GSTIN}");
        System.Console.WriteLine($"CIN              : {detail.CIN}");
        System.Console.WriteLine($"Email            : {detail.Email}");
        System.Console.WriteLine($"Registered address: {detail.RegisteredAddress}");
        System.Console.WriteLine($"Sector           : {detail.SectorName}");
        System.Console.WriteLine($"Status           : {detail.Status}");
        System.Console.WriteLine($"Industry ID      : {detail.IndustryId}");
        System.Console.WriteLine(
            "\nApproval is performed through registration-application review; this legacy endpoint cannot approve.");

        var selection = ConsolePrompt.Menu(
            "INDUSTRY ACTIONS",
            "Back",
            "Reject industry");
        if (selection != 1) return;

        var reason = ConsolePrompt.Required("Rejection reason");
        if (!ConsolePrompt.Confirm("Reject this industry", false)) return;

        await ConsoleRenderer.WithLoadingAsync(
            "Rejecting industry",
            () => service.RejectIndustryAsync(detail.IndustryId, reason));
        ConsoleRenderer.Success("Industry rejected.");
        ConsoleRenderer.Pause();
    }

    private async Task RunUsersAsync(CancellationToken cancellationToken)
    {
        using var scope = _services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserService>();
        var roles = scope.ServiceProvider.GetRequiredService<IRoleService>();

        while (true)
        {
            ConsoleRenderer.Header("USER MANAGEMENT");
            var selection = ConsolePrompt.Menu(
                "USER ACTIONS",
                "Back",
                "Browse users",
                "Create user");

            if (selection == 0) return;
            if (selection == 2)
            {
                await CreateUserAsync(users, roles, cancellationToken);
                continue;
            }

            await ConsolePageBrowser.BrowseAsync(
                "USERS",
                request => users.GetAllAsync(request, cancellationToken),
                (user, index) =>
                {
                    System.Console.WriteLine(
                        $"{index}. {user.FirstName} {user.LastName} | {user.Email} | " +
                        $"{(user.IsActive ? "Active" : "Inactive")} | " +
                        $"{string.Join(", ", user.Roles)}");
                    System.Console.WriteLine($"   ID: {user.Id}");
                },
                user => OpenUserAsync(user.Id, users, roles, cancellationToken));
        }
    }

    private static async Task CreateUserAsync(
        IUserService users,
        IRoleService roles,
        CancellationToken cancellationToken)
    {
        var availableRoles = await ConsoleRenderer.WithLoadingAsync(
            "Loading assignable roles",
            () => roles.GetAllAsync(cancellationToken));
        var selectedRole = SelectRole(
            availableRoles
                .Where(role =>
                    role.IsActive &&
                    AuthRoles.IsSupported(role.Name))
                .ToList(),
            "INITIAL ROLE");
        if (selectedRole is null) return;

        var requiresIndustry = selectedRole.Name.Equals(
            AuthRoles.IndustryAdmin,
            StringComparison.OrdinalIgnoreCase);

        ConsoleRenderer.Header("CREATE USER");
        System.Console.WriteLine(
            "The API creates an unknown random password and returns a one-time reset code.");

        var request = new CreateUserDto
        {
            FirstName = ConsolePrompt.Required("First name"),
            LastName = ConsolePrompt.Required("Last name"),
            Email = ConsolePrompt.RequiredEmail("Email"),
            Phone = EmptyToNull(ConsolePrompt.OptionalPhone("Phone")),
            RoleId = selectedRole.Id,
            IndustryId = requiresIndustry
                ? ConsolePrompt.GuidValue("Organization ID")
                : ConsolePrompt.OptionalGuid("Organization ID")
        };

        if (!ConsolePrompt.Confirm("Create this user", false)) return;

        var created = await ConsoleRenderer.WithLoadingAsync(
            "Creating user",
            () => users.CreateAsync(request, cancellationToken));

        ConsoleRenderer.Success(
            $"Created {created.User.FirstName} {created.User.LastName} ({created.User.Email}).");
        System.Console.WriteLine(
            "\nONE-TIME PASSWORD RESET CODE — show this only once.");
        System.Console.WriteLine(created.ResetCode);
        System.Console.WriteLine(
            "Verify the recipient independently and deliver this code through a trusted channel. " +
            "It is not saved by the console.");
        System.Console.WriteLine(
            $"Expires: {created.ResetCodeExpiresAt.ToLocalTime():g}");
        ConsoleRenderer.Pause();
    }

    private static async Task OpenUserAsync(
        Guid userId,
        IUserService users,
        IRoleService roles,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            var user = await ConsoleRenderer.WithLoadingAsync(
                "Loading user details",
                () => users.GetByIdAsync(userId, cancellationToken));

            ConsoleRenderer.Header("USER DETAILS");
            RenderUser(user);
            var selection = ConsolePrompt.Menu(
                "USER ACTIONS",
                "Back",
                "Update profile",
                user.IsActive ? "Deactivate account" : "Activate account",
                "Assign role",
                "Remove role");

            switch (selection)
            {
                case 0:
                    return;
                case 1:
                    await UpdateUserAsync(user, users, cancellationToken);
                    break;
                case 2:
                    if (ConsolePrompt.Confirm(
                            user.IsActive
                                ? "Deactivate this account"
                                : "Activate this account",
                            false))
                    {
                        await ConsoleRenderer.WithLoadingAsync(
                            "Updating account status",
                            () => users.UpdateStatusAsync(
                                user.Id,
                                new UpdateUserStatusDto
                                {
                                    IsActive = !user.IsActive
                                },
                                cancellationToken));
                        ConsoleRenderer.Success("Account status updated.");
                        ConsoleRenderer.Pause();
                    }

                    break;
                case 3:
                    await ChangeUserRoleAsync(
                        user,
                        users,
                        roles,
                        assign: true,
                        cancellationToken);
                    break;
                case 4:
                    await ChangeUserRoleAsync(
                        user,
                        users,
                        roles,
                        assign: false,
                        cancellationToken);
                    break;
            }
        }
    }

    private static async Task UpdateUserAsync(
        UserDetailsDto user,
        IUserService users,
        CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header("UPDATE USER");
        var request = new UpdateUserDto
        {
            FirstName = ConsolePrompt.Optional("First name", user.FirstName),
            LastName = ConsolePrompt.Optional("Last name", user.LastName),
            Phone = EmptyToNull(ConsolePrompt.OptionalPhone("Phone", user.Phone)),
            ProfileImageUrl = EmptyToNull(
                ConsolePrompt.OptionalUrl("Profile image URL", user.ProfileImageUrl)),
            IndustryId = ConsolePrompt.OptionalGuid(
                "Organization ID",
                user.IndustryId)
        };

        if (!ConsolePrompt.Confirm("Save user changes", false)) return;

        await ConsoleRenderer.WithLoadingAsync(
            "Updating user",
            () => users.UpdateAsync(user.Id, request, cancellationToken));
        ConsoleRenderer.Success("User profile updated.");
        ConsoleRenderer.Pause();
    }

    private static async Task ChangeUserRoleAsync(
        UserDetailsDto user,
        IUserService users,
        IRoleService roles,
        bool assign,
        CancellationToken cancellationToken)
    {
        var allRoles = await ConsoleRenderer.WithLoadingAsync(
            "Loading roles",
            () => roles.GetAllAsync(cancellationToken));
        var selectableRoles = assign
            ? allRoles
                .Where(role => role.IsActive && !user.Roles.Contains(role.Name))
                .ToList()
            : allRoles
                .Where(role => user.Roles.Contains(role.Name))
                .ToList();

        if (selectableRoles.Count == 0)
        {
            ConsoleRenderer.Success(
                assign
                    ? "This user already has every active role."
                    : "This user has no removable roles.");
            ConsoleRenderer.Pause();
            return;
        }

        var selectedRole = SelectRole(
            selectableRoles,
            assign ? "ASSIGN ROLE" : "REMOVE ROLE");
        if (selectedRole is null) return;

        var verb = assign ? "assign" : "remove";
        if (!ConsolePrompt.Confirm(
                $"{char.ToUpperInvariant(verb[0]) + verb[1..]} role {selectedRole.DisplayName}",
                false))
        {
            return;
        }

        await ConsoleRenderer.WithLoadingAsync(
            assign ? "Assigning role" : "Removing role",
            () => assign
                ? users.AssignRoleAsync(user.Id, selectedRole.Id, cancellationToken)
                : users.RemoveRoleAsync(user.Id, selectedRole.Id, cancellationToken));
        ConsoleRenderer.Success(
            assign
                ? "Role assigned."
                : "Role removed.");
        ConsoleRenderer.Pause();
    }

    private async Task RunRolesAsync(CancellationToken cancellationToken)
    {
        using var scope = _services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<IRoleService>();

        while (true)
        {
            var allRoles = await ConsoleRenderer.WithLoadingAsync(
                "Loading roles",
                () => roles.GetAllAsync(cancellationToken));
            ConsoleRenderer.Header("ROLES");
            System.Console.WriteLine(
                "Custom roles do not grant permissions unless an authorization policy is configured.");

            var options = new List<string> { "Back", "Create role" };
            options.AddRange(allRoles.Select(role =>
                $"{role.DisplayName} ({role.Name}) — {(role.IsActive ? "Active" : "Inactive")}"));

            var selection = ConsolePrompt.Menu("ROLE MANAGEMENT", options.ToArray());
            if (selection == 0) return;
            if (selection == 1)
            {
                await CreateRoleAsync(roles, cancellationToken);
                continue;
            }

            await OpenRoleAsync(
                allRoles[selection - 2],
                roles,
                cancellationToken);
        }
    }

    private static async Task OpenRoleAsync(
        RoleDto role,
        IRoleService roles,
        CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header("ROLE DETAILS");
        System.Console.WriteLine($"Name        : {role.Name}");
        System.Console.WriteLine($"Display name: {role.DisplayName}");
        System.Console.WriteLine($"Description : {role.Description ?? "-"}");
        System.Console.WriteLine($"Status      : {(role.IsActive ? "Active" : "Inactive")}");

        if (IsSystemRole(role.Name))
        {
            System.Console.WriteLine("\nBuilt-in roles are read-only.");
            ConsoleRenderer.Pause();
            return;
        }

        var selection = ConsolePrompt.Menu(
            "ROLE ACTIONS",
            "Back",
            "Update role",
            role.IsActive ? "Deactivate role" : "Activate role");
        if (selection == 1)
        {
            await UpdateRoleAsync(role, roles, cancellationToken);
        }
        else if (selection == 2 &&
                 ConsolePrompt.Confirm(
                     role.IsActive ? "Deactivate this role" : "Activate this role",
                     false))
        {
            await ConsoleRenderer.WithLoadingAsync(
                "Updating role status",
                () => roles.UpdateStatusAsync(
                    role.Id,
                    new UpdateRoleStatusDto { IsActive = !role.IsActive },
                    cancellationToken));
            ConsoleRenderer.Success("Role status updated.");
            ConsoleRenderer.Pause();
        }
    }

    private static async Task CreateRoleAsync(
        IRoleService roles,
        CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header("CREATE ROLE");
        System.Console.WriteLine(
            "A custom role does not grant application permissions by itself.");
        var request = ReadRoleFields();
        if (!ConsolePrompt.Confirm("Create this role", false)) return;

        var created = await ConsoleRenderer.WithLoadingAsync(
            "Creating role",
            () => roles.CreateAsync(request, cancellationToken));
        ConsoleRenderer.Success($"Created role {created.DisplayName}.");
        ConsoleRenderer.Pause();
    }

    private static async Task UpdateRoleAsync(
        RoleDto role,
        IRoleService roles,
        CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header("UPDATE ROLE");
        var request = ReadRoleFields(role);
        if (!ConsolePrompt.Confirm("Save role changes", false)) return;

        await ConsoleRenderer.WithLoadingAsync(
            "Updating role",
            () => roles.UpdateAsync(role.Id, request, cancellationToken));
        ConsoleRenderer.Success("Role updated.");
        ConsoleRenderer.Pause();
    }

    private static CreateRoleDto ReadRoleFields(RoleDto? current = null)
    {
        var nameLabel = "Internal name (uppercase, e.g. OPERATIONS_VIEWER)";
        var displayNameLabel = "Display name";

        return new CreateRoleDto
        {
            Name = (current is null
                ? ConsolePrompt.Required(nameLabel)
                : ConsolePrompt.Optional(nameLabel, current.Name))
                .ToUpperInvariant(),
            DisplayName = current is null
                ? ConsolePrompt.Required(displayNameLabel)
                : ConsolePrompt.Optional(displayNameLabel, current.DisplayName),
            Description = EmptyToNull(
                ConsolePrompt.Optional("Description", current?.Description))
        };
    }

    private async Task RunSectorsAsync()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ISectorService>();

        await RunCatalogAsync(
            "SECTORS",
            () => service.GetAllAsync(),
            sector => $"{sector.Name} ({sector.Id})",
            (sector, index) => System.Console.WriteLine(
                $"{index}. {sector.Name} | {sector.Description ?? "-"} | {sector.Id}"),
            async () =>
            {
                var request = new CreateSectorRequest
                {
                    Name = ConsolePrompt.Required("Sector name"),
                    Description = EmptyToNull(ConsolePrompt.Optional("Description"))
                };
                if (!ConsolePrompt.Confirm("Create sector", false)) return;
                await ConsoleRenderer.WithLoadingAsync(
                    "Creating sector",
                    () => service.CreateAsync(request));
                ConsoleRenderer.Success("Sector created.");
                ConsoleRenderer.Pause();
            },
            async sector =>
            {
                var request = new UpdateSectorRequest
                {
                    Name = ConsolePrompt.Optional("Sector name", sector.Name),
                    Description = EmptyToNull(
                        ConsolePrompt.Optional("Description", sector.Description))
                };
                if (!ConsolePrompt.Confirm("Save sector changes", false)) return;
                await ConsoleRenderer.WithLoadingAsync(
                    "Updating sector",
                    () => service.UpdateAsync(sector.Id, request));
                ConsoleRenderer.Success("Sector updated.");
                ConsoleRenderer.Pause();
            },
            async sector =>
            {
                if (!ConsolePrompt.Confirm(
                        $"Delete sector '{sector.Name}'",
                        false)) return;
                await ConsoleRenderer.WithLoadingAsync(
                    "Deleting sector",
                    () => service.DeleteAsync(sector.Id));
                ConsoleRenderer.Success("Sector deleted.");
                ConsoleRenderer.Pause();
            },
            tableHeaders: ["#", "Name", "Description", "ID"],
            tableRow: (sector, index) => [
                index.ToString(),
                sector.Name,
                sector.Description ?? "-",
                sector.Id.ToString()]);
    }

    private async Task RunUnitsAsync()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IUnitService>();

        await RunCatalogAsync(
            "UNITS",
            () => service.GetAllAsync(),
            unit => $"{unit.Code} — {unit.Name}",
            (unit, index) => System.Console.WriteLine(
                $"{index}. {unit.Code} | {unit.Name} | {unit.Symbol ?? "-"} | {unit.Id}"),
            async () =>
            {
                var request = new CreateUnitRequest
                {
                    Code = ConsolePrompt.Required("Unit code"),
                    Name = ConsolePrompt.Required("Unit name"),
                    Symbol = EmptyToNull(ConsolePrompt.Optional("Symbol"))
                };
                if (!ConsolePrompt.Confirm("Create unit", false)) return;
                await ConsoleRenderer.WithLoadingAsync(
                    "Creating unit",
                    () => service.CreateAsync(request));
                ConsoleRenderer.Success("Unit created.");
                ConsoleRenderer.Pause();
            },
            async unit =>
            {
                var request = new UpdateUnitRequest
                {
                    Code = ConsolePrompt.Optional("Unit code", unit.Code),
                    Name = ConsolePrompt.Optional("Unit name", unit.Name),
                    Symbol = EmptyToNull(ConsolePrompt.Optional("Symbol", unit.Symbol))
                };
                if (!ConsolePrompt.Confirm("Save unit changes", false)) return;
                await ConsoleRenderer.WithLoadingAsync(
                    "Updating unit",
                    () => service.UpdateAsync(unit.Id, request));
                ConsoleRenderer.Success("Unit updated.");
                ConsoleRenderer.Pause();
            },
            async unit =>
            {
                if (!ConsolePrompt.Confirm(
                        $"Delete unit '{unit.Code}'",
                        false)) return;
                await ConsoleRenderer.WithLoadingAsync(
                    "Deleting unit",
                    () => service.DeleteAsync(unit.Id));
                ConsoleRenderer.Success("Unit deleted.");
                ConsoleRenderer.Pause();
            },
            tableHeaders: ["#", "Code", "Name", "Symbol", "ID"],
            tableRow: (unit, index) => [
                index.ToString(),
                unit.Code,
                unit.Name,
                unit.Symbol ?? "-",
                unit.Id.ToString()]);
    }

    private async Task RunWasteCategoriesAsync()
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IWasteCategoryService>();

        await RunCatalogAsync(
            "WASTE CATEGORIES",
            () => service.GetAllAsync(),
            category => $"{category.Name} ({category.Id})",
            (category, index) => System.Console.WriteLine(
                $"{index}. {category.Name} | {category.Description ?? "-"} | {category.Id}"),
            async () =>
            {
                var request = new CreateWasteCategoryRequest
                {
                    Name = ConsolePrompt.Required("Category name"),
                    Description = EmptyToNull(ConsolePrompt.Optional("Description"))
                };
                if (!ConsolePrompt.Confirm("Create waste category", false)) return;
                await ConsoleRenderer.WithLoadingAsync(
                    "Creating waste category",
                    () => service.CreateAsync(request));
                ConsoleRenderer.Success("Waste category created.");
                ConsoleRenderer.Pause();
            },
            async category =>
            {
                var request = new UpdateWasteCategoryRequest
                {
                    Name = ConsolePrompt.Optional("Category name", category.Name),
                    Description = EmptyToNull(
                        ConsolePrompt.Optional("Description", category.Description))
                };
                if (!ConsolePrompt.Confirm("Save category changes", false)) return;
                await ConsoleRenderer.WithLoadingAsync(
                    "Updating waste category",
                    () => service.UpdateAsync(category.Id, request));
                ConsoleRenderer.Success("Waste category updated.");
                ConsoleRenderer.Pause();
            },
            async category =>
            {
                if (!ConsolePrompt.Confirm(
                        $"Delete waste category '{category.Name}'",
                        false)) return;
                await ConsoleRenderer.WithLoadingAsync(
                    "Deleting waste category",
                    () => service.DeleteAsync(category.Id));
                ConsoleRenderer.Success("Waste category deleted.");
                ConsoleRenderer.Pause();
            },
            tableHeaders: ["#", "Name", "Description", "ID"],
            tableRow: (category, index) => [
                index.ToString(),
                category.Name,
                category.Description ?? "-",
                category.Id.ToString()]);
    }

    private static async Task RunCatalogAsync<T>(
        string title,
        Func<Task<List<T>>> loadAsync,
        Func<T, string> optionLabel,
        Action<T, int> renderItem,
        Func<Task> createAsync,
        Func<T, Task> updateAsync,
        Func<T, Task> deleteAsync,
        IReadOnlyList<string>? tableHeaders = null,
        Func<T, int, IReadOnlyList<string>>? tableRow = null)
    {
        while (true)
        {
            var items = await ConsoleRenderer.WithLoadingAsync(
                $"Loading {title.ToLowerInvariant()}",
                loadAsync);
            ConsoleRenderer.Header(title);
            if (items.Count == 0)
            {
                System.Console.WriteLine("No records found.");
            }
            else
            {
                if (tableHeaders is not null && tableRow is not null)
                {
                    ConsoleRenderer.Table(
                        tableHeaders,
                        items
                            .Select((item, index) => tableRow(item, index + 1))
                            .ToList());
                }
                else
                {
                    for (var index = 0; index < items.Count; index++)
                    {
                        renderItem(items[index], index + 1);
                    }
                }
            }

            var options = new List<string> { "Back", "Create new" };
            options.AddRange(items.Select(optionLabel));
            var selection = ConsolePrompt.Menu(
                $"{title} ACTIONS",
                options.ToArray());

            if (selection == 0) return;
            if (selection == 1)
            {
                await createAsync();
                continue;
            }

            var selectedItem = items[selection - 2];
            var action = ConsolePrompt.Menu(
                optionLabel(selectedItem),
                "Back",
                "Edit",
                "Delete");
            if (action == 1)
            {
                await updateAsync(selectedItem);
            }
            else if (action == 2)
            {
                await deleteAsync(selectedItem);
            }
        }
    }

    private static RoleDto? SelectRole(
        IReadOnlyList<RoleDto> availableRoles,
        string title)
    {
        if (availableRoles.Count == 0)
        {
            ConsoleRenderer.Success("There are no roles available for this action.");
            ConsoleRenderer.Pause();
            return null;
        }

        var options = new List<string> { "Cancel" };
        options.AddRange(availableRoles.Select(role =>
            $"{role.DisplayName} ({role.Name})"));
        var selection = ConsolePrompt.Menu(title, options.ToArray());
        return selection == 0 ? null : availableRoles[selection - 1];
    }

    private static void RenderUser(UserDetailsDto user)
    {
        System.Console.WriteLine($"Name          : {user.FirstName} {user.LastName}");
        System.Console.WriteLine($"Email         : {user.Email}");
        System.Console.WriteLine($"Phone         : {user.Phone ?? "-"}");
        System.Console.WriteLine($"Organization  : {user.IndustryName ?? user.IndustryId?.ToString() ?? "-"}");
        System.Console.WriteLine($"Roles         : {string.Join(", ", user.Roles)}");
        System.Console.WriteLine($"Status        : {(user.IsActive ? "Active" : "Inactive")}");
        System.Console.WriteLine($"Email verified: {(user.EmailVerified ? "Yes" : "No")}");
        System.Console.WriteLine($"Last login    : {user.LastLoginAt?.ToLocalTime().ToString("g") ?? "-"}");
        System.Console.WriteLine($"Created       : {user.CreatedAt.ToLocalTime():g}");
        System.Console.WriteLine($"User ID       : {user.Id}");
    }

    private static bool IsSystemRole(string roleName) =>
        AuthRoles.IsSupported(roleName);

    private static string? EmptyToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
