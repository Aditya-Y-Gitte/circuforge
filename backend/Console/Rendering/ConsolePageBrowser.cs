using backend.ConsoleApp.Prompts;
using backend.DTOs.Common;

namespace backend.ConsoleApp.Rendering;

public static class ConsolePageBrowser
{
    public static async Task BrowseCursorAsync<T>(
        string title,
        Func<PaginationRequestDto, Task<IReadOnlyList<T>>> fetchPageAsync,
        Action<T, int> renderItem,
        Func<T, Task>? openItemAsync = null,
        int initialPageSize = 10,
        IReadOnlyList<string>? tableHeaders = null,
        Func<T, int, IReadOnlyList<string>>? tableRow = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(fetchPageAsync);
        ArgumentNullException.ThrowIfNull(renderItem);
        if (initialPageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(initialPageSize));
        }

        var pageNumber = 1;
        var pageSize = initialPageSize;
        string? searchTerm = null;

        while (true)
        {
            var items = await ConsoleRenderer.WithLoadingAsync(
                $"Loading {title.ToLowerInvariant()}",
                () => fetchPageAsync(new PaginationRequestDto
                {
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    SearchTerm = searchTerm
                }));

            ConsoleRenderer.Header(title);
            if (items.Count == 0)
            {
                System.Console.WriteLine(
                    pageNumber == 1
                        ? "No records found."
                        : "No more records are available on this page.");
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

            System.Console.WriteLine(
                $"\nPage {pageNumber} | showing {items.Count} record(s) | " +
                $"{pageSize} per page");

            var options = new List<(string Label, Func<Task> Action)>
            {
                ("Back", () => Task.CompletedTask)
            };
            if (pageNumber > 1)
            {
                options.Add(("Previous page", () =>
                {
                    pageNumber--;
                    return Task.CompletedTask;
                }));
            }

            if (items.Count == pageSize)
            {
                options.Add(("Next page", () =>
                {
                    pageNumber++;
                    return Task.CompletedTask;
                }));
            }

            options.Add(("Change page size", () =>
            {
                pageSize = ConsolePrompt.IntValue(
                    "Page size (1-100)",
                    pageSize,
                    1,
                    100);
                pageNumber = 1;
                return Task.CompletedTask;
            }));
            options.Add(("Search", () =>
            {
                searchTerm = ConsolePrompt.Optional("Search term");
                pageNumber = 1;
                return Task.CompletedTask;
            }));
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                options.Add(("Clear search", () =>
                {
                    searchTerm = null;
                    pageNumber = 1;
                    return Task.CompletedTask;
                }));
            }

            if (openItemAsync is not null && items.Count > 0)
            {
                options.Add(("Open a record", async () =>
                {
                    var selected = ConsolePrompt.IntValue(
                        $"Record number (1-{items.Count})",
                        min: 1,
                        max: items.Count);
                    await openItemAsync(items[selected - 1]);
                }));
            }

            var selection = ConsolePrompt.Menu(
                "PAGE ACTIONS",
                options.Select(option => option.Label).ToArray());
            if (selection == 0) return;
            await options[selection].Action();
        }
    }

    public static async Task BrowseAsync<T>(
        string title,
        Func<PaginationRequestDto, Task<PaginationResponseDto<T>>> fetchPageAsync,
        Action<T, int> renderItem,
        Func<T, Task>? openItemAsync = null,
        int initialPageSize = 10,
        IReadOnlyList<string>? tableHeaders = null,
        Func<T, int, IReadOnlyList<string>>? tableRow = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(fetchPageAsync);
        ArgumentNullException.ThrowIfNull(renderItem);
        if (initialPageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(initialPageSize));
        }

        var pageNumber = 1;
        var pageSize = initialPageSize;
        string? searchTerm = null;

        while (true)
        {
            var response = await ConsoleRenderer.WithLoadingAsync(
                $"Loading {title.ToLowerInvariant()}",
                () => fetchPageAsync(new PaginationRequestDto
                {
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    SearchTerm = searchTerm
                }));

            ConsoleRenderer.Header(title);
            if (response.Items.Count == 0)
            {
                System.Console.WriteLine(
                    string.IsNullOrWhiteSpace(searchTerm)
                        ? "No records found."
                        : $"No records found for \"{searchTerm}\".");
            }
            else
            {
                if (tableHeaders is not null && tableRow is not null)
                {
                    ConsoleRenderer.Table(
                        tableHeaders,
                        response.Items
                            .Select((item, index) => tableRow(item, index + 1))
                            .ToList());
                }
                else
                {
                    for (var index = 0; index < response.Items.Count; index++)
                    {
                        renderItem(response.Items[index], index + 1);
                    }
                }
            }

            System.Console.WriteLine(
                $"\nPage {response.PageNumber} of {response.TotalPages} " +
                $"| {response.TotalRecords} record(s) | {response.PageSize} per page");

            var options = new List<(string Label, Func<Task> Action)>
            {
                ("Back", () => Task.CompletedTask)
            };

            if (response.HasPreviousPage)
            {
                options.Add(("Previous page", () =>
                {
                    pageNumber--;
                    return Task.CompletedTask;
                }));
            }

            if (response.HasNextPage)
            {
                options.Add(("Next page", () =>
                {
                    pageNumber++;
                    return Task.CompletedTask;
                }));
            }

            options.Add(("Change page size", () =>
            {
                pageSize = ConsolePrompt.IntValue(
                    "Page size (1-100)",
                    pageSize,
                    1,
                    100);
                pageNumber = 1;
                return Task.CompletedTask;
            }));

            options.Add(("Search", () =>
            {
                searchTerm = ConsolePrompt.Optional("Search term");
                pageNumber = 1;
                return Task.CompletedTask;
            }));

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                options.Add(("Clear search", () =>
                {
                    searchTerm = null;
                    pageNumber = 1;
                    return Task.CompletedTask;
                }));
            }

            if (openItemAsync is not null && response.Items.Count > 0)
            {
                options.Add(("Open a record", async () =>
                {
                    var selected = ConsolePrompt.IntValue(
                        $"Record number (1-{response.Items.Count})",
                        min: 1,
                        max: response.Items.Count);
                    await openItemAsync(response.Items[selected - 1]);
                }));
            }

            var selection = ConsolePrompt.Menu(
                "PAGE ACTIONS",
                options.Select(option => option.Label).ToArray());
            if (selection == 0)
            {
                return;
            }

            await options[selection].Action();
        }
    }
}
