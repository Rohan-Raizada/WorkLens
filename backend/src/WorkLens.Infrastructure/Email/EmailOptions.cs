namespace WorkLens.Infrastructure.Email;

/// <summary>Mail server settings; with no host, nothing is sent.</summary>
public sealed class EmailOptions
{
    public const string Section = "Email";

    public string? SmtpHost { get; set; }

    public int SmtpPort { get; set; } = 587;

    public string? User { get; set; }

    public string? Password { get; set; }

    public string? From { get; set; }

    public bool UseTls { get; set; } = true;

    /// <summary>Address of the web app, used for links in mails.</summary>
    public string AppUrl { get; set; } = "http://localhost:5173";
}
