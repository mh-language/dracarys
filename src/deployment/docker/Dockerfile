# Dracarys image, first version (F05-T09, F05-E06): the HTTP API, the MHL 3.5.1
# runtime with the bundled SQLite extension, the agents' sources and the .NET SDK
# and runtimes that build and run the automations. Phase 10 (F10-T01) completes
# it with the AI CLIs and /opt/dracarys/image-manifest.json.
#
# Build from the repository root (the build context):
#
#   docker build -f src/deployment/docker/Dockerfile \
#     --build-arg DRACARYS_DOTNET_SDK_VERSION=10.0 \
#     --build-arg DRACARYS_DOTNET_RUNTIMES=8.0 \
#     -t dracarys:dev .
#
# Build arguments:
# - DRACARYS_DOTNET_SDK_VERSION (required): the .NET SDK that builds the
#   automations, as a channel (10.0) or an exact version (10.0.100). It must suit
#   the enabled projects and the image architecture. Without it, the first stage
#   stops the build with a message that cites the name.
# - DRACARYS_DOTNET_RUNTIMES (optional): Microsoft.NETCore.App runtimes of the
#   execution profiles, separated by commas, each a channel (8.0) or an exact
#   version (8.0.22). The SDK already brings the runtime of its own version.
#
# Both are installed with dotnet-install.sh next to the ASP.NET Core 11 runtime
# of the base image, which runs the API. No roll forward is configured: an
# automation runs on the runtime its profile names.
#
# The architecture is the target platform's (--platform linux/amd64 or
# linux/arm64). The image of the E2E stack is linux/amd64, to match the profile
# linux-dotnet8-x64 of the test automations. Under Rosetta (Docker Desktop on
# Apple silicon), the GNU tar of Ubuntu 26.04 cannot create nested directories,
# because its fix of CVE-2025-45582 uses openat2, which Rosetta does not
# implement. So the stages that only download and unpack run on the build
# platform, and Drogon extracts its versions with bsdtar (libarchive), the same
# tar that Windows ships as tar.exe (user decision of 2026-12-06).
#
# Layout:
#   /opt/dracarys/api      the published API (dotnet /opt/dracarys/api/Dracarys.Api.dll)
#   /opt/dracarys/agents   the MHL project of src/agents, the working directory
#   /opt/mhl/mhl           mhl 3.5.1, also on the PATH as /usr/local/bin/mhl
#   /opt/mhl/extensions    the bundle of src/deployment/extensions.pin.json, next
#                          to the binary, so that it loads without
#                          MHL_BUNDLED_EXTENSIONS
#   /usr/share/dotnet      the .NET installation: the base image's, plus the SDK
#                          and the runtimes of the arguments
#   /var/lib/dracarys      mount point of the instance's volume (DRACARYS_DATA_DIR),
#                          owned by the dracarys user
#
# Dockerfile.dockerignore, next to this file, keeps .mhl/, bin/ and obj/ out of
# the context: a project lock (.mhl/extensions.lock) would shadow the bundle.

# Fails early, before anything is downloaded, when the SDK version is missing,
# and checks the format of both arguments. The later stages copy its output, so
# the build cannot skip it.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/aspnet:11.0 AS arguments
ARG DRACARYS_DOTNET_SDK_VERSION
ARG DRACARYS_DOTNET_RUNTIMES
RUN <<'EOF'
set -eu
version='^[0-9]+\.[0-9]+(\.[0-9]+(-[0-9A-Za-z.-]+)?)?$'
sdk=$(printf '%s' "${DRACARYS_DOTNET_SDK_VERSION:-}" | tr -d '[:space:]')
if [ -z "$sdk" ]; then
  echo "the build argument DRACARYS_DOTNET_SDK_VERSION is required: give the .NET SDK version of the automations (for example, --build-arg DRACARYS_DOTNET_SDK_VERSION=10.0)" >&2
  exit 1
fi
if ! printf '%s' "$sdk" | grep -Eq "$version"; then
  echo "the build argument DRACARYS_DOTNET_SDK_VERSION: expected a channel (10.0) or a version (10.0.100)" >&2
  exit 1
fi
runtimes=""
for runtime in $(printf '%s' "${DRACARYS_DOTNET_RUNTIMES:-}" | tr ',' ' '); do
  if ! printf '%s' "$runtime" | grep -Eq "$version"; then
    echo "the build argument DRACARYS_DOTNET_RUNTIMES: expected channels (8.0) or versions (8.0.22) separated by commas" >&2
    exit 1
  fi
  runtimes="$runtimes $runtime"
done
mkdir -p /dracarys-build
printf '%s\n' "$sdk" > /dracarys-build/sdk
printf '%s\n' $runtimes > /dracarys-build/runtimes
EOF

# The API, built on the build platform: the output is portable IL, run with
# dotnet on any architecture.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS api-build
WORKDIR /src
COPY src/api/Directory.Build.props src/api/
COPY src/api/Dracarys.Api/Dracarys.Api.csproj src/api/Dracarys.Api/
RUN dotnet restore src/api/Dracarys.Api/Dracarys.Api.csproj -p:UseAppHost=false
COPY src/api/Dracarys.Api/ src/api/Dracarys.Api/
RUN dotnet publish src/api/Dracarys.Api/Dracarys.Api.csproj -c Release -o /out --no-restore -p:UseAppHost=false

# The SDK and the runtimes of the arguments, for the target architecture, by
# dotnet-install.sh. Only the versioned folders go to the image: the dotnet host
# and the license files of the base image stay.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS dotnet
ARG TARGETARCH
COPY --from=arguments /dracarys-build/ /tmp/dracarys-build/
RUN <<'EOF'
set -eu
case "$TARGETARCH" in
  amd64) architecture=x64 ;;
  arm64) architecture=arm64 ;;
  *) echo "no .NET for the architecture ${TARGETARCH}" >&2; exit 1 ;;
esac
curl -fsSL --retry 3 -o /tmp/dotnet-install.sh https://dot.net/v1/dotnet-install.sh
install() {
  target="$1"
  shift
  case "$target" in
    *.*.*) option=--version ;;
    *) option=--channel ;;
  esac
  bash /tmp/dotnet-install.sh --install-dir /opt/dotnet --os linux --architecture "$architecture" --no-path "$option" "$target" "$@"
}
install "$(cat /tmp/dracarys-build/sdk)"
for runtime in $(cat /tmp/dracarys-build/runtimes); do
  install "$runtime" --runtime dotnet
done
rm -f /opt/dotnet/dotnet /opt/dotnet/LICENSE.txt /opt/dotnet/ThirdPartyNotices.txt
EOF

# Operating system tools shared by the mhl stage and the final image:
# - GNU coreutils instead of the uutils ones that Ubuntu 26.04 ships by default:
#   Drogon's attempts depend on the GNU timeout (exit 124, 137 after -k, the
#   process group ended, fractional seconds; F05-T06, F00-T06);
# - git and bsdtar (libarchive-tools): Drogon materializes a version with git
#   archive and extracts it with bsdtar, which also creates nested directories
#   under Rosetta; the check below extracts one on the target platform;
# - tar, curl and ca-certificates (downloads), tzdata (the system time zones
#   that the .NET automations read; mhl has its own time zone database).
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
RUN <<'EOF'
set -eu
apt-get update
DEBIAN_FRONTEND=noninteractive apt-get install -y --no-install-recommends --allow-remove-essential \
  coreutils-from-gnu coreutils-from-uutils- \
  ca-certificates curl git libarchive-tools tar tzdata
rm -rf /var/lib/apt/lists/*
timeout --version | head -n 1 | grep -q 'GNU coreutils' || { echo "timeout is not the GNU coreutils one" >&2; exit 1; }
check=$(mktemp -d)
mkdir -p "$check/in/a/b" "$check/out"
echo ok > "$check/in/a/b/c"
bsdtar -cf "$check/nested.tar" -C "$check/in" a
bsdtar -xf "$check/nested.tar" -C "$check/out"
[ "$(cat "$check/out/a/b/c")" = ok ] || { echo "bsdtar cannot extract nested directories" >&2; exit 1; }
rm -rf "$check"
EOF

# mhl 3.5.1 from the v3.5.1 release of mh-language/mhl-core-runtime, checked
# against the sha256 of the release's checksums.txt, and the bundle of the
# extensions pin for the image architecture (the pin carries the package sha256).
# The archive has no folders, so its tar runs on the target platform.
FROM base AS mhl
ARG TARGETARCH
COPY src/deployment/extensions.pin.json /tmp/extensions.pin.json
RUN <<'EOF'
set -eu
version=3.5.1
case "$TARGETARCH" in
  amd64) sha256=b58848a774ebc5964326ab866398e8bac708b34f297e05d44bad3ee71e6dbf5a ;;
  arm64) sha256=df53c00cd1591ebd554b301668dbd909676c36154a7f9f847eddfe8f26221111 ;;
  *) echo "mhl ${version}: no linux build for the architecture ${TARGETARCH}" >&2; exit 1 ;;
esac
archive="mhl-${version}-linux-${TARGETARCH}.tar.gz"
curl -fsSL --retry 3 -o "/tmp/${archive}" "https://github.com/mh-language/mhl-core-runtime/releases/download/v${version}/${archive}"
echo "${sha256}  /tmp/${archive}" | sha256sum -c -
mkdir -p /opt/mhl
tar -xzf "/tmp/${archive}" -C /opt/mhl mhl LICENSE.md THIRD_PARTY_NOTICES.md
/opt/mhl/mhl extension bundle /tmp/extensions.pin.json --out /opt/mhl/extensions --target "linux/${TARGETARCH}"
rm -f "/tmp/${archive}"
EOF

FROM base AS final

# ASPNETCORE_HTTP_PORTS of the base image is cleared: the API listens only where
# ASPNETCORE_URLS says, a required variable (VARIABLES.md).
ENV ASPNETCORE_HTTP_PORTS="" \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1 \
    DOTNET_GENERATE_ASPNET_CERTIFICATE=false \
    NUGET_XMLDOC_MODE=skip

COPY --from=dotnet /opt/dotnet/ /usr/share/dotnet/
COPY --from=arguments /dracarys-build/ /tmp/dracarys-build/
RUN <<'EOF'
set -eu
has() {
  for installed in $1; do
    case "$installed" in
      "$2" | "$2".*) return 0 ;;
    esac
  done
  return 1
}
dotnet --list-sdks
dotnet --list-runtimes
sdk=$(cat /tmp/dracarys-build/sdk)
has "$(dotnet --list-sdks | awk '{print $1}')" "$sdk" || { echo "the .NET SDK ${sdk} is not installed" >&2; exit 1; }
for runtime in $(cat /tmp/dracarys-build/runtimes); do
  has "$(dotnet --list-runtimes | awk '$1 == "Microsoft.NETCore.App" {print $2}')" "$runtime" || { echo "the runtime Microsoft.NETCore.App ${runtime} is not installed" >&2; exit 1; }
done
has "$(dotnet --list-runtimes | awk '$1 == "Microsoft.AspNetCore.App" {print $2}')" 11.0 || { echo "the ASP.NET Core 11 runtime is missing" >&2; exit 1; }
rm -rf /tmp/dracarys-build /root/.dotnet
EOF

COPY --from=mhl /opt/mhl /opt/mhl
COPY --from=api-build /out /opt/dracarys/api
COPY src/agents /opt/dracarys/agents

# The non-root user (uid 1000, which replaces the ubuntu user of the base image)
# and the mount point of the volume, which a new named volume inherits.
RUN <<'EOF'
set -eu
ln -s /opt/mhl/mhl /usr/local/bin/mhl
userdel --remove ubuntu 2>/dev/null || true
groupadd --gid 1000 dracarys
useradd --uid 1000 --gid dracarys --create-home --home-dir /home/dracarys --shell /bin/bash dracarys
mkdir -p /var/lib/dracarys
chown dracarys:dracarys /var/lib/dracarys
EOF

USER dracarys
WORKDIR /opt/dracarys/agents

# The checks of the image, as the user that runs the services and from the
# agents' project, whose lock would shadow the bundle if the context carried one.
RUN <<'EOF'
set -eu
mhl version
mhl version | grep -qx 'mhl 3.5.1' || { echo "mhl is not 3.5.1" >&2; exit 1; }
mhl extension list
mhl extension list | grep -Eq '^mhl\.data\.sqlite +1\.0\.1 +bundled +\[data\] ok$' || { echo "the bundled mhl.data.sqlite 1.0.1 is not ok" >&2; exit 1; }
test ! -e /opt/dracarys/agents/.mhl || { echo "the build context carried src/agents/.mhl" >&2; exit 1; }
timeout --version | head -n 1
bsdtar --version
git --version
EOF

CMD ["mhl", "version"]
