using System;
using System.Collections.Generic;
using System.Text;

namespace LmsDapper;

// Models.cs

public class Course
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public decimal CreditHours { get; set; }
    public bool IsActive { get; set; }
    public Department Department { get; set; } = null!;
    public List<CourseModule> Modules { get; set; } = [];
}

public class CourseModule
{
    public long Id { get; set; }
    public int CourseId { get; set; }
    public string Title { get; set; } = "";
    public short SortOrder { get; set; }
    public bool IsPublished { get; set; }
}

public class CourseLookup
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class Department
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

public class CourseDetails
{
    public int CourseId { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public string DepartmentName { get; set; } = "";
}

public class AcademicTerm
{
    public int Id { get; set; }
    public short AcademicYear { get; set; }
    public string TermCode { get; set; } = null!;
    public string Name { get; set; } = null!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateOnly RegistrationStartDate { get; set; }
    public DateOnly RegistrationEndDate { get; set; }
    public byte Status { get; set; }
}

public class Section
{
    public long Id { get; set; }
    public int CourseId { get; set; }
    
    public int TermId { get; set; }
    public string SectionCode { get; set; } = null!;
    public short Capacity { get; set; }
    public string? Location { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = null!;
    public byte DeliveryMode { get; set; }
    public byte Status { get; set; }
    public Course Course { get; set; } = null!;
}

public class Warrior
{
    public string Name { get; set; } = "";
    public string? WeaponName { get; set; } = null;
}
public class AuditLog
{
    public long Id { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public long? ActorUserId { get; set; }
    public string ActionCode { get; set; } = "";
    public string EntitySchema { get; set; } = "";
    public string EntityName { get; set; } = "";
    public string EntityKey { get; set; } = "";
    public Guid? CorrelationId { get; set; }
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? ClientIpAddress { get; set; }
}