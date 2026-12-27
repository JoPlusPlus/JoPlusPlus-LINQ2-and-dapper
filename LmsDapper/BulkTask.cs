using System.Data;
using ClosedXML.Excel;
using Dapper;
using Microsoft.Data.SqlClient;
using RepoDb;
namespace LmsDapper;

public static class BulkTask
{
    public static async Task B01(string connectionString)
    {
        Console.WriteLine("\n\n================= BULK TASK 1 =================\n\n");
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        var userIds = (await connection.QueryAsync<long>("SELECT TOP 50000 Id FROM [identity].Users ORDER BY Id;")).ToList();


        const string countSql = "SELECT COUNT(*) FROM operations.AuditLogs WHERE ActionCode = @ActionCode;";

        var before = await SqlMapper.ExecuteScalarAsync<int>(connection, countSql, new { ActionCode = "LOGIN" });


        var table = new DataTable();
        table.Columns.Add("OccurredAtUtc", typeof(DateTime));
        table.Columns.Add("ActorUserId", typeof(long));
        table.Columns.Add("ActionCode", typeof(string));
        table.Columns.Add("EntitySchema", typeof(string));
        table.Columns.Add("EntityName", typeof(string));
        table.Columns.Add("EntityKey", typeof(string));

        var start = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        for (var i = 0; i < 50_000; i++)
        {
            table.Rows.Add(start.AddMinutes(i), userIds[i], "LOGIN", "identity", "Users", userIds[i].ToString());
        }




        using var bulk = new SqlBulkCopy(connection)
        {
            DestinationTableName = "operations.AuditLogs",
            BatchSize = 5000,
            NotifyAfter = 5000
        };

        foreach (DataColumn column in table.Columns)
            bulk.ColumnMappings.Add(column.ColumnName, column.ColumnName);

        var batches = 0;
        bulk.SqlRowsCopied += (_, _) => batches++;

        await bulk.WriteToServerAsync(table);
        var after = await SqlMapper.ExecuteScalarAsync<int>(connection, countSql, new { ActionCode = "LOGIN" });


        Console.WriteLine($"LOGIN rows: {before:N0}");
        Console.WriteLine($"{table.Rows.Count:N0} rows copied in {batches} batches");
        Console.WriteLine($"LOGIN rows: {after:N0}");
    }
    public static async Task B02(string connectionString)
    {
        Console.WriteLine("\n\n================= BULK TASK 2 =================\n\n");

        GlobalConfiguration.Setup().UseSqlServer();

        var path = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "student-updates.xlsx"));

        using var workBook = new XLWorkbook(path);
        var range = workBook.Worksheet("Students").RangeUsed();
        if (range is null)
        {
            Console.WriteLine("The sheet is empty.");
            return;
        }

        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        var existing = (await SqlMapper.QueryAsync<string>(connection, "SELECT StudentNumber FROM [identity].StudentProfiles;"))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // one entry per student, so the last valid row wins
        var valid = new Dictionary<string, (decimal? Gpa, string? Phone)>(
            StringComparer.OrdinalIgnoreCase);
        int total = 0, unknown = 0, invalidGpa = 0, duplicates = 0;

        foreach (var row in range.RowsUsed().Skip(1))
        {
            total++;
            var rowNumber = row.RowNumber();
            var studentNumber = row.Cell(1).GetString().Trim();

            if (!existing.Contains(studentNumber))
            {
                unknown++;
                Console.WriteLine($"row {rowNumber} rejected: unknown student number");
                continue;
            }

            decimal? gpa = null;
            if (!string.IsNullOrWhiteSpace(row.Cell(2).GetString()))
            {
                if (!row.Cell(2).TryGetValue<decimal>(out var value) || value < 0 || value > 4)
                {
                    invalidGpa++;
                    Console.WriteLine($"row {rowNumber} rejected: invalid GPA");
                    continue;
                }
                gpa = value;
            }

            var phone = row.Cell(3).GetString().Trim();

            if (valid.ContainsKey(studentNumber)) duplicates++;
            valid[studentNumber] = (gpa, phone.Length == 0 ? null : phone);
        }

        // two tables, so an empty GPA never overwrites the current one
        var withGpa = new DataTable();
        withGpa.Columns.Add("StudentNumber", typeof(string));
        withGpa.Columns.Add("CurrentGpa", typeof(decimal));
        withGpa.Columns.Add("EmergencyContactPhone", typeof(string));

        var phoneOnly = new DataTable();
        phoneOnly.Columns.Add("StudentNumber", typeof(string));
        phoneOnly.Columns.Add("EmergencyContactPhone", typeof(string));

        foreach (var (number, data) in valid)
        {
            var phone = (object?)data.Phone ?? DBNull.Value;

            if (data.Gpa is decimal gpa)
                withGpa.Rows.Add(number, gpa, phone);
            else
                phoneOnly.Rows.Add(number, phone);
        }

        var updated = 0;
        using (var tx = connection.BeginTransaction())
        {
            if (withGpa.Rows.Count > 0)
                updated += await connection.BulkUpdateAsync("[identity].[StudentProfiles]",
                    withGpa, qualifiers: Field.From("StudentNumber"), transaction: tx);

            if (phoneOnly.Rows.Count > 0)
                updated += await connection.BulkUpdateAsync("[identity].[StudentProfiles]",
                    phoneOnly, qualifiers: Field.From("StudentNumber"), transaction: tx);

            tx.Commit();
        }

        void Print(string line, string value) => Console.WriteLine($"{line,-22}{value}");

        Console.WriteLine();
        Console.WriteLine("REGISTRAR");
        Print("Line", "Value");
        Print("Rows in file", $"{total:N0}");
        Print("Rejected", $"{unknown + invalidGpa} ({unknown} unknown student number, {invalidGpa} invalid GPA)");
        Print("Duplicates removed", $"{duplicates:N0}");
        Print("Sent to database", $"{valid.Count:N0}");
        Print("Updated in database", $"{updated:N0}");
    }
}
