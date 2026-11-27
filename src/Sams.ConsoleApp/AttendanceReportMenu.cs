using System.Globalization;
using System.Text;
using Sams.Core;

namespace Sams.ConsoleApp;

internal sealed class AttendanceReportMenu(AttendanceReportService reports)
{
    private static readonly string[] Headers =
        ["Matric number", "Student", "Department", "Level", "Course", "Lecturer", "Present", "Dates", "Attendance"];

    public void Run(SignedInUser admin)
    {
        // format a single set of rows and keep it for export while the report is open
        var rows = reports.GetSummary(admin).Select(FormatRow).ToArray();
        Console.WriteLine("\nAttendance report");
        if (rows.Length == 0)
        {
            Console.WriteLine("There are no students with matching course assignments.");
            return;
        }

        PrintTable(rows);
        while (true)
        {
            // keep the report choices in the same layout as the main menus
            Console.WriteLine("\n1. Export CSV\n0. Back");
            Console.Write("Choose an option: ");
            switch (Console.ReadLine()?.Trim())
            {
                case null:
                case "0":
                    return;
                case "1":
                    Export(rows);
                    break;
                default:
                    Console.WriteLine("Enter 1 to export or 0 to go back.");
                    break;
            }
        }
    }

    private static string[] FormatRow(AttendanceReportRow row) =>
    [
        // use one department casing for both the console and the csv
        row.MatricNumber, row.StudentName, row.Department.ToLowerInvariant(), row.Level.ToString(CultureInfo.InvariantCulture),
        row.Course, row.Lecturer, row.PresentDays.ToString(CultureInfo.InvariantCulture),
        row.RecordedDates.ToString(CultureInfo.InvariantCulture),
        row.Percentage is { } percent ? percent.ToString("0.##", CultureInfo.InvariantCulture) + "%" : "N/A"
    ];

    private static void PrintTable(IReadOnlyList<string[]> rows)
    {
        // size each column using both the header and the results
        var widths = Headers.Select(header => header.Length).ToArray();
        foreach (var row in rows)
        {
            for (var i = 0; i < widths.Length; i++)
            {
                widths[i] = Math.Max(widths[i], row[i].Length);
            }
        }

        string Line(string[] fields) => string.Join(" | ", fields.Select((field, i) => field.PadRight(widths[i])));

        Console.WriteLine(Line(Headers));
        Console.WriteLine(string.Join("-+-", widths.Select(width => new string('-', width))));
        foreach (var row in rows)
        {
            Console.WriteLine(Line(row));
        }
    }

    private static void Export(IReadOnlyList<string[]> rows)
    {
        Console.Write("CSV file path (blank to go back): ");
        var input = Console.ReadLine()?.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(input)) return;

        try
        {
            var path = Path.GetFullPath(Path.HasExtension(input) ? input : input + ".csv");
            var tempPath = Path.Combine(Path.GetDirectoryName(path)!, Path.GetRandomFileName());
            // finish writing the file before publishing it and keep existing exports intact
            using (var stream = new FileStream(tempPath, FileMode.CreateNew))
            {
                try
                {
                    using (var writer = new StreamWriter(stream, new UTF8Encoding(true), leaveOpen: true))
                    {
                        writer.WriteLine(CsvLine(Headers));
                        foreach (var row in rows)
                        {
                            writer.WriteLine(CsvLine(row));
                        }
                    }

                    stream.Dispose();
                    File.Move(tempPath, path);
                }
                finally
                {
                    stream.Dispose();
                    File.Delete(tempPath);
                }
            }
            Console.WriteLine($"Report exported to {path}");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Console.WriteLine("Could not export the report. Check the folder and choose an unused file name.");
        }
    }

    // quote fields and double embedded quotes so commas in names stay in one column
    private static string CsvLine(IEnumerable<string> fields) =>
        string.Join(",", fields.Select(field => "\"" + field.Replace("\"", "\"\"") + "\""));
}
