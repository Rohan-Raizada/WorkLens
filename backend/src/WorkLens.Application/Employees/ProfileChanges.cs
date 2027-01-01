using System.Text.Json.Serialization;

namespace WorkLens.Application.Employees;

/// <summary>The only fields people may change about themselves; anything else is rejected (EMP-06 rule 1).</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ProfileChanges(string? PreferredName, string? Phone);
