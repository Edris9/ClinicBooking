using System.Reflection;
using System.Xml.Linq;
using ClinicBooking.Stt;
using ClinicBooking.Stt.Button;
using Xunit;

public sealed class SttArchitectureTests
{
    private static readonly HashSet<string> AllowedPackages =
    [
        "NAudio",
        "Whisper.net",
        "Whisper.net.Runtime",
        "Whisper.net.Runtime.Cuda12"
    ];

    [Fact]
    public void ApiProjectReferencesOnlyApprovedPackagesAndNoClinicBookingProjects()
    {
        AssertProjectReferencesOnlyAllowedPackages(
            "ClinicBooking.Stt.Api.csproj",
            AllowedPackages);
        AssertProjectReferencesOnlyAllowedPackages(
            "ClinicBooking.Stt.Button.csproj",
            new HashSet<string> { "MudBlazor" });

        AssertNoForbiddenAssemblyReferences(typeof(SttOptions).Assembly);
        AssertNoForbiddenAssemblyReferences(typeof(SttClientOptions).Assembly);
    }

    private static void AssertProjectReferencesOnlyAllowedPackages(
        string fileName,
        HashSet<string> allowedPackages)
    {
        var projectPath = Path.Combine(
            AppContext.BaseDirectory,
            "Architecture",
            fileName);
        var project = XDocument.Load(projectPath);
        var packageReferences = project.Descendants("PackageReference")
            .Select(element => (string?)element.Attribute("Include"))
            .Where(name => name is not null)
            .ToArray();

        Assert.Empty(project.Descendants("ProjectReference"));
        Assert.All(packageReferences, package =>
            Assert.Contains(package!, allowedPackages));
    }

    private static void AssertNoForbiddenAssemblyReferences(Assembly assembly)
    {
        var forbiddenAssemblyReferences = assembly
            .GetReferencedAssemblies()
            .Select(referenced => referenced.Name!)
            .Where(name =>
                name.StartsWith("ClinicBooking.", StringComparison.Ordinal) ||
                name.StartsWith("MediatR", StringComparison.Ordinal) ||
                name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal))
            .ToArray();

        Assert.Empty(forbiddenAssemblyReferences);
    }
}
