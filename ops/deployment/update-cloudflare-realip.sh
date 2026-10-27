#!/usr/bin/env bash
set -euo pipefail

target=/etc/nginx/conf.d/00-moveandmute-cloudflare-realip.conf
temporary_file=$(mktemp)
backup_file=$(mktemp)
had_previous=false
trap 'rm -f "$temporary_file" "$backup_file"' EXIT

if [[ -f "$target" ]]; then
  cp "$target" "$backup_file"
  had_previous=true
fi

{
  cat <<'HEADER'
# Generated from Cloudflare's official IP range endpoints. Do not edit manually.
real_ip_header CF-Connecting-IP;
real_ip_recursive on;
HEADER

  for family in v4 v6; do
    curl --fail --silent --show-error --location --proto '=https' --tlsv1.2 "https://www.cloudflare.com/ips-${family}" \
      | python3 -c 'import ipaddress,sys
for line in sys.stdin:
    cidr=line.strip()
    if not cidr:
        continue
    network=ipaddress.ip_network(cidr, strict=True)
    if (network.version == 4) != ("v4" in sys.argv[1]):
        raise SystemExit("Unexpected IP family in Cloudflare range list")
    print("set_real_ip_from " + str(network) + ";")' "$family"
  done
} > "$temporary_file"

if [[ $(grep -c '^set_real_ip_from ' "$temporary_file") -lt 10 ]]; then
  echo "Cloudflare IP range response was unexpectedly short; keeping current configuration." >&2
  exit 1
fi

install -o root -g root -m 0644 "$temporary_file" "$target"
if nginx -t; then
  systemctl reload nginx
else
  if [[ "$had_previous" == true ]]; then
    install -o root -g root -m 0644 "$backup_file" "$target"
  else
    rm -f "$target"
  fi
  exit 1
fi
