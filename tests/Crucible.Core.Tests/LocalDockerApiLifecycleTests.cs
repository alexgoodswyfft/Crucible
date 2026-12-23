using System.Text.Json;
using Crucible.Infrastructure;
using Xunit;

namespace Crucible.Core.Tests;

public sealed class LocalDockerApiLifecycleTests
{
    private const string Stack = "svc-test";
    private const string StackName = "organization/crucible-local/" + Stack;
    private const string Deployment = "12345678123456781234567812345678";
    private const string Endpoint = "unix:///run/docker.sock";
    private const string ImageId = "sha256:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string ContainerId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
    private const string Provider = "urn:pulumi:" + Stack + "::crucible-local::pulumi:providers:docker::local-docker";

    [Fact]
    public void RecoversExactOwnershipFromTheCheckpointAndRetainsItThroughTagCleanup()
    {
        var target = new LocalDeploymentTarget(Stack, "sample-api", Deployment);
        using var live = Checkpoint(target);
        var (ownership, requiresDestroy) = LocalDeploymentCheckpoint.ReadOwnership(live.RootElement, StackName, Endpoint, target);

        Assert.True(requiresDestroy);
        Assert.Equal(new LocalDeploymentOwnership(Deployment, ImageId, ContainerId), ownership);

        using var empty = JsonDocument.Parse($$$"""
            {
              "version":3,
              "checkpoint":{"stack":"{{{StackName}}}","latest":{"manifest":{}} }
            }
            """);
        var (afterDestroy, requiresRetry) = LocalDeploymentCheckpoint.ReadOwnership(empty.RootElement, StackName, Endpoint, target);

        Assert.False(requiresRetry);
        Assert.Equal(ownership, ownership.Merge(afterDestroy));
    }

    [Theory]
    [InlineData("foreign-endpoint")]
    [InlineData("foreign-tag")]
    [InlineData("foreign-resource")]
    [InlineData("pending")]
    public void RefusesAnUnexpectedProviderResourceOrIncompleteOperation(string change)
    {
        var target = new LocalDeploymentTarget(Stack, "sample-api", Deployment);
        using var state = Checkpoint(target, change);

        Assert.Throws<LocalStackException>(() => LocalDeploymentCheckpoint.ReadOwnership(state.RootElement, StackName, Endpoint, target));
    }

    [Fact]
    public void RefusesDockerMatchesWithoutCorroboratingExactIdsAndTag()
    {
        var target = new LocalDeploymentTarget(Stack, "sample-api", Deployment);
        var unrecorded = new LocalDeploymentOwnership(Deployment, null, null);
        var recorded = new LocalDeploymentOwnership(Deployment, ImageId, ContainerId);
        var noMatches = new HashSet<string>(StringComparer.Ordinal);
        var matchingContainers = new HashSet<string>([ContainerId], StringComparer.Ordinal);
        var matchingTags = new HashSet<string>([target.ImageName], StringComparer.Ordinal);

        LocalDeploymentDocker.RequireKnownInventory(noMatches, noMatches, target, unrecorded);
        LocalDeploymentDocker.RequireKnownInventory(matchingContainers, matchingTags, target, recorded);
        LocalDeploymentDocker.RequireKnownInventory(noMatches, matchingTags, target, recorded);
        Assert.Throws<LocalStackException>(() => LocalDeploymentDocker.RequireKnownInventory(matchingContainers, noMatches, target, unrecorded));
        var conflictingTag = Assert.Throws<LocalStackException>(() =>
            LocalDeploymentDocker.RequireKnownInventory(noMatches, matchingTags, target, unrecorded));
        Assert.Contains(target.ImageName, conflictingTag.Message, StringComparison.Ordinal);
        Assert.Throws<LocalStackException>(() => LocalDeploymentDocker.RequireKnownInventory(
            new HashSet<string>([new string('c', 64)], StringComparer.Ordinal), matchingTags, target, recorded));
        Assert.Throws<LocalStackException>(() => LocalDeploymentDocker.RequireKnownInventory(
            matchingContainers, new HashSet<string>(["crucible/sample-api:other"], StringComparer.Ordinal), target, recorded));
    }

    [Fact]
    public void RefusesToReplacePreviouslyRecordedResourceIds()
    {
        var retained = new LocalDeploymentOwnership(Deployment, ImageId, ContainerId);
        var conflict = retained with { ImageId = "sha256:" + new string('c', 64) };

        Assert.Throws<LocalStackException>(() => retained.Merge(conflict));
    }

    [Theory]
    [InlineData("""{"8080/tcp":[{"HostIp":"127.0.0.1","HostPort":"49152"}]}""", 49152)]
    [InlineData("""{"8080/tcp":[{"HostIp":"127.0.0.1","HostPort":"49152"}],"9000/tcp":null}""", 49152)]
    [InlineData("""{"8080/tcp":[{"HostIp":"127.0.0.1","HostPort":"0"}]}""", null)]
    [InlineData("""{"8080/tcp":[{"HostIp":"127.0.0.1","HostPort":"65536"}]}""", null)]
    [InlineData("""{"8080/tcp":[{"HostIp":"0.0.0.0","HostPort":"49152"}]}""", null)]
    [InlineData("""{"8080/tcp":[{"HostIp":"::1","HostPort":"49152"}]}""", null)]
    [InlineData("""{"8080/tcp":[{"HostIp":"127.0.0.1","HostPort":"49152"},{"HostIp":"::","HostPort":"49152"}]}""", null)]
    [InlineData("""{"8080/tcp":[{"HostIp":"127.0.0.1","HostPort":"49152"}],"9000/tcp":[{"HostIp":"0.0.0.0","HostPort":"49153"}]}""", null)]
    [InlineData("""{"8080/udp":[{"HostIp":"127.0.0.1","HostPort":"49152"}]}""", null)]
    public void ReportsOnlyOneActualIpv4LoopbackBinding(string json, int? expected)
    {
        using var document = JsonDocument.Parse(json);

        Assert.Equal(expected, LocalDeploymentDocker.ReadLoopbackPort(document.RootElement));
    }

    private static JsonDocument Checkpoint(LocalDeploymentTarget target, string? change = null)
    {
        var providerHost = change == "foreign-endpoint" ? "unix:///other.sock" : Endpoint;
        var tag = change == "foreign-tag" ? "crucible/sample-api:other" : target.ImageName;
        var additional = change == "foreign-resource" ? """,{"type":"docker:index/volume:Volume","id":"foreign"}""" : string.Empty;
        var pending = change == "pending" ? """[{"type":"creating"}]""" : "[]";
        return JsonDocument.Parse($$$"""
            {
              "version":3,
              "checkpoint":{
                "stack":"{{{StackName}}}",
                "latest":{
                  "manifest":{},
                  "resources":[
                    {"type":"pulumi:pulumi:Stack","urn":"urn:pulumi:{{{Stack}}}::crucible-local::pulumi:pulumi:Stack::crucible-local-{{{Stack}}}"},
                    {"type":"pulumi:providers:docker","urn":"{{{Provider}}}","id":"provider","inputs":{"host":"{{{providerHost}}}"}},
                    {"type":"docker:index/image:Image","urn":"urn:pulumi:{{{Stack}}}::crucible-local::docker:index/image:Image::api-image",
                      "provider":"{{{Provider}}}::provider","id":"{{{tag}}}","outputs":{"repoDigest":"{{{ImageId}}}"}},
                    {"type":"docker:index/container:Container","urn":"urn:pulumi:{{{Stack}}}::crucible-local::docker:index/container:Container::api-container",
                      "provider":"{{{Provider}}}::provider","id":"{{{ContainerId}}}","inputs":{"name":"{{{target.ContainerName}}}","image":"{{{ImageId}}}"}}{{{additional}}}
                  ],
                  "pending_operations":{{{pending}}}
                }
              }
            }
            """);
    }
}
