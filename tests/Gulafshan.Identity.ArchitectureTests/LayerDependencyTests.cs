using FluentAssertions;
using NetArchTest.Rules;

namespace Gulafshan.Identity.ArchitectureTests;

public class LayerDependencyTests
{
    private const string DomainNamespace = "Gulafshan.Identity.Domain";
    private const string ApplicationNamespace = "Gulafshan.Identity.Application";
    private const string InfrastructureNamespace = "Gulafshan.Identity.Infrastructure";
    private const string ApiNamespace = "Gulafshan.Identity.API";

    [Fact]
    public void Domain_Should_Not_HaveDependencyOn_Application()
    {
        var result = Types.InAssembly(typeof(Domain.Primitives.Result).Assembly)
            .ShouldNot().HaveDependencyOn(ApplicationNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void Domain_Should_Not_HaveDependencyOn_Infrastructure()
    {
        var result = Types.InAssembly(typeof(Domain.Primitives.Result).Assembly)
            .ShouldNot().HaveDependencyOn(InfrastructureNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void Application_Should_Not_HaveDependencyOn_Infrastructure()
    {
        var result = Types.InAssembly(typeof(Application.DependencyInjection).Assembly)
            .ShouldNot().HaveDependencyOn(InfrastructureNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }

    [Fact]
    public void Handlers_Should_BeSealed()
    {
        var result = Types.InAssembly(typeof(Application.DependencyInjection).Assembly)
            .That().HaveNameEndingWith("Handler")
            .Should().BeSealed()
            .GetResult();

        result.IsSuccessful.Should().BeTrue();
    }
}
