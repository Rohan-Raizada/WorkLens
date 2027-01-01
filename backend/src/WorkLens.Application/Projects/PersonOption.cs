namespace WorkLens.Application.Projects;

/// <summary>Somebody who can be put on a project; <c>CanOwn</c> marks who may lead one.</summary>
public sealed record PersonOption(Guid Id, string Name, bool CanOwn);
