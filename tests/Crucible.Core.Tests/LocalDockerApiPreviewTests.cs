using System.Text.Json;
using Crucible.Infrastructure;
using Pulumi.Automation;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class LocalDockerApiPreviewTests
{
    private const string Stack = "organization/crucible-local/service";
    private const string ImageUrn = "urn:pulumi:service::crucible-local::docker:index/image:Image::api-image";
    private const string ContainerUrn = "urn:pulumi:service::crucible-local::docker:index/container:Container::api-container";

    [Fact]
    public void ReportsCreateOnlyForTheTwoProgramWorkloads()
    {
        var actions = new PreviewActions();
        actions.Observe("pulumi:providers:docker", "provider", OperationType.Create);
        actions.Observe("docker:index/image:Image", ImageUrn, OperationType.Create);
        actions.Observe("docker:index/container:Container", ContainerUrn, OperationType.Create);

        Assert.Equal("create", actions.ImageAction);
        Assert.Equal("create", actions.ContainerAction);
    }

    [Fact]
    public void RefusesMissingOrNonCreateWorkloadEvents()
    {
        var actions = new PreviewActions();
        actions.Observe("docker:index/image:Image", "unrelated-image", OperationType.Create);
        actions.Observe("docker:index/container:Container", ContainerUrn, OperationType.Update);

        Assert.Throws<LocalStackException>(() => actions.ImageAction);
        Assert.Throws<LocalStackException>(() => actions.ContainerAction);
    }

    [Theory]
    [InlineData("""{"manifest":{}}""")]
    [InlineData("""{"manifest":{},"resources":[],"pending_operations":[]}""")]
    [InlineData("""{"manifest":{},"resources":[{"type":"pulumi:pulumi:Stack"}]}""")]
    public void AcceptsAValidCheckpointWithNoWorkloads(string deployment)
    {
        using var checkpoint = BuildCheckpoint(deployment);

        LocalDockerApiPreview.RequireFreshDeployment(checkpoint.RootElement, Stack);
    }

    [Theory]
    [InlineData("""{"manifest":{},"resources":[{"type":"docker:index/container:Container","id":"existing"}]}""")]
    [InlineData("""{"manifest":{},"resources":[{"type":"pulumi:providers:docker"}]}""")]
    [InlineData("""{"manifest":{},"pending_operations":[{"type":"creating"}]}""")]
    [InlineData("""{"manifest":{},"resources":null}""")]
    [InlineData("""{"resources":[]}""")]
    public void RejectsExistingOrAmbiguousDeploymentMetadata(string deployment)
    {
        using var checkpoint = BuildCheckpoint(deployment);

        Assert.Throws<LocalStackException>(() => LocalDockerApiPreview.RequireFreshDeployment(checkpoint.RootElement, Stack));
    }

    [Fact]
    public void RejectsACheckpointFromAnotherStack()
    {
        using var checkpoint = BuildCheckpoint("""{"manifest":{}}""");

        Assert.Throws<LocalStackException>(() => LocalDockerApiPreview.RequireFreshDeployment(checkpoint.RootElement, "unrelated"));
    }

    private static JsonDocument BuildCheckpoint(string deployment) =>
        JsonDocument.Parse($$$"""{"version":3,"checkpoint":{"stack":"{{{Stack}}}","latest":{{{deployment}}}}}""");
}
