#!/usr/bin/env bash
set -euo pipefail

# One-shot Linux passwordless TUN setup for v2rayN-preproxy:
# 1. Grants CAP_NET_ADMIN + CAP_NET_RAW only to the sing-box binary (no sudoers, no saved passwords).
# 2. Allows the target user to configure systemd-resolved DNS/domains/default-route via Polkit without 3 auth prompts.
#
# Usage:
#   sudo ./setup-linux-tun-nopasswd.sh [/path/to/sing-box] [username]

TARGET_USER="${2:-${SUDO_USER:-$USER}}"
TARGET_HOME="$(eval echo "~${TARGET_USER}")"
SINGBOX_BIN="${1:-${TARGET_HOME}/v2rayN/v2rayN-linux-64/bin/sing_box/sing-box}"

if [ "$(id -u)" -ne 0 ]; then
  echo "Please run with sudo: sudo $0 [path/to/sing-box] [username]" >&2
  exit 1
fi

if [ ! -f "$SINGBOX_BIN" ]; then
  echo "ERROR: sing-box binary not found at: $SINGBOX_BIN" >&2
  echo "Pass its exact path as the first argument, e.g.:" >&2
  echo "  sudo $0 /path/to/v2rayN/bin/sing_box/sing-box $TARGET_USER" >&2
  exit 1
fi

echo "[1/2] Granting cap_net_admin,cap_net_raw+ep to $SINGBOX_BIN ..."
setcap cap_net_admin,cap_net_raw+ep "$SINGBOX_BIN"
getcap "$SINGBOX_BIN"

echo "[2/2] Configuring Polkit rule for systemd-resolved (user: $TARGET_USER) ..."
if [ -d /etc/polkit-1/localauthority/50-local.d ]; then
  # Ubuntu 20.04 / 22.04 (polkit 0.105 .pkla format)
  PKLA="/etc/polkit-1/localauthority/50-local.d/50-singbox-resolved.pkla"
  cat > "$PKLA" <<EOF
[Allow ${TARGET_USER} systemd-resolved for sing-box TUN]
Identity=unix-user:${TARGET_USER}
Action=org.freedesktop.resolve1.set-dns-servers;org.freedesktop.resolve1.set-domains;org.freedesktop.resolve1.set-default-route;org.freedesktop.resolve1.revert
ResultAny=yes
ResultInactive=yes
ResultActive=yes
EOF
  chmod 644 "$PKLA"
  echo "Installed Polkit .pkla rule: $PKLA"
elif [ -d /etc/polkit-1/rules.d ]; then
  # Ubuntu 24.04+ / Debian 12+ / Arch / Fedora (polkit JS .rules format)
  RULES="/etc/polkit-1/rules.d/50-singbox-resolved.rules"
  cat > "$RULES" <<EOF
polkit.addRule(function(action, subject) {
  if (subject.user === "${TARGET_USER}" && (
      action.id === "org.freedesktop.resolve1.set-dns-servers" ||
      action.id === "org.freedesktop.resolve1.set-domains" ||
      action.id === "org.freedesktop.resolve1.set-default-route" ||
      action.id === "org.freedesktop.resolve1.revert")) {
    return polkit.Result.YES;
  }
});
EOF
  chmod 644 "$RULES"
  echo "Installed Polkit .rules file: $RULES"
else
  echo "WARN: Neither /etc/polkit-1/localauthority/50-local.d nor /etc/polkit-1/rules.d found; skipped Polkit config." >&2
fi

echo "Done! Restart v2rayN and TUN will start automatically without password prompts."
