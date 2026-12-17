FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /src
COPY Directory.Build.props .
COPY shared/ shared/
COPY contracts/ contracts/
ARG PROJECT
COPY ${PROJECT}/ ${PROJECT}/
RUN dotnet publish "${PROJECT}" -c Release -o /out -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /out/ .
ARG PROJECT
# Bash preserves environment variable names containing hyphens (YARP cluster names).
RUN printf '#!/bin/bash\nexec dotnet "%s.dll" "$@"\n' "${PROJECT##*/}" > /app/start && chmod +x /app/start
USER $APP_UID
ENTRYPOINT ["/app/start"]
