using System.Text;
using WorkLens.Shared;
using WorkLens.Shared.Paging;
using PagingSortDirection = WorkLens.Shared.Paging.SortDirection;

namespace WorkLens.Shared.Tests;

public class PagingTests
{
    private static readonly HashSet<string> AllowedEmployeeSortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "displayName",
        "createdUtc",
    };

    private static readonly byte[] TestCursorSigningKey = Encoding.UTF8.GetBytes("unit-test-cursor-signing-key-value");

    /// <summary>
    /// PLT-S36 (Platform — Paging): Given 60 rows and pageSize 25,
    /// page 3 returns 10 items, totalPages 3, and totalCount 60.
    /// </summary>
    [Fact]
    [Trait("Scenario", "PLT-S36")]
    public void CreateFromAllItems_GivenSixtyRowsAndPageSizeTwentyFive_ReturnsExpectedLastPage()
    {
        var allRows = Enumerable.Range(1, 60).ToList();
        var thirdPageRequest = new PageRequest { Page = 3, PageSize = 25 };

        var pagedResponse = PagedResultFactory.CreateFromAllItems(allRows, thirdPageRequest);

        pagedResponse.IsSuccess.ShouldBeTrue();
        pagedResponse.Value.Items.Count.ShouldBe(10);
        pagedResponse.Value.Items[0].ShouldBe(51);
        pagedResponse.Value.Items[^1].ShouldBe(60);
        pagedResponse.Value.TotalPages.ShouldBe(3);
        pagedResponse.Value.TotalCount.ShouldBe(60);
        pagedResponse.Value.HasPreviousPage.ShouldBeTrue();
        pagedResponse.Value.HasNextPage.ShouldBeFalse();
    }

    /// <summary>
    /// PLT-S37 (Platform — Paging): Given pageSize 101 (above max 100),
    /// validation fails with PAGE_SIZE_TOO_LARGE (HTTP 422).
    /// </summary>
    [Fact]
    [Trait("Scenario", "PLT-S37")]
    public void Validate_GivenPageSizeAboveMaximum_ReturnsPageSizeTooLargeError()
    {
        var oversizedPageRequest = new PageRequest { Page = 1, PageSize = 101 };

        var validationResult = oversizedPageRequest.Validate();

        validationResult.IsFailure.ShouldBeTrue();
        validationResult.Error.Code.ShouldBe(ErrorCodes.PageSizeTooLarge);
        ErrorCatalog.Resolve(validationResult.Error.Code).HttpStatus.ShouldBe(422);
    }

    /// <summary>
    /// PLT-S38 (Platform — Paging): Given a sort on a field not in the whitelist,
    /// parsing fails with SORT_FIELD_INVALID (HTTP 422).
    /// </summary>
    [Fact]
    [Trait("Scenario", "PLT-S38")]
    public void Parse_GivenNonWhitelistedSortField_ReturnsSortFieldInvalidError()
    {
        var parseResult = SortQueryParser.Parse("passwordHash:asc", AllowedEmployeeSortFields);

        parseResult.IsFailure.ShouldBeTrue();
        parseResult.Error.Code.ShouldBe(ErrorCodes.SortFieldInvalid);
        ErrorCatalog.Resolve(parseResult.Error.Code).HttpStatus.ShouldBe(422);
    }

    /// <summary>
    /// PLT-S39 (Platform — Paging): Given two rows with equal sort values,
    /// ordering stays stable across pages via the Id tie-break.
    /// </summary>
    [Fact(Skip = "PENDING")]
    [Trait("Scenario", "PLT-S39")]
    public void Query_GivenEqualSortValues_OrdersStablyByIdAcrossPages()
    {
        // Pending: EF Core SQL Server integration test (implemented with Phase 0.4).
    }

    /// <summary>
    /// PLT-S40 (Platform — Paging): Given a contains filter containing %,
    /// the % character is matched literally instead of acting as a wildcard.
    /// </summary>
    [Fact(Skip = "PENDING")]
    [Trait("Scenario", "PLT-S40")]
    public void ContainsFilter_GivenPercentSign_MatchesLiterally()
    {
        // Pending: EF Core SQL Server integration test (implemented with Phase 0.4).
    }

    /// <summary>
    /// PLT-S41 (Platform — Paging): Given scope plus filter specifications,
    /// generated SQL applies both predicates and excludes soft-deleted rows.
    /// </summary>
    [Fact(Skip = "PENDING")]
    [Trait("Scenario", "PLT-S41")]
    public void Specification_GivenScopeAndFilter_GeneratesCombinedSqlExcludingDeletedRows()
    {
        // Pending: EF Core SQL Server integration test (implemented with Phase 0.4).
    }

    /// <summary>
    /// PLT-S42 (Platform — Paging): Given a page beyond the last page (page 99 of 3),
    /// returns an empty items list while keeping total count and total pages.
    /// </summary>
    [Fact]
    [Trait("Scenario", "PLT-S42")]
    public void CreateFromAllItems_GivenPageBeyondLast_ReturnsEmptyItems()
    {
        var allRows = Enumerable.Range(1, 60).ToList();
        var beyondLastPageRequest = new PageRequest { Page = 99, PageSize = 25 };

        var pagedResponse = PagedResultFactory.CreateFromAllItems(allRows, beyondLastPageRequest);

        pagedResponse.IsSuccess.ShouldBeTrue();
        pagedResponse.Value.Items.ShouldBeEmpty();
        pagedResponse.Value.TotalCount.ShouldBe(60);
        pagedResponse.Value.TotalPages.ShouldBe(3);
    }

    /// <summary>
    /// PLT-S43 (Platform — Paging): Given a tampered keyset cursor,
    /// decoding fails with INVALID_CURSOR (HTTP 422).
    /// </summary>
    [Fact]
    [Trait("Scenario", "PLT-S43")]
    public void Decode_GivenTamperedCursor_ReturnsInvalidCursorError()
    {
        var cursorCodec = new KeysetCursorCodec(TestCursorSigningKey);
        var validCursor = cursorCodec.Encode("2026-12-22|01950000-0000-7000-8000-000000000001");
        var tamperedCursor = $"{validCursor}x";

        var decodeResult = cursorCodec.Decode(tamperedCursor);

        decodeResult.IsFailure.ShouldBeTrue();
        decodeResult.Error.Code.ShouldBe(ErrorCodes.InvalidCursor);
        ErrorCatalog.Resolve(decodeResult.Error.Code).HttpStatus.ShouldBe(422);
    }

    [Fact]
    public void EncodeAndDecode_GivenValidPayload_RoundTripsOriginalValue()
    {
        var cursorCodec = new KeysetCursorCodec(TestCursorSigningKey);
        const string expectedPayload = "2026-12-22|01950000-0000-7000-8000-000000000001";

        var encodedCursor = cursorCodec.Encode(expectedPayload);
        var decodeResult = cursorCodec.Decode(encodedCursor);

        decodeResult.IsSuccess.ShouldBeTrue();
        decodeResult.Value.ShouldBe(expectedPayload);
    }

    [Fact]
    public void Parse_GivenValidMultiFieldSort_ReturnsOrderedInstructions()
    {
        var parseResult = SortQueryParser.Parse("displayName:asc,createdUtc:desc", AllowedEmployeeSortFields);

        parseResult.IsSuccess.ShouldBeTrue();
        parseResult.Value.Count.ShouldBe(2);
        parseResult.Value[0].ShouldBe(new SortInstruction("displayName", PagingSortDirection.Ascending));
        parseResult.Value[1].ShouldBe(new SortInstruction("createdUtc", PagingSortDirection.Descending));
    }

    [Fact]
    public void EscapeForSqlLike_GivenWildcardCharacters_EscapesBracketPercentAndUnderscore()
    {
        var escapedText = LikePatternEscaper.EscapeForSqlLike("100%_done[1]");

        escapedText.ShouldBe("100[%][_]done[[]1]");
    }
}
