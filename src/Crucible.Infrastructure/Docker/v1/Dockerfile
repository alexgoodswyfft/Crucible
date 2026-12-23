FROM docker.io/library/buildpack-deps:noble-curl@sha256:02a8f5c7f6c0ffcc3241a0eb1680adead4a96b9ddec0917a1b0ec0642333f8c7 AS sdk
ARG TARGETARCH

# Archive hashes are from Microsoft's .NET 10 release metadata.
RUN set -eu; \
    case "$TARGETARCH" in \
        amd64) rid=linux-x64; hash=8b338a75393d4e3d1b0fbd9030dacfe6a4c6701c923f9734b92e8716bd44ca95dcf8c0e9278a4950b4295d51d2d1ce09009e9fbfdc5cbb3236f1e2a76b8f4e12 ;; \
        arm64) rid=linux-arm64; hash=133e39409efcb02806a03e624dcdab4a154814addf0d5af9c404fd67f55ee2755632134b7dd53c6153d71df5e47dd4ad73710862c8d0a28f8abc0fc2e70844a8 ;; \
        *) echo "Unsupported Crucible SDK architecture: $TARGETARCH" >&2; exit 1 ;; \
    esac; \
    curl --fail --show-error --silent --location --retry 3 --output /tmp/dotnet-sdk.tar.gz \
        "https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.116/dotnet-sdk-10.0.116-$rid.tar.gz"; \
    printf '%s  %s\n' "$hash" /tmp/dotnet-sdk.tar.gz | sha512sum --check; \
    mkdir /dotnet; \
    tar --extract --gzip --no-same-owner --file /tmp/dotnet-sdk.tar.gz --directory /dotnet; \
    rm /tmp/dotnet-sdk.tar.gz

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble@sha256:48d998547a4ababd526e52f9d11420393ca8671648025978813ec7f46feae8b4 AS runtime
FROM runtime AS build
COPY --from=sdk /dotnet /opt/crucible-dotnet
ENV DOTNET_ROOT=/opt/crucible-dotnet \
    DOTNET_NOLOGO=true \
    DOTNET_CLI_TELEMETRY_OPTOUT=true \
    PATH="/opt/crucible-dotnet:${PATH}"
WORKDIR /service
COPY .editorconfig global.json Directory.Build.props Directory.Packages.props NuGet.Config ./
COPY src/ ./src/
RUN set -eu; \
    version="$(dotnet --version)"; \
    printf 'Selected SDK: %s\n' "$version"; \
    test "$version" = 10.0.116; \
    dotnet restore "{{ProjectPath}}" --configfile NuGet.Config -p:Configuration=Release; \
    dotnet publish "{{ProjectPath}}" --configuration Release --no-restore --no-self-contained --output /publish -p:UseAppHost=false; \
    test -f "/publish/{{AssemblyName}}.dll"

FROM runtime AS api
ARG CRUCIBLE_STACK
ARG CRUCIBLE_DEPLOYMENT
LABEL io.crucible.stack=$CRUCIBLE_STACK io.crucible.deployment=$CRUCIBLE_DEPLOYMENT
WORKDIR /app
COPY --from=build /publish/ ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "{{AssemblyName}}.dll"]
