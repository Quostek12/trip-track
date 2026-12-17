#!/usr/bin/env bash
set -euo pipefail

# Keep the exported private key outside the repository and Docker build context.
certificate_directory="${HOME}/.aspnet/triptrack-https"
mkdir -p "$certificate_directory"
chmod 700 "$certificate_directory"

# Linux OpenSSL clients need this directory when checking developer certificate trust.
export SSL_CERT_DIR="$HOME/.aspnet/dev-certs/trust:${SSL_CERT_DIR:-/etc/ssl/certs}"
dotnet dev-certs https --trust
dotnet dev-certs https --export-path "$certificate_directory/localhost.pem" --format PEM --no-password

# Compose mounts these individual files read-only into non-root containers.
# The parent directory remains owner-only on the host.
chmod 644 "$certificate_directory/localhost.pem" "$certificate_directory/localhost.key"
echo "Certificates prepared for compose.https.yaml."
