using System.Reflection;
using Basemix.Tests.sdk;
using Shouldly;
using IndexPage = Basemix.Index.IndexViewModel;

namespace Basemix.Tests.UI.Pages;

public class IndexTests : ViewModelTests<IndexPage>
{
    protected override IndexPage CreatePage() => new();

    [Fact]
    public void Version_is_loaded_from_assembly_informational_version()
    {
        var informationalVersion = typeof(IndexPage).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!
            .InformationalVersion;
        var expected = informationalVersion.Split('+')[0];

        this.Page.Version.ShouldBe(expected);
    }
}
