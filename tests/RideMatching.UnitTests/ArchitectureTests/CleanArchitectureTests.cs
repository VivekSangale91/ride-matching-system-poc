using FluentAssertions;
using NetArchTest.Rules;
using Xunit;

namespace RideMatching.UnitTests.ArchitectureTests;

public class CleanArchitectureTests
{
    private const string DomainNamespace = "RideMatching.Domain";
    private const string ApplicationNamespace = "RideMatching.Application";
    private const string InfrastructureNamespace = "RideMatching.Infrastructure";
    private const string ApiNamespace = "RideMatching.Api";

    [Fact]
    public void Domain_ShouldNotHaveDependencyOnOtherProjects()
    {
        var assembly = typeof(Domain.Entities.Driver).Assembly;

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(ApplicationNamespace, InfrastructureNamespace, ApiNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void Application_ShouldNotHaveDependencyOnInfrastructureOrApi()
    {
        var assembly = typeof(Application.DTOs.DriverDto).Assembly;

        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(InfrastructureNamespace, ApiNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }
}
