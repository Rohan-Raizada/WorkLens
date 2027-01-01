namespace WorkLens.Application.Authentication;

/// <summary>The signed-in user's current password and the one to replace it with.</summary>
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
