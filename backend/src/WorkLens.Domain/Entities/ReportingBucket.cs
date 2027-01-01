namespace WorkLens.Domain.Entities;

/// <summary>Where activity time shows up in the utilization split (CFG-02 rule 2). Defined in code.</summary>
public enum ReportingBucket
{
    Learning = 1,
    CompanyActivity = 2,
    Meeting = 3,
    Other = 4,
}
