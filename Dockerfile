# EHMS is a Linux desktop application, not a web service.
# This image packages the Linux x64 build for use with an X11 display server.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS publish
WORKDIR /src
COPY . .
RUN dotnet publish EHMS.csproj \
    --configuration Release \
    --runtime linux-x64 \
    --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -p:EnableCompressionInSingleFile=true \
    -p:DebugType=None \
    -p:DebugSymbols=false \
    --output /out

FROM mcr.microsoft.com/dotnet/runtime-deps:8.0
RUN apt-get update \
    && apt-get install --yes --no-install-recommends \
        libfontconfig1 \
        libfreetype6 \
        libgl1 \
        libegl1 \
        libx11-6 \
        libx11-xcb1 \
        libxcb1 \
        libxcb-render0 \
        libxcb-shape0 \
        libxcb-xfixes0 \
        libxext6 \
        libxrender1 \
        libxi6 \
        libxrandr2 \
        libxcursor1 \
        libxinerama1 \
        libxfixes3 \
        libxkbcommon0 \
        libice6 \
        libsm6 \
    && rm -rf /var/lib/apt/lists/*

ARG APP_UID=1000
ARG APP_GID=1000
RUN groupadd --gid "${APP_GID}" ehms \
    && useradd --uid "${APP_UID}" --gid ehms --create-home --shell /usr/sbin/nologin ehms \
    && mkdir -p /app /ehms-data \
    && chown ehms:ehms /app /ehms-data

WORKDIR /app
COPY --from=publish --chown=ehms:ehms /out/EHMS /app/EHMS
ENV XDG_CONFIG_HOME=/ehms-data
VOLUME ["/ehms-data"]
USER ehms
ENTRYPOINT ["/app/EHMS"]
