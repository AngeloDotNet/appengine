using AppEngine.Results;

namespace AppEngine.Results.Abstractions.Tests;

public class ResultTests
{
    private static readonly ValidationError Error = new("name", "ERROR_NAME");

    [Fact]
    public void Ok_has_no_failure_data()
    {
        var result = Result.Ok();

        Assert.True(result.Success);
        Assert.Equal(FailureReason.None, result.FailureReason);
        Assert.Null(result.ErrorKey);
        Assert.Null(result.Exception);
        Assert.Empty(result.ValidationErrors);
    }

    [Fact]
    public void Fail_keeps_key_and_detail()
    {
        var result = Result<int>.Fail(FailureReason.Conflict, "ERROR_KEY", "detail");

        Assert.False(result.Success);
        Assert.Equal(FailureReason.Conflict, result.FailureReason);
        Assert.Equal("ERROR_KEY", result.ErrorKey);
        Assert.Equal("detail", result.ErrorDetail);
    }

    [Fact]
    public void Fail_with_an_exception_exposes_no_text_from_it()
    {
        var exception = new InvalidOperationException("secret table name");

        var result = Result.Fail(FailureReason.Conflict, exception);

        Assert.Same(exception, result.Exception);
        Assert.Null(result.ErrorKey);
        Assert.Null(result.ErrorDetail);
    }

    [Theory]
    [InlineData(FailureReason.None)]
    [InlineData((FailureReason)999)]
    public void Fail_rejects_a_missing_or_unknown_reason(FailureReason reason)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Result.Fail(reason));
        Assert.Throws<ArgumentOutOfRangeException>(() => Result<int>.Fail(reason, new InvalidOperationException()));
    }

    [Fact]
    public void Fail_rejects_a_null_exception()
        => Assert.Throws<ArgumentNullException>(() => Result.Fail(FailureReason.Generic, (Exception)null!));

    [Fact]
    public void Invalid_copies_the_errors()
    {
        var errors = new List<ValidationError> { Error };

        var result = Result.Invalid(errors, "ERROR_KEY");
        errors.Clear();

        Assert.Equal(FailureReason.Validation, result.FailureReason);
        Assert.Equal("ERROR_KEY", result.ErrorKey);
        Assert.Equal([Error], result.ValidationErrors);
    }

    [Fact]
    public void Invalid_rejects_no_errors_or_a_null_one()
    {
        Assert.Throws<ArgumentNullException>(() => Result.Invalid(null!));
        Assert.Throws<ArgumentException>(() => Result.Invalid([]));
        Assert.Throws<ArgumentException>(() => Result<int>.Invalid([null!]));
    }

    [Fact]
    public void A_content_converts_to_a_successful_result()
    {
        Result<string> result = "value";

        Assert.True(result.TryGetContent(out var content));
        Assert.Equal("value", content);
    }

    [Fact]
    public void A_failure_converts_to_a_result_with_content_type()
    {
        Result<int> result = Result.Fail(FailureReason.NotFound, "ERROR_KEY");

        Assert.False(result.TryGetContent(out _));
        Assert.Equal(FailureReason.NotFound, result.FailureReason);
        Assert.Equal("ERROR_KEY", result.ErrorKey);
    }

    [Fact]
    public void A_success_without_content_has_nothing_to_get()
    {
        Result<string> result = Result.Ok();

        Assert.True(result.Success);
        Assert.False(result.TryGetContent(out _));
        Assert.True(result.Map(value => value.Length).Success);
    }

    [Fact]
    public void A_success_without_content_has_nothing_to_get_of_a_value_type()
    {
        Result<int> converted = Result.Ok();
        var mapped = Result<string?>.Ok(null).Map(value => value!.Length);
        var chained = mapped.Map(value => value + 1);

        Assert.All([converted, mapped, chained], result =>
        {
            Assert.True(result.Success);
            Assert.False(result.TryGetContent(out _));
        });
        Assert.True(Result<int>.Ok(0).TryGetContent(out _));
    }

    [Fact]
    public void Map_converts_the_content_or_keeps_the_failure()
    {
        var mapped = Result<string>.Ok("abc").Map(value => value.Length);
        var failed = Result<string>.Invalid([Error]).Map<string, int>(_ => throw new InvalidOperationException());

        Assert.Equal(3, mapped.Content);
        Assert.Equal(FailureReason.Validation, failed.FailureReason);
        Assert.Equal([Error], failed.ValidationErrors);
    }

    [Fact]
    public void MapPaginated_keeps_the_pagination()
    {
        var result = Result<PaginatedList<int>>.Ok(new([1, 2], 7, 2, 2));

        var mapped = result.MapPaginated(value => value * 10);

        Assert.Equal([10, 20], mapped.Content!.Items);
        Assert.Equal((7, 2, 2), (mapped.Content.TotalCount, mapped.Content.PageNumber, mapped.Content.PageSize));
    }
}
