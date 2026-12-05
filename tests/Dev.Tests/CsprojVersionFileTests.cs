using Xunit;

namespace Dev.Tests;

public sealed class CsprojVersionFileTests
{
    private const string WithPackageReference = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <PackageReference Include="Foo"><Version>9.0.0</Version></PackageReference>
          </ItemGroup>
          <PropertyGroup>
            <!-- <Version>0.1.0</Version> -->
            <Version>1.2.3</Version>
          </PropertyGroup>
        </Project>
        """;

    [Fact]
    public void Parse_reads_the_property_group_version_not_package_references_or_comments()
    {
        var read = CsprojVersionFile.Parse("a.csproj", WithPackageReference);
        Assert.Equal("1.2.3", read.RawVersion);
        Assert.Null(read.SkipReason);
    }

    [Fact]
    public void Rewrite_changes_only_the_project_version()
    {
        var updated = CsprojVersionFile.Rewrite(WithPackageReference, new SemVer("1.3.0"));

        Assert.Equal(
            WithPackageReference.Replace("<Version>1.2.3</Version>", "<Version>1.3.0</Version>"),
            updated);
    }

    [Fact]
    public void Rewrite_writes_dollar_signs_literally()
    {
        var csproj = "<Project><PropertyGroup><Version>1.0.0</Version></PropertyGroup></Project>";
        var updated = CsprojVersionFile.Rewrite(csproj, new SemVer("1.1.0-$&"));
        Assert.Equal("<Project><PropertyGroup><Version>1.1.0-$&</Version></PropertyGroup></Project>", updated);
    }

    [Theory]
    [InlineData("<Version></Version>")]
    [InlineData("<Version>*</Version>")]
    [InlineData("<Version>1.0.99999999999</Version>")]
    public void Parse_treats_empty_wildcard_and_overflowing_versions_as_malformed(string tag)
    {
        var read = CsprojVersionFile.Parse("a.csproj", $"<Project><PropertyGroup>{tag}</PropertyGroup></Project>");
        Assert.Equal("malformed_version", read.SkipReason);
        Assert.Null(read.Version);
    }

    [Fact]
    public void Parse_without_a_property_group_version_reports_no_version_tag()
    {
        var read = CsprojVersionFile.Parse("a.csproj",
            "<Project><ItemGroup><PackageReference Include=\"Foo\"><Version>9.0.0</Version></PackageReference></ItemGroup></Project>");
        Assert.Equal("no_version_tag", read.SkipReason);
    }
}

public sealed class ArgumentReceiverTests
{
    [Theory]
    [InlineData(new[] { "vc" }, 0)]
    [InlineData(new[] { "b", "vc" }, 1)]
    [InlineData(new[] { "c", "b", "sync" }, 2)]
    [InlineData(new[] { "v", "b" }, 0)]
    [InlineData(new[] { "b", "c" }, 0)]
    public void Arguments_go_to_the_first_builtin_that_takes_them(string[] tokens, int expected)
    {
        Assert.Equal(expected, CommandCatalog.ArgumentReceiver(tokens, null));
    }

    [Fact]
    public void Config_entries_resolve_through_their_builtin()
    {
        var config = new List<CommandsConfigEntry>
        {
            new() { Name = "build", BuiltIn = "build" },
            new() { Name = "release", BuiltIn = "bump-commit" },
            new() { Name = "deploy", Windows = "deploy.cmd" },
        };
        Assert.Equal(2, CommandCatalog.ArgumentReceiver(new[] { "deploy", "build", "release" }, config));
    }
}
