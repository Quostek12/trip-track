#!/usr/bin/env bash
set -e

if command -v fish >/dev/null && [[ -f "${XDG_CONFIG_HOME:-$HOME/.config}/fish/functions/nvm.fish" ]]; then
    exec fish -c 'nvm use; or exit $status; exec $argv' "$@"
fi

# nvm is a shell function, so load it in the same shell that starts the frontend.
if [[ -z "${NVM_DIR:-}" ]]; then
    if [[ -s "$HOME/.nvm/nvm.sh" ]]; then
        export NVM_DIR="$HOME/.nvm"
    else
        export NVM_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/nvm"
    fi
fi

if [[ ! -s "$NVM_DIR/nvm.sh" ]]; then
    echo "Cannot load nvm. Set NVM_DIR to the directory containing nvm.sh." >&2
    exit 1
fi

source "$NVM_DIR/nvm.sh" --no-use
nvm use
exec "$@"
