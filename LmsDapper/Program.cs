using System.Data;
using System.Diagnostics;
using ClosedXML.Excel;
using Dapper;

using LmsDapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
//using RepoDb;


var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json")
    .Build();


var connectionString = configuration.GetConnectionString("DefaultConnection");
if(configuration is null || connectionString is null)
    throw new InvalidOperationException("Failed to retrieve connection string.");

using var connection = new SqlConnection(connectionString);


// ================================================================================================ //

await D01();
await D02();
await D03();
await D04();
await D05();
await D06();
await D07();
await D08();
await D09();
await D10();
await D11();
await D12();


// Part C · Bulk Jobs #1
// B01

await BulkTask.B01(connectionString);


// B02
await BulkTask.B02(connectionString);



async Task D01()
{
    var parameters = new DynamicParameters();
    string? departmentCode = "CS";
    string? titleText = "data";
    decimal? minHours = 3;

    string sql = "SELECT TOP(10) c.Code, c.Title, c.CreditHours, d.Name as DepartmentName " +
        "FROM academic.Courses as c INNER JOIN academic.departments as d on c.departmentId = d.Id " +
        "WHERE 1 = 1";

    if (!string.IsNullOrEmpty(departmentCode))
    {
        sql += " AND d.Code = @DepartmentCode";
        parameters.Add("@DepartmentCode", departmentCode);
    }
    if (!string.IsNullOrEmpty(titleText))
    {
        sql += " AND c.Title LIKE @TitleText";
        parameters.Add("@TitleText", $"%{titleText}%");
    }
    if (minHours != null)
    {
        sql += " AND c.CreditHours >= @MinHours";
        parameters.Add("@MinHours", minHours);
    }
    var coursesWithFilters = await connection.QueryAsync<CourseRow>(sql, parameters);
    minHours = null; departmentCode = null; titleText = null;
    sql = "SELECT TOP(10) c.Code, c.Title, c.CreditHours, d.Name as DepartmentName " +
    "FROM academic.Courses as c INNER JOIN academic.departments as d on c.departmentId = d.Id " +
    "WHERE 1 = 1";

    if (!string.IsNullOrEmpty(departmentCode))
    {
        sql += " AND d.Code = @DepartmentCode";
        parameters.Add("@DepartmentCode", departmentCode);
    }
    if (!string.IsNullOrEmpty(titleText))
    {
        sql += " AND c.Title LIKE @TitleText";
        parameters.Add("@TitleText", $"%{titleText}%");
    }
    if (minHours != null)
    {
        sql += " AND c.CreditHours >= @MinHours";
        parameters.Add("@MinHours", minHours);
    }
    var coursesWithoutFilters = await connection.QueryAsync<CourseRow>(sql, parameters);

    Console.WriteLine("============ Q01 =============");
    Console.WriteLine($"Total rows withFilters = {coursesWithFilters.Count()}");
    foreach (var c in coursesWithFilters)
    {
        Console.WriteLine($"Code: {c.Code}, Title: {c.Title}, Credit Hours: {c.CreditHours}, Department: {c.DepartmentName}");
    }
    Console.WriteLine($"Total rows withoutFilters = {coursesWithoutFilters.Count()}");
    foreach (var c in coursesWithoutFilters)
    {
        Console.WriteLine($"Code: {c.Code}, Title: {c.Title}, Credit Hours: {c.CreditHours}, Department: {c.DepartmentName}");
    }

}

async Task D02()
{
    string? email = "finance.office@northbridge.edu";

    string sql = "SELECT Id, FirstName, Status FROM [identity].Users where 1=1";
    var parameters = new DynamicParameters();

    if (!string.IsNullOrEmpty(email))
    {
        sql += " AND Email = @Email";
        parameters.Add("@Email", email);
    }
    var misseduser = await connection.QuerySingleOrDefaultAsync<LoginUser>(sql, parameters);

    Console.WriteLine("============ Q02 =============");

    if (misseduser is null) Console.WriteLine("wrong e-mail or password");
    else Console.WriteLine($"Welcome {misseduser.FirstName}");


    email = "ghost@simulation.academy";

    sql = "SELECT Id, FirstName, Status FROM [identity].Users where 1=1";

    if (!string.IsNullOrEmpty(email))
    {
        sql += " AND Email = @Email";
        parameters.Add("@Email", email);
    }
    var foundUser = await connection.QuerySingleOrDefaultAsync<LoginUser>(sql, parameters);


    if (foundUser is null) Console.WriteLine("wrong e-mail or password");
    else Console.WriteLine($"Welcome {foundUser.FirstName}");

}
async Task D03()
{
    Console.WriteLine("============ D03 =============");

    var getCourseSql = """
        SELECT Id
        FROM academic.Courses
        WHERE Code = @Code
        """;

    // see if the course exist
    var course = await connection.QueryFirstOrDefaultAsync<Course>(getCourseSql, new { Code = "CS999" });
    if (course is not null)
    {
        Console.WriteLine("Course already exists");
        return;
    }
    else
    {
        string insertSql =
        """
            INSERT INTO academic.Courses (Code, Title, CreditHours, DepartmentId)
            OUTPUT inserted.Id
            Values(@Code, @Title, @CreditHours, @DepartmentId)

        """;
        var id = await connection.ExecuteScalarAsync<int>(insertSql, new { Code = "CS999", Title = "Cloud Security", CreditHours = 3m, DepartmentId = 1 });

        Console.WriteLine($"first -> CS999, Id {id}");


        var course2 = await connection.QueryFirstOrDefaultAsync<Course>(getCourseSql, new { Code = "CS999" });

        if (course2 is not null)
        {
            Console.WriteLine("second -> CS999 already exists");
        }

    }
}


async Task D04()
{
    Console.WriteLine("============ D04 =============");
    string sql =
        """
        SELECT TOP(1)
            TermCode,Name
        FROM [delivery].[AcademicTerms]
        WHERE Status = @status
        ORDER BY StartDate
        """;

    var academicTerm = await connection.QueryFirstAsync<AcademicTerm>(sql, new { status = 1 });

    Console.WriteLine($"TermCode= {academicTerm.TermCode}, Name= {academicTerm.Name}");
}
async Task D05()
{
    Console.WriteLine("============ D05 =============");
    string query =
        """

        SELECT
            (SELECT COUNT(DISTINCT e.StudentId)
               FROM [delivery].[Enrollments] e
               INNER JOIN [ref].[EnrollmentStatuses] en
               on e.EnrollmentStatusId = en.Id
               WHERE en.Name = 'ENROLLED') as ActiveStudents,

            (SELECT COUNT(*)
               FROM delivery.Sections s
               JOIN delivery.AcademicTerms t ON t.Id = s.TermId
               WHERE s.TermId = (SELECT TOP 1 Id FROM delivery.AcademicTerms ORDER BY StartDate DESC)) as OpenSections,

            (SELECT COUNT(*)
               FROM finance.Invoices i
              WHERE i.PaidAmount < i.TotalAmount) AS UnpaidInvoices;
        """;

    var dashbord = await connection.QuerySingleAsync<Dashboard>(query);
    Console.WriteLine($"Active Students = {dashbord.ActiveStudents}, Open Sections = {dashbord.OpenSections}, Unpaid Invoices = {dashbord.UnpaidInvoices}");
}

async Task D06()
{
    Console.WriteLine("============ D06 =============");

    string query =
        """
            SELECT
        	    SUM(i.TotalAmount - i.PaidAmount) as OverdueAmount
            FROM finance.Invoices i
            where i.DueAtUtc > @today
        """;

    decimal amount = await connection.ExecuteScalarAsync<decimal>(query, new { today = DateTime.Now });

    Console.WriteLine($"OverdueAmount = {amount}");
}


async Task D07()
{
    Console.WriteLine("============ D07 =============");
    string queryExistSectionAnn =
        """

        SELECT TOP 1
        	s.SectionCode, a.PublishedAtUtc, a.Title
        FROM communication.Announcements a
        inner join [delivery].[Sections] s
        on a.SectionId = s.Id
        where s.Id is not null
        order by a.PublishedAtUtc desc
        """;

    string queryNonExistSectionAnn =
        """
        SELECT TOP 1
        s.SectionCode, a.PublishedAtUtc, a.Title
        FROM [delivery].[Sections] s
        left join communication.Announcements a
        on a.SectionId = s.Id
        where a.SectionId is null
        order by a.PublishedAtUtc desc
        """;

    var res = await connection.QuerySingleOrDefaultAsync<SectionAnouncement>(queryExistSectionAnn);
    var res2 = await connection.QuerySingleOrDefaultAsync<SectionAnouncement>(queryNonExistSectionAnn);

    Console.WriteLine($"Section {res?.SectionCode} Published At: {res?.PublishedAtUtc} Title: {res?.Title}");
    Console.WriteLine(
    res2?.PublishedAtUtc is null ? $"Section {res2?.SectionCode} | No announcements yet" : $"Section {res2.SectionCode} Published At {res2.PublishedAtUtc} {res2.Title ?? string.Empty}");



}

async Task D08()
{
    Console.WriteLine("============ D08 =============");
    string query =
        """
        SELECT 
            t.TermCode as TermCode,
            COUNT(*) as Enrolled,
            SUM(CASE WHEN e.EnrollmentStatusId = 4 THEN 1 ELSE 0 END) as Completed,
            SUM(CASE WHEN e.EnrollmentStatusId = 7 THEN 1 ELSE 0 END) as Failed,
            AVG(e.FinalScore) as AverageScore
        FROM delivery.Enrollments e
        INNER JOIN delivery.Sections s on e.SectionId = s.Id
        INNER join delivery.AcademicTerms t on s.TermId = t.Id
        INNER JOIN (
            SELECT Id,Title
            FROM academic.Courses
            WHERE Code = @CourseCode
        ) c ON s.CourseId = c.Id

        group by t.TermCode
        HAVING COUNT(*) > 20;
        """;
    var res = await connection.QueryAsync<TermStats>(query, new { CourseCode = "CS101" });

    foreach (var termStat in res)
    {
        Console.WriteLine($"Term: {termStat.TermCode}\t\tEnrolled: {termStat.Enrolled}\t\tCompleted: {termStat.Completed}\t\tFailed: {termStat.Failed}\t\tAverage Score: {termStat.AverageScore}");
    }
}

async Task D09()
{
    Console.WriteLine("============ D09 =============");
    string query =
        """
        SELECT
        	s.SectionCode, c.Title
        FROM delivery.Sections s
        INNER JOIN
        (
        	SELECT TOP 1 *
        	FROM delivery.AcademicTerms t
        	order by t.StartDate desc
        ) t
        on s.TermId = t.Id
        INNER JOIN academic.Courses c
        on s.CourseId = c.Id
        """;
    var res = await connection.QueryAsync<Section, Course, Section>(
        query,
        (s, c) =>
        {
            s.Course = c;
            return s;
        },
        splitOn: "Title"
    );
    foreach (var section in res)
    {
        Console.WriteLine($"Section: {section.SectionCode}, Course: {section.Course.Title}");
    }
}


async Task D10()
{
    Console.WriteLine("============ D10 =============");
    string insertModules =
        """
        INSERT INTO [content].[CourseModules] (CourseId, Title, SortOrder, IsPublished)
        VALUES (@CourseId, @Title, @SortOrder, @IsPublished)
        """;


    string getCourseId =
        """
        SELECT Id
        FROM academic.Courses
        WHERE Code = @courseCode
        """;
    int courseId = await connection.ExecuteScalarAsync<int>(getCourseId, new { courseCode = "CS999" });
    List<CourseModule> modules = new List<CourseModule>
    {
        new CourseModule { CourseId = courseId, Title = "Introduction",SortOrder = 1, IsPublished = true },
        new CourseModule { CourseId = courseId, Title = "Threat Models",SortOrder = 2, IsPublished = true },
        new CourseModule { CourseId = courseId, Title = "Cloud IAM",SortOrder = 3, IsPublished = true },
        new CourseModule { CourseId = courseId, Title = "Final Project",SortOrder = 4, IsPublished = true }
    };

    string getCourseModules =
        """
        SELECT Title
        FROM [content].[CourseModules]
        WHERE CourseId = @courseId
        """;
    var courseModules = await connection.QueryAsync<CourseModule>(getCourseModules, new { courseId });

    bool flag = true;
    foreach (var courseModule in courseModules)
    {
        foreach (var module in modules)
        {
            if (flag) { Console.WriteLine("Could do the insertion"); flag = false; }
            if (module.Title == courseModule.Title)
            {
                Console.WriteLine($"Module already exists: {module.Title}");
            }
        }
    }
    if (!flag) return;

    var res = await connection.ExecuteAsync(insertModules, modules);
    if (res != 4)
    {
        Console.WriteLine($"Added {res} rows instead of 4");
        return;
    }

    Console.WriteLine("4 modules added");
}

async Task D11()
{
    Console.WriteLine("============ D11 =============");

    string query =
        """
        UPDATE academic.Courses
        SET IsActive = 0
        WHERE Code IN @courseCodes AND IsActive = 1;
        """;
    List<string> courseCodes = new List<string> { "CS999", "OLD101", "OLD102" };

    int rows = await connection.ExecuteAsync(query, new { courseCodes = courseCodes });
    Console.WriteLine($"first {rows} course retired");

    int rows2 = await connection.ExecuteAsync(query, new { courseCodes = courseCodes });
    Console.WriteLine($"second {rows2} course retired");
}


// D12
async Task D12()
{
    Console.WriteLine("\n\n================= Q12 =================\n\n");

    using var connection = new SqlConnection(connectionString);
    await connection.OpenAsync();

    var invoiceId = await connection.ExecuteScalarAsync<long?>("""
        SELECT TOP (1) Id
        FROM finance.Invoices
        WHERE CurrencyCode = @Currency
          AND IssuedAtUtc IS NOT NULL
          AND PaidAmount < TotalAmount
        ORDER BY IssuedAtUtc, Id;
        """,
        new { Currency = "EGP" });

    if (invoiceId is null)
    {
        Console.WriteLine("No unpaid EGP invoice");
        return;
    }

    // Try 1: pay 500
    await PayAsync(connection, invoiceId.Value, 500m);

    // Try 2: pay 1 EGP more than what is left on the same invoice
    var left = await connection.ExecuteScalarAsync<decimal>("""
        SELECT TotalAmount - PaidAmount
        FROM finance.Invoices
        WHERE Id = @InvoiceId;
        """,
        new { InvoiceId = invoiceId.Value });

    await PayAsync(connection, invoiceId.Value, left + 1m);
}

async Task PayAsync(SqlConnection connection, long invoiceId, decimal amount)
{
    using var tx = connection.BeginTransaction();

    var paymentId = await connection.ExecuteScalarAsync<long>("""
        INSERT INTO finance.Payments
            (InvoiceId, PaymentMethodId, Amount, CurrencyCode,
             PaidAtUtc, CreatedByUserId, CreatedAtUtc, Kind, Status)
        SELECT @InvoiceId, Id, @Amount, @Currency,
               SYSUTCDATETIME(), @CashierId, SYSUTCDATETIME(), @Kind, @Status
        FROM ref.PaymentMethods
        WHERE Code = @MethodCode;

        SELECT CAST(SCOPE_IDENTITY() AS bigint);
        """,
        new
        {
            InvoiceId = invoiceId,
            Amount = amount,
            Currency = "EGP",
            CashierId = 5,
            Kind = (byte)1,
            Status = (byte)2,
            MethodCode = "CASH"
        },
        tx);

    var rows = await connection.ExecuteAsync("""
        UPDATE finance.Invoices
        SET PaidAmount = PaidAmount + @Amount
        WHERE Id = @InvoiceId
          AND TotalAmount - PaidAmount >= @Amount;
        """,
        new { InvoiceId = invoiceId, Amount = amount },
        tx);

    if (rows != 1)
    {
        tx.Rollback();
        Console.WriteLine("rolled back: payment is more than the remaining amount");
        return;
    }

    var remaining = await connection.ExecuteScalarAsync<decimal>("""
        SELECT TotalAmount - PaidAmount
        FROM finance.Invoices
        WHERE Id = @InvoiceId;
        """,
        new { InvoiceId = invoiceId },
        tx);

    tx.Commit();
    Console.WriteLine($"payment {paymentId} recorded, remaining {remaining:0.00} EGP");
}







record CourseRow(string Code, string Title, decimal CreditHours, string DepartmentName);
record LoginUser(long Id, string FirstName, byte Status);

record Dashboard(int? ActiveStudents, int? OpenSections,int? UnpaidInvoices);

record SectionAnouncement(string? SectionCode, DateTime? PublishedAtUtc, string? Title);

public record TermStats(string TermCode, int Enrolled, int Completed, int Failed, decimal AverageScore);

