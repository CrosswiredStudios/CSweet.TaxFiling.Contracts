using CSweet.TaxFiling.Contracts;

public class OriginTests
{
    [Theory]
    [InlineData("http://127.0.0.1", false)]
    [InlineData("http://example.com", true)]
    [InlineData("https://name:secret@example.com", false)]
    [InlineData("https://example.com/test", false)]
    [InlineData("https://example.com/?foo", true)]
    [InlineData("file:///tmp", true)]
    public void InvalidEndpointIsRejectedBeforeSending(string url, bool local)
    {
        Assert.Throws<ArgumentException>(() => new FilingClient(new Uri(url), Guid.NewGuid(), new string('A', 64), local));
    }
    [Fact]
    public void NoDefaultOperatorRequired()
    {
        using var client = new FilingClient(new Uri("https://private.example"), Guid.NewGuid(), new string('A', 64));
    }
}
