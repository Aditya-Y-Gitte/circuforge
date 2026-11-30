using backend.ConsoleApp.Prompts;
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
}
