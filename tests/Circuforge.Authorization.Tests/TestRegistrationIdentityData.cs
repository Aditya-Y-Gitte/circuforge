namespace Circuforge.Authorization.Tests;

internal static class TestRegistrationIdentityData
{
    private static int _sequence = Random.Shared.Next(0, 9000);

    public static string CreateGstin()
    {
        var panNumber = Interlocked.Increment(ref _sequence) % 10_000;
        var pan = $"ABCDE{panNumber:D4}F";
        return $"27{pan}1Z5";
    }

    public static string CreateCin()
    {
        var registrationNumber = Interlocked.Increment(ref _sequence) % 1_000_000;
        return $"U12345MH2020PLC{registrationNumber:D6}";
    }
}
