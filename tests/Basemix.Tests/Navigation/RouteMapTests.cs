using Basemix.Shared;
using Shouldly;

namespace Basemix.Tests.Navigation;

public class RouteMapTests
{
    [Theory]
    [InlineData("/owners", "//owners")]
    [InlineData("/settings", "//settings")]
    [InlineData("/settings/death-reasons", "settings-death-reasons")]
    [InlineData("/stats", "//statistics")]
    [InlineData("/tools", "//tools")]
    [InlineData("/import/ratrecords", "import-ratrecords")]
    [InlineData("/rats", "//rats")]
    [InlineData("/litters", "//litters")]
    [InlineData("/rats/12/updates", "rat-updates?id=12")]
    [InlineData("/rats/12/edit", "rat-edit?id=12")]
    [InlineData("/rats/12", "rat?id=12")]
    [InlineData("/litters/12/edit", "litter-edit?id=12")]
    [InlineData("/litters/12", "litter?id=12")]
    [InlineData("/owners/12/edit", "owner-edit?id=12")]
    [InlineData("/owners/12", "owner?id=12")]
    public void Maps_known_routes(string uri, string expected)
    {
        RouteMap.Map(uri).ShouldBe(expected);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/unknown")]
    [InlineData("/rats/abc")]
    [InlineData("/owners/1/unknown")]
    public void Unknown_routes_throw(string uri)
    {
        Should.Throw<NotSupportedException>(() => RouteMap.Map(uri));
    }
}
