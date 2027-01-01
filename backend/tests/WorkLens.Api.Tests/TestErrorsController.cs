using Microsoft.AspNetCore.Mvc;
using WorkLens.Shared;

namespace WorkLens.Api.Tests;

[ApiController]
[Route("_test/errors")]
#pragma warning disable CA1822 // ASP.NET Core MVC discovers controller actions as instance methods.
public sealed class TestErrorsController : ControllerBase
{
    [HttpGet("not-found")]
    public IActionResult NotFoundError() => throw new DomainException(ErrorCodes.ResourceNotFound);

    [HttpGet("crash")]
    public IActionResult Crash() => throw new InvalidOperationException("SELECT * FROM SecretTable");

    [HttpGet("validation")]
    public IActionResult ValidationError()
    {
        var errors = new Dictionary<string, IReadOnlyList<FieldValidationError>>(StringComparer.Ordinal)
        {
            ["items[2].minutes"] = [new("OUT_OF_RANGE", "Must be between 1 and 1440.")],
        };

        throw DomainException.Validation(errors);
    }

    [HttpGet("concurrency")]
    public IActionResult ConcurrencyError() => throw DomainException.ConcurrencyConflict("AAAAAAAB1Zk=");

    [HttpPost("echo")]
    public IActionResult Echo([FromBody] EchoPayload payload) => Ok(payload);

    public sealed record EchoPayload(string Name);
}
#pragma warning restore CA1822
