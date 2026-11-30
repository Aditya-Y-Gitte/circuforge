using backend.ConsoleApp.Prompts;

namespace backend.ConsoleApp.Rendering;

public static class ConsoleListBrowser
{
    public static async Task BrowseAsync<T>(
        string title,
        IReadOnlyList<T> items,
        Func<T, string> searchableText,
        Action<T, int> renderItem,
        Func<T, Task>? openItemAsync = null,
        int initialPageSize = 10,
        IReadOnlyList<string>? tableHeaders = null,
        Func<T, int, IReadOnlyList<string>>? tableRow = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(searchableText);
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
            var filtered = string.IsNullOrWhiteSpace(searchTerm)
                ? items
                : items
                    .Where(item => searchableText(item).Contains(
                        searchTerm,
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();
            var totalPages = Math.Max(
                1,
                (int)Math.Ceiling(filtered.Count / (double)pageSize));
            pageNumber = Math.Clamp(pageNumber, 1, totalPages);
            var currentItems = filtered
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ConsoleRenderer.Header(title);
            if (currentItems.Count == 0)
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
                        currentItems
                            .Select((item, index) => tableRow(item, index + 1))
                            .ToList());
                }
                else
                {
                    for (var index = 0; index < currentItems.Count; index++)
                    {
                        renderItem(currentItems[index], index + 1);
                    }
                }
            }

            System.Console.WriteLine(
                $"\nPage {pageNumber} of {totalPages} | " +
                $"{filtered.Count} record(s) | {pageSize} per page");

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

            if (pageNumber < totalPages)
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
            options.Add(("Search this list", () =>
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

            if (openItemAsync is not null && currentItems.Count > 0)
            {
                options.Add(("Open a record", async () =>
                {
                    var selected = ConsolePrompt.IntValue(
                        $"Record number (1-{currentItems.Count})",
                        min: 1,
                        max: currentItems.Count);
                    await openItemAsync(currentItems[selected - 1]);
                }));
            }

            var selection = ConsolePrompt.Menu(
                "LIST ACTIONS",
                options.Select(option => option.Label).ToArray());
            if (selection == 0) return;
            await options[selection].Action();
        }
    }
}
