using backend.ConsoleApp;
using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Circuforge.Backend.Tests.ConsoleTests;

[CollectionDefinition("Console prompt", DisableParallelization = true)]
public sealed class ConsolePromptCollection
{
}

[Collection("Console prompt")]
public sealed class ConsolePromptTests
{
    [Fact]
    public void NullableDecimal_reprompts_after_invalid_input()
    {
        WithConsoleInput(
            "not-a-number\n12.5\n",
            () => Assert.Equal(12.5m, ConsolePrompt.NullableDecimal("Latitude")));
    }

    [Fact]
    public void NullableDecimal_reprompts_when_value_is_out_of_range()
    {
        WithConsoleInput(
            "91\n45.5\n",
            () => Assert.Equal(
                45.5m,
                ConsolePrompt.NullableDecimal("Latitude", min: -90, max: 90)));
    }

    [Fact]
    public void Confirm_reprompts_until_answer_is_yes_or_no()
    {
        WithConsoleInput(
            "maybe\ny\n",
            () => Assert.True(ConsolePrompt.Confirm("Continue")));
    }

    [Fact]
    public void Menu_explains_navigation_and_reprompts_for_invalid_choices()
    {
        var selected = -1;
        var output = WithConsoleInputAndCapture(
            "9\n0\n",
            () => selected = ConsolePrompt.Menu(
                "ACTIONS",
                "Back",
                "Continue"));

        Assert.Equal(0, selected);
        Assert.Contains("0 selects \"Back\"", output);
        Assert.Contains("Enter one of the displayed option numbers.", output);
        Assert.Contains("  1. Continue", output);
    }

    [Fact]
    public void Anonymous_exit_returns_to_caller_without_reopening_the_menu()
    {
        using var services = new ServiceCollection()
            .AddLogging()
            .AddHttpContextAccessor()
            .BuildServiceProvider();

        var output = WithConsoleInputAndCapture(
            "0\n0\n",
            () => ConsoleApplication.RunAsync(services)
                .GetAwaiter()
                .GetResult());

        Assert.Equal(
            1,
            output.Split("CIRCUFORGE SERVICE CONSOLE").Length - 1);
    }

    [Fact]
    public void DateValue_requires_iso_format_and_respects_the_minimum()
    {
        WithConsoleInput(
            "11/30/2026\n2026-11-29\n2026-11-30\n",
            () => Assert.Equal(
                new DateTime(2026, 11, 30),
                ConsolePrompt.DateValue(
                    "Delivery date",
                    min: new DateTime(2026, 11, 30))));
    }

    [Fact]
    public void Error_hides_database_details_and_shows_support_reference()
    {
        var output = CaptureConsoleOutput(() =>
            ConsoleRenderer.Error(
                new DbUpdateException("Sensitive database connection details."),
                "a1b2c3d4"));

        Assert.Contains("database could not complete this request", output);
        Assert.Contains("reference a1b2c3d4", output);
        Assert.DoesNotContain("Sensitive database connection details", output);
    }

    [Fact]
    public void Error_explains_when_database_schema_is_missing_a_column()
    {
        var exception = new DbUpdateException(
            "Provider failure.",
            new PostgresException(
                "Missing column.",
                "ERROR",
                "ERROR",
                PostgresErrorCodes.UndefinedColumn));

        var output = CaptureConsoleOutput(() =>
            ConsoleRenderer.Error(exception));

        Assert.Contains("missing a required field", output);
        Assert.Contains("apply the pending database migrations", output);
        Assert.DoesNotContain("Missing column.", output);
    }

    [Fact]
    public void Error_preserves_actionable_user_facing_validation_messages()
    {
        var output = CaptureConsoleOutput(() =>
            ConsoleRenderer.Error(
                new InvalidOperationException("The passwords do not match.")));

        Assert.Contains("The passwords do not match.", output);
    }

    private static void WithConsoleInput(string input, Action action)
    {
        var originalInput = System.Console.In;
        var originalOutput = System.Console.Out;
        try
        {
            System.Console.SetIn(new StringReader(input));
            System.Console.SetOut(TextWriter.Null);
            action();
        }
        finally
        {
            System.Console.SetIn(originalInput);
            System.Console.SetOut(originalOutput);
        }
    }

    private static string CaptureConsoleOutput(Action action)
    {
        var originalOutput = System.Console.Out;
        using var output = new StringWriter();
        try
        {
            System.Console.SetOut(output);
            action();
            return output.ToString();
        }
        finally
        {
            System.Console.SetOut(originalOutput);
        }
    }

    private static string WithConsoleInputAndCapture(
        string input,
        Action action)
    {
        var originalInput = System.Console.In;
        var originalOutput = System.Console.Out;
        using var output = new StringWriter();
        try
        {
            System.Console.SetIn(new StringReader(input));
            System.Console.SetOut(output);
            action();
            return output.ToString();
        }
        finally
        {
            System.Console.SetIn(originalInput);
            System.Console.SetOut(originalOutput);
        }
    }
}
