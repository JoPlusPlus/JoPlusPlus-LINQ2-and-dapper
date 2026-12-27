using System.Reflection.PortableExecutable;
using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;
using static System.Collections.Specialized.BitVector32;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);

// Q1
void Q1()
{
    var res1 = db.CourseList
    .Where(course => course.Code.StartsWith("AI") && course.IsActive && course.CreditHours >= 3)
    .Where(course => course.Modules.Any(module => module.IsPublished == true))
    .Select(course => new
    {
        course.Code,
        course.Title,
        course.CreditHours,
        PublishedModules = course.Modules.Count(module => module.IsPublished == true)
    })
    .OrderByDescending(course => course.CreditHours)
    .ThenBy(course => course.Title)
    .ToList();

    Console.WriteLine("============ Q1 ================");
    Console.WriteLine($"No of rows = {res1.Count}");
    foreach (var item in res1)
    {
        Console.WriteLine($"Code: {item.Code}, Title: {item.Title}, Credit Hours: {item.CreditHours}, Published Modules: {item.PublishedModules}");
    }
}

// Q2
void Q2()
{
    var res2 = db.InstructorList
        .SelectMany(assignment => assignment.SectionAssignments)
        .Where(sectionAssignment => sectionAssignment.Section.Term.TermCode == "2026-SPRING" && sectionAssignment.Section.Course.Department.Code == "CS")
        .GroupBy(sectionAssignment => sectionAssignment.Instructor)
        .Select(instructorGroup => new
        {
            Instructor = $"{instructorGroup.Key.User.FirstName} {instructorGroup.Key.User.LastName}",
            instructorGroup.Key.AcademicTitle,
            Sections = instructorGroup.Select(assignment => assignment.SectionId).Distinct().Count(),
            DifferentCourses = instructorGroup.Select(assignment => assignment.Section.CourseId).Distinct().Count()
        })
        .OrderByDescending(instructorSummary => instructorSummary.Sections)
        .ThenBy(instructorSummary => instructorSummary.Instructor)
        .ToList();

    Console.WriteLine("============ Q2 ================");
    Console.WriteLine($"No of rows = {res2.Count}");
    foreach (var item in res2)
    {
        Console.WriteLine($"Instructor: {item.Instructor}, Title: {item.AcademicTitle}, Sections: {item.Sections}, Different Courses: {item.DifferentCourses}");
    }
}
// Q3
void Q3()
{
    var res = db.EnrollmentList
        .Where(enrollment => enrollment.FinalScore is not null)
        .GroupBy(enrollment => (enrollment.Section.Term, enrollment.Section.Course.Department))
        .Select(enrollmentGroup => new
        {
            Term = enrollmentGroup.Key.Term.Name,
            Department = enrollmentGroup.Key.Department.Name,
            Graded = enrollmentGroup.Distinct().Count(),
            Average = enrollmentGroup.Average(enrollment => enrollment.FinalScore)
        })
        .OrderBy(termDepartmentSummary => termDepartmentSummary.Term)
        .ThenByDescending(termDepartmentSummary => termDepartmentSummary.Average)
        .ToList();

    Console.WriteLine("============ Q3 ================");
    Console.WriteLine($"No of rows = {res.Count}");
    foreach (var item in res)
    {
        Console.WriteLine($"Term: {item.Term}, Department: {item.Department}, Graded: {item.Graded}, Average: {item.Average:F2}");
    }
}
void Q4()
{
    var res = db.InvoiceList
        .AggregateBy(invoice => invoice.Student, 0m, (totalOwed, invoiceRecord) => totalOwed + invoiceRecord.TotalAmount - invoiceRecord.PaidAmount)
        .Where(studentBalance => studentBalance.Value > 15000m)
        .Select(studentBalance => new
        {
            StudentNumber = studentBalance.Key.StudentNumber,
            StudentName = studentBalance.Key.User.FirstName + " " + studentBalance.Key.User.LastName,
            Invoices = db.InvoiceList.Count(existingInvoice => existingInvoice.Student.StudentNumber == studentBalance.Key.StudentNumber),
            Owed = studentBalance.Value
        })
        .OrderByDescending(studentBalance => studentBalance.Owed)
        .ToList();

    Console.WriteLine("============ Q4 ================");
    Console.WriteLine($"No of rows = {res.Count}");
    foreach (var item in res)
    {
        Console.WriteLine($"StudentNumber = {item.StudentNumber} StudentName = {item.StudentName} Invoices = {item.Invoices} Owed(EGP) = {item.Owed:F0}");
    }
}
void Q5()
{
    var enrolledStudentIds = db.EnrollmentList
        .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING" && enrollment.EnrollmentStatus.Code == "ENROLLED")
        .Select(enrollment => enrollment.StudentId)
        .ToHashSet();

    var refunds = db.InvoiceList
        .Where(invoice => invoice.Term.TermCode == "2026-SPRING"
                       && !enrolledStudentIds.Contains(invoice.StudentId))
        .OrderByDescending(invoice => invoice.PaidAmount)
        .Select(invoice => new
        {
            invoice.InvoiceNumber,
            invoice.Student.StudentNumber,
            Total = invoice.TotalAmount,
            Paid = invoice.PaidAmount
        })
        .ToList();

    Console.WriteLine("============ Q5 ================");
    Console.WriteLine($"No of rows = {refunds.Count}");
    foreach (var item in refunds)
    {
        Console.WriteLine($"InvoiceNumber = {item.InvoiceNumber}, StudentNumber = {item.StudentNumber}, Total = {item.Total:F0}, Paid = {item.Paid:F0}");
    }

}
void Q6()
{
    var res = db.AcademicTermList
        .LeftJoin(
            db.InvoiceList,
            term => term.Id,
            invoice => invoice.TermId,
            (term, invoice) => new { Term = term, Invoice = invoice }
        )
        .GroupBy(joinedInvoice => joinedInvoice.Term)
        .OrderBy(termGroup => termGroup.Key.StartDate)
        .Select(termGroup => new
        {
            Term = termGroup.Key.TermCode,
            Invoices = termGroup.Count(termInvoiceRow => termInvoiceRow.Invoice != null),
            Billed = termGroup.Sum(termInvoiceRow => termInvoiceRow.Invoice?.TotalAmount ?? 0m),
            Collected = termGroup.Sum(termInvoiceRow => termInvoiceRow.Invoice?.PaidAmount ?? 0m)
        })
        .ToList();
    Console.WriteLine("============ Q6 ================");
    Console.WriteLine($"No of rows = {res.Count}");
    foreach (var item in res)
    {
        Console.WriteLine($"Term = {item.Term}, Invoices = {item.Invoices}, Billed = {item.Billed:F0}, Collected = {item.Collected:F0}");
    }

}
void Q7()
{
    var res = db.EnrollmentList
        .Where(enrollment => enrollment.EnrollmentStatus.Code == "COMPLETED")
        .GroupBy(enrollment => enrollment.Section)
        .Where(sectionEnrollments => sectionEnrollments.Count() >= 10
        && sectionEnrollments.All(enrollment =>
               enrollment.FinalScore >= sectionEnrollments.Key.Course.PassingScore))
        .Select(sectionGroup => new {
            section = sectionGroup.Key.SectionCode,
            Term = sectionGroup.Key.Term.TermCode,
            CompletedStudents = sectionGroup.Count(),
            Lowest = sectionGroup.Min(enrollment => enrollment.FinalScore)
        })
        .ToList();
    Console.WriteLine("============ Q7 ================");
    Console.WriteLine($"No of rows = {res.Count}");
    foreach (var item in res)
    {
        Console.WriteLine($"section = {item.section}, Term = {item.Term}, CompletedStudents = {item.CompletedStudents}, Lowest = {item.Lowest ?? 0:F2}");
    }
}
void Q8()
{

    // (student, course) -> the first term they failed it
    var studentFailedCourses = db.EnrollmentList
        .Where(enrollment => enrollment.EnrollmentStatus.Code == "FAILED")
        .GroupBy(enrollment => (enrollment.StudentId, enrollment.Section.CourseId))
        .ToDictionary(
            failedEnrollmentGroup => failedEnrollmentGroup.Key,
            failedEnrollmentGroup => failedEnrollmentGroup.MinBy(enrollment => enrollment.Section.Term.StartDate)!.Section.Term);

    var laterPassedCourses = db.EnrollmentList
        .Where(enrollment => enrollment.EnrollmentStatus.Code == "COMPLETED"
            && studentFailedCourses.TryGetValue((enrollment.StudentId, enrollment.Section.CourseId), out var failedTerm)
            && enrollment.Section.Term.StartDate > failedTerm.StartDate)
        .Select(enrollment => new
        {
            enrollment.Student.StudentNumber,
            CourseCode = enrollment.Section.Course.Code,
            FailedIn = studentFailedCourses[(enrollment.StudentId, enrollment.Section.CourseId)].TermCode,
            PassedIn = enrollment.Section.Term.TermCode,
            PassingScore = enrollment.FinalScore
        })
        .OrderBy(passedCourse => passedCourse.StudentNumber)
        .ThenBy(passedCourse => passedCourse.CourseCode)
        .ToList();

    Console.WriteLine("============ Q8 ================");
    Console.WriteLine($"No of rows = {laterPassedCourses.Count}");
    foreach (var item in laterPassedCourses)
    {
        Console.WriteLine($"Student Number = {item.StudentNumber}, Course Code = {item.CourseCode}, Failed In = {item.FailedIn}, Passed In = {item.PassedIn}, Passing Score = {item.PassingScore:F2}");
    }

}

void Q9()
{

    var student = db.StudentList
        .Where(student => student.StudentNumber == "S202000001")
        .Single();

    var completedCoursesIds = student.Enrollments
        .Where(enrollment => enrollment.EnrollmentStatus.Code == "COMPLETED")
        .Select(enrollment => enrollment.Section.CourseId);

    var remaining = student.Memberships
        .Single(membership => membership.IsActive).Program.ProgramCourses
        .Where(programCourse => programCourse.IsRequired)
        .ExceptBy(completedCoursesIds, programCourse => programCourse.CourseId)
        .OrderBy(programCourse => programCourse.RecommendedTerm)
        .ThenBy(programCourse => programCourse.Course.Code)
        .ToList();


    Console.WriteLine("============ Q9 ================");
    Console.WriteLine($"No of rows = {remaining.Count}");
    foreach (var item in remaining)
    {
        Console.WriteLine($"Recommended Term = {item.RecommendedTerm}, Course Code = {item.Course.Code}, Course Title = {item.Course.Title}");
    }

}
void Q10()
{
    var busiestSection = db.SectionList
        .Where(section => section.Term.TermCode == "2026-SPRING")
        .MaxBy(section => section.Enrollments.Count)!;

    var instructorRecipients = busiestSection.Instructors
        .Select(assignment => new
        {
            Section = busiestSection.SectionCode,
            Role = "Instructor",
            assignment.Instructor.User.Email
        });

    var studentRecipients = busiestSection.Enrollments
        .Where(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED")
        .Select(enrollment => new
        {
            Section = busiestSection.SectionCode,
            Role = "Student",
            enrollment.Student.User.Email
        });

    var recipients = instructorRecipients
        .UnionBy(studentRecipients, recipient => recipient.Email, StringComparer.OrdinalIgnoreCase)
        .OrderBy(recipient => recipient.Role)
        .ThenBy(recipient => recipient.Email)
        .ToList();

    Console.WriteLine("============ Q10 ================");
    Console.WriteLine($"No of rows = {recipients.Count}");
    foreach (var item in recipients)
    {
        Console.WriteLine($"Section = {item.Section}, Role = {item.Role}, Email = {item.Email}");
    }


}

// Q11
void Q11()
{
    var enrollmentsLookup = db.EnrollmentList
        .ToLookup(enrollment => (enrollment.StudentId, enrollment.Section.CourseId));

    var result = db.EnrollmentList
        .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING")
        .Where(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED")
        .Where(enrollment => enrollment.Section.Course.Department.Code == "CS")
        .SelectMany(enrollment => enrollment.Section.Course.Prerequisites
            .Where(prerequisite => !enrollmentsLookup[(enrollment.StudentId, prerequisite.PrerequisiteCourseId)]
                .Any(oldEnrollment => oldEnrollment.EnrollmentStatus.Code == "COMPLETED" && oldEnrollment.FinalScore >= prerequisite.MinimumGradePercent))
            .Select(prerequisite => new
            {
                enrollment.Student.StudentNumber,
                EnrolledCourse = enrollment.Section.Course.Code,
                MissingCourse = prerequisite.PrerequisiteCourse.Code,
                prerequisite.MinimumGradePercent
            }))
        .OrderBy(prerequisiteResult => prerequisiteResult.EnrolledCourse)
        .ThenBy(prerequisiteResult => prerequisiteResult.StudentNumber)
        .ToList();

    Console.WriteLine("============ Q11 ================");
    Console.WriteLine($"No of rows = {result.Count}");
    foreach (var item in result)
    {
        Console.WriteLine($"Student Number = {item.StudentNumber}, Enrolled Course = {item.EnrolledCourse}, Missing Prerequisite = {item.MissingCourse}, Minimum Grade = {item.MinimumGradePercent}");
    }
}
// Q12
void Q12()
{
    var sections = db.SectionList
        .Where(section => section.Term.TermCode == "2026-SPRING")
        .ToDictionary(section => section.Id);

    var result = sections.Values
        .Select(section => new
        {
            section.SectionCode,
            CourseCode = section.Course.Code,
            section.Capacity,
            Enrolled = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.CountsTowardCapacity)
        })
        .Where(sectionCapacity => sectionCapacity.Enrolled > sectionCapacity.Capacity)
        .OrderByDescending(sectionCapacity => sectionCapacity.Enrolled - sectionCapacity.Capacity)
        .ThenBy(sectionCapacity => sectionCapacity.SectionCode)
        .ToList();

    Console.WriteLine("============ Q12 ================");
    Console.WriteLine($"No of rows = {result.Count}");
    foreach (var item in result)
    {
        Console.WriteLine($"Section = {item.SectionCode}, Course Code = {item.CourseCode}, Capacity = {item.Capacity}, Enrolled = {item.Enrolled}, Over By = {item.Enrolled - item.Capacity}");
    }
}
void Q13()
{

    var res = db.EnrollmentList
        .Where(enrollment => enrollment.FinalGrade is not null && enrollment.Section.Course.Department.Code == "CS" && enrollment.Section.Term.TermCode == "2025-SPRING")
        .CountBy(enrollment => enrollment.FinalGrade!)
        .Select(gradeCount => new
        {
            Grade = gradeCount.Key,
            Students = gradeCount.Value,
            Percent = $"{gradeCount.Value * 100.0 / db.EnrollmentList.Count(enrollment => enrollment.FinalGrade is not null && enrollment.Section.Course.Department.Code == "CS" && enrollment.Section.Term.TermCode == "2025-SPRING"):F1}%"
        })
        .OrderBy(gradeSummary => gradeSummary.Grade)
        .ToList();


    Console.WriteLine("============ Q13 ================");
    Console.WriteLine($"No of rows = {res.Count}");
    foreach (var item in res)
    {
        Console.WriteLine($"Grade = {item.Grade}, Students = {item.Students}, Percent = {item.Percent:F2}");
    }
}

void Q14()
{
    var res = db.ProgramList
        .Where(program => program.IsActive)
        .Select(program => new
        {
            program.Code,
            StudyPath = program.ProgramCourses
            .Where(programCourse => programCourse.IsRequired)
            .OrderBy(programCourse => programCourse.RecommendedTerm)
            .Take(5)
            .Select(programCourse => programCourse.Course.Code)
            .Aggregate((studyPath, courseCode) => studyPath + ", " + courseCode)
        })
        .OrderBy(programSummary => programSummary.Code)
        .ToList();

    Console.WriteLine("============ Q14 ================");
    Console.WriteLine($"No of rows = {res.Count}");
    foreach (var item in res)
    {
        Console.WriteLine($"Program Code = {item.Code}, Study Path = {item.StudyPath}");
    }
}

// Q15
void Q15()
{
    var result = db.SectionList
        .Where(section => section.Term.TermCode == "2026-SPRING")
        .Where(section => section.Course.Department.Code == "CS")
        .Select(section => new
        {
            CourseCode = section.Course.Code,
            section.SectionCode,
            Students = section.Enrollments.Count
        })
        .GroupBy(section => section.CourseCode)
        .Where(course => course.Count() > 1)
        .Select(course => new
        {
            CourseCode = course.Key,
            Busiest = course.MaxBy(section => section.Students)!,
            Quietest = course.MinBy(section => section.Students)!
        })
        .OrderBy(courseSummary => courseSummary.CourseCode)
        .ToList();

    Console.WriteLine("============ Q15 ================");
    Console.WriteLine($"No of rows = {result.Count}");
    foreach (var item in result)
    {
        Console.WriteLine($"Course Code = {item.CourseCode}, Busiest Section = {item.Busiest.SectionCode}, Students = {item.Busiest.Students}, Quietest Section = {item.Quietest.SectionCode}, Students = {item.Quietest.Students}");
    }
}

void Q16()
{
    var res = db.EnrollmentList
        .Where(enrollment => enrollment.Section.Course.Code == "CS101")
        .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING")
        .Where(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED")
        .Select(enrollment => enrollment.Student)
        .OrderBy(student => student.User.LastName)
        .ThenBy(student => student.User.FirstName)
        .Chunk(40)
        .Select((hall, chunkIndex) => new
        {
            Hall = chunkIndex + 1,
            SeatsUsed = hall.Count(),
            FirstStudent = hall.First().StudentNumber,
            LastStudent = hall.Last().StudentNumber
        })
        .OrderBy(hallSummary => hallSummary.Hall)
        .ToList();

    Console.WriteLine("============ Q16 ================");
    Console.WriteLine($"No of rows = {res.Count}");
    foreach (var item in res)
    {
        Console.WriteLine($"Hall = {item.Hall}, Seats Used = {item.SeatsUsed}, First Student = {item.FirstStudent}, Last Student = {item.LastStudent}");
    }
}


void Q17()
{
    var res = db.StudentList
        .OrderByDescending(student => student.CurrentGpa)
        .ThenBy(student => student.StudentNumber)
        .Index()
        .Skip((3 - 1) * 10).Take(10)
        .Select(studentRank => new
        {
            Rank = studentRank.Index + 1,
            StudentNumber = studentRank.Item.StudentNumber,
            StudentName = studentRank.Item.User.FirstName + " " + studentRank.Item.User.LastName,
            GPA = studentRank.Item.CurrentGpa
        })
        .ToList();
    Console.WriteLine("============ Q17 ================");
    Console.WriteLine($"No of rows = {res.Count}");
    foreach (var item in res)
    {
        Console.WriteLine($"Rank = {item.Rank}, Student Number = {item.StudentNumber}, Student Name = {item.StudentName}, GPA = {item.GPA}");
    }
    var theHunderedStudent = res.ElementAtOrDefault(100);
    if (theHunderedStudent is null) Console.WriteLine("No student found at rank 100");
    else Console.WriteLine($"Rank = {theHunderedStudent.Rank!}, Student Number = {theHunderedStudent.StudentNumber}, Student Name = {theHunderedStudent.StudentName}, GPA = {theHunderedStudent.GPA}");

}

// Q18
void Q18()
{
    var course = db.CourseList
        .MaxBy(course => course.Sections
            .SelectMany(section => section.Enrollments)
            .Count(enrollment => enrollment.FinalScore != null))!;

    var terms = course.Sections
        .SelectMany(section => section.Enrollments)
        .Where(enrollment => enrollment.FinalScore != null)
        .GroupBy(enrollment => enrollment.Section.Term)
        .OrderBy(term => term.Key.StartDate)
        .Select(term => new
        {
            term.Key.TermCode,
            Average = term.Average(enrollment => enrollment.FinalScore)
        })
        .ToList();

    var result = terms
        .Zip(terms.Skip(1), (previousTerm, currentTerm) => new
        {
            CourseCode = course.Code,
            currentTerm.TermCode,
            currentTerm.Average,
            Change = currentTerm.Average - previousTerm.Average
        })
        .TakeLast(4)
        .ToList();

    Console.WriteLine("============ Q18 ================");
    Console.WriteLine($"No of rows = {result.Count}");
    foreach (var item in result)
    {
        Console.WriteLine($"Course Code = {item.CourseCode}, Term = {item.TermCode}, Average Score = {item.Average:F2}, Change = {item.Change:+0.00;-0.00}");
    }
}
void Q19()
{
    var walletStudents = db.PaymentList
        .Where(payment => payment.PaymentMethod.Code == "WALLET")
        .Select(payment => payment.Invoice.StudentId)
        .ToHashSet();

    var res = db.InvoiceList
        .Where(invoice => walletStudents.Contains(invoice.StudentId))
        .Where(invoice => invoice.TotalAmount != invoice.PaidAmount)
        .GroupBy(invoice => invoice.Student)
        .Select(studentInvoices => new
        {
            StudentNumber = studentInvoices.Key.StudentNumber,
            StudentName = studentInvoices.Key.User.FirstName + " " + studentInvoices.Key.User.LastName,
            OpenInvoices = studentInvoices.Count(),
            Remaining = studentInvoices.Where(invoice => invoice.TotalAmount != invoice.PaidAmount).Sum(invoice => invoice.TotalAmount - invoice.PaidAmount)
        })
        .OrderByDescending(studentInvoiceSummary => studentInvoiceSummary.Remaining)
        .ToList();

    Console.WriteLine("============ Q19 ================");
    Console.WriteLine($"No of rows = {res.Count}");
    foreach (var item in res)
    {
        Console.WriteLine($"Student Number = {item.StudentNumber}, Student Name = {item.StudentName}, Open Invoices = {item.OpenInvoices}, Remaining = {item.Remaining:N0}");
    }
}

void Q20()
{
    var res = db.EnrollmentList
        .OrderByDescending(enrollment => enrollment.EnrolledAtUtc)
        .ThenByDescending(enrollment => enrollment.Id)
        .DistinctBy(enrollment => enrollment.Student.StudentNumber)
        .Where(enrollment => enrollment.EnrollmentStatus.Code == "DROPPED" || enrollment.EnrollmentStatus.Code == "WITHDRAWN")
        .Select(enrollment => new
        {
            enrollment.Student.StudentNumber,
            CourseCode = enrollment.Section.Course.Code,
            Status = enrollment.EnrollmentStatus.Code,
            EnrolledOn = enrollment.EnrolledAtUtc
        })
        .OrderBy(enrollmentSummary => enrollmentSummary.StudentNumber)

        .ToList();


    Console.WriteLine("============ Q20 ================");
    Console.WriteLine($"No of rows = {res.Count}");
    foreach (var item in res)
    {
        Console.WriteLine($"Student Number = {item.StudentNumber}, Course Code = {item.CourseCode}, Status = {item.Status}, Enrolled At = {(item.EnrolledOn.ToString("yyyy-MM-dd"))}");
    }
}

void Q21()
{
    var res = db.EnrollmentList
        .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING")
        .Where(enrollment => enrollment.AttendanceRecords.Count >= 6)
        .Select(enrollment => new
        {
            enrollment = enrollment,
            Sessions = enrollment.AttendanceRecords.Count
        })
        .Where(attendanceDetails => attendanceDetails.Sessions >= 6)
        .Select(attendanceDetails => new
        {
            attendanceDetails.enrollment.Student.StudentNumber,
            attendanceDetails.enrollment.Section.SectionCode,
            Session = attendanceDetails.Sessions,
            Absence = attendanceDetails.Sessions - attendanceDetails.enrollment.AttendanceRecords.Count(attendanceRecord => attendanceRecord.AttendanceStatus.CountsAsPresent),
            AbsenceRate = (attendanceDetails.Sessions - attendanceDetails.enrollment.AttendanceRecords.Count(attendanceRecord => attendanceRecord.AttendanceStatus.CountsAsPresent)) * 100.0 / attendanceDetails.Sessions
        })
        .Where(attendanceSummary => attendanceSummary.Absence >= 0 && attendanceSummary.AbsenceRate > 25.0)
        .OrderByDescending(attendanceSummary => attendanceSummary.AbsenceRate)
        .ThenBy(attendanceSummary => attendanceSummary.StudentNumber)
        .ToList();

    Console.WriteLine("============ Q21 ================");
    Console.WriteLine($"No of rows = {res.Count}");
    foreach (var item in res)
    {
        Console.WriteLine($"Student Number = {item.StudentNumber}, Section Code = {item.SectionCode}, Sessions = {item.Session}, Absence = {item.Absence}, Absence Rate = {item.AbsenceRate:F0}%");
    }
}

// Q22
void Q22()
{
    var choiceQuestions = db.QuestionList
        .Where(question => question.Choices.Any())
        .Select(question => question.Id)
        .ToHashSet();

    var result = db.AttemptAnswerList
        .Where(answer => answer.SelectedChoiceId != null && choiceQuestions.Contains(answer.QuestionId))
        .GroupBy(answer => answer.Question)
        .Where(question => question.Count() >= 50)
        .Select(question => new
        {
            question.Key.Id,
            question.Key.Prompt,
            Answers = question.Count(),
            Correct = question.Count(answer => answer.SelectedChoice!.IsCorrect) * 100.0 / question.Count()
        })
        .OrderBy(questionSummary => questionSummary.Correct)
        .ThenBy(questionSummary => questionSummary.Id)
        .Take(10)
        .ToList();

    Console.WriteLine("============ Q22 ================");
    Console.WriteLine($"No of rows = {result.Count}");
    foreach (var item in result)
    {
        Console.WriteLine($"Question Id = {item.Id}, Prompt = {item.Prompt.Substring(0, 30)} ..., Answers = {item.Answers}, Correct = {item.Correct:F1}%");
    }
}

// Q23
void Q23()
{
    var result = db.SectionInstructorList
        .Where(assignment => assignment.Section.Term.TermCode == "2026-SPRING")
        .GroupBy(assignment => assignment.Instructor)
        .Select(instructor => new
        {
            instructor.Key.EmployeeNumber,
            Name = instructor.Key.User.FirstName + " " + instructor.Key.User.LastName,
            CreditHours = instructor.Sum(assignment => assignment.Section.Course.CreditHours),
            Sections = instructor.Count(),
            Students = instructor.Sum(assignment => assignment.Section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.CountsTowardCapacity))
        })
        .Where(instructorSummary => instructorSummary.CreditHours > 12)
        .OrderByDescending(instructorSummary => instructorSummary.CreditHours)
        .ThenByDescending(instructorSummary => instructorSummary.Students)
        .ToList();

    Console.WriteLine("============ Q23 ================");
    Console.WriteLine($"No of rows = {result.Count}");
    foreach (var item in result)
    {
        Console.WriteLine($"Employee Number = {item.EmployeeNumber}, Instructor = {item.Name}, Credit Hours = {item.CreditHours}, Sections = {item.Sections}, Students = {item.Students}");
    }
}
// Q24
void Q24()
{
    var payments = db.PaymentList
        .Where(payment => payment.PaidAtUtc?.Year == 2025)
        .ToLookup(payment => payment.PaidAtUtc!.Value.Month);

    var result = Enumerable.Range(1, 12)
        .Select(month => new
        {
            Month = new DateTime(2025, month, 1).ToString("MMM"),
            Collected = payments[month].Sum(payment => payment.Amount)
        })
        .ToList();

    decimal runningTotal = 0;

    Console.WriteLine("============ Q24 ================");
    Console.WriteLine($"No of rows = {result.Count}");
    foreach (var item in result)
    {
        runningTotal += item.Collected;
        Console.WriteLine($"Month = {item.Month}, Collected (EGP) = {item.Collected:N0}, Running Total (EGP) = {runningTotal:N0}");
    }
}

// Q25
void Q25()
{
    var result = db.StudentList
        .SelectMany(student => student.Memberships
            .Where(membership => membership.IsActive)
            .Select(membership => new
            {
                Student = student,
                membership.Program,
                FirstTerm = membership.Program.ProgramCourses
                    .Where(programCourse => programCourse.IsRequired && programCourse.RecommendedTerm == 1)
                    .ToList()
            }))
        .Where(programStudent => programStudent.FirstTerm.All(programCourse => programStudent.Student.Enrollments
            .Any(enrollment => enrollment.Section.CourseId == programCourse.CourseId
                && enrollment.EnrollmentStatus.Code == "COMPLETED"
                && enrollment.FinalScore >= programCourse.Course.PassingScore)))
        .OrderBy(programStudent => programStudent.Program.Code)
        .ThenBy(programStudent => programStudent.Student.StudentNumber)
        .ToList();

    Console.WriteLine("============ Q25 ================");
    Console.WriteLine($"No of rows = {result.Count}");
    foreach (var item in result)
    {
        Console.WriteLine($"Program Code = {item.Program.Code}, Student Number = {item.Student.StudentNumber}, Student Name = {item.Student.User.FirstName} {item.Student.User.LastName}, First-Term Courses = {item.FirstTerm.Count}");
    }
}

Q1();
Q2();
Q3();
Q4();
Q5();
Q6();
Q7();
Q8();
Q9();
Q10();
Q11();
Q12();
Q13();
Q14();
Q15();
Q16();
Q17();
Q18();
Q19();
Q20();
Q21();
Q22();
Q23();
Q24();
Q25();