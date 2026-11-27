namespace Sams.ConsoleApp;

internal static class ConsoleInput
{
    public static bool AddAnother(string recordName)
    {
        // enter opens a fresh form and n goes back to the menu
        while (true)
        {
            Console.Write($"Add another {recordName}? (Y/n): ");
            switch (Console.ReadLine()?.Trim().ToLowerInvariant())
            {
                case "" or "y" or "yes":
                    return true;
                case null or "n" or "no":
                    return false;
                default:
                    Console.WriteLine($"Press Enter to add another {recordName} or type n to go back.");
                    break;
            }
        }
    }
}
