#!/usr/bin/env python3
"""Run ssh-copy-id for hosts defined in this Ansible inventory."""

from __future__ import annotations

import argparse
import fnmatch
import shlex
import subprocess
import sys
from dataclasses import dataclass, field
from pathlib import Path


@dataclass
class Host:
    alias: str
    vars: dict[str, str] = field(default_factory=dict)


def parse_inventory(path: Path) -> list[Host]:
    hosts: dict[str, Host] = {}
    ordered_hosts: list[Host] = []
    current_section = ""

    for line_number, raw_line in enumerate(path.read_text().splitlines(), start=1):
        stripped = raw_line.strip()
        if not stripped or stripped.startswith("#"):
            continue

        if stripped.startswith("["):
            current_section = stripped.strip("[]")
            continue

        if current_section.endswith(":children"):
            continue

        try:
            tokens = shlex.split(stripped, comments=True)
        except ValueError as exc:
            raise ValueError(f"{path}:{line_number}: {exc}") from exc

        if not tokens:
            continue

        alias = tokens[0]
        has_vars = any("=" in token for token in tokens[1:])
        if not has_vars and alias not in hosts:
            continue

        host = hosts.get(alias)
        if host is None:
            host = Host(alias=alias)
            hosts[alias] = host
            ordered_hosts.append(host)

        for token in tokens[1:]:
            if "=" not in token:
                continue
            key, value = token.split("=", 1)
            host.vars[key] = value

    return ordered_hosts


def ssh_options_from_ansible_args(args: str) -> list[str]:
    if not args:
        return []

    parts = shlex.split(args)
    options: list[str] = []
    index = 0

    while index < len(parts):
        part = parts[index]
        next_part = parts[index + 1] if index + 1 < len(parts) else None

        if part == "-J" and next_part:
            options.append(f"ProxyJump={next_part}")
            index += 2
            continue

        if part.startswith("-J") and len(part) > 2:
            options.append(f"ProxyJump={part[2:]}")
            index += 1
            continue

        if part == "-o" and next_part:
            options.append(next_part)
            index += 2
            continue

        if part.startswith("-o") and len(part) > 2:
            options.append(part[2:])
            index += 1
            continue

        print(f"warning: unsupported ansible SSH arg skipped: {part}", file=sys.stderr)
        index += 1

    return options


def has_ssh_option(options: list[str], key: str) -> bool:
    prefix = f"{key.lower()}="
    return any(option.lower().startswith(prefix) for option in options)


def build_command(host: Host, identity_file: str | None, force: bool) -> list[str]:
    target_host = host.vars.get("ansible_host", host.alias)
    target_user = host.vars.get("ansible_user")
    target = f"{target_user}@{target_host}" if target_user else target_host

    command = ["ssh-copy-id"]

    if force:
        command.append("-f")

    if identity_file:
        command.extend(["-i", identity_file])

    options = [
        *ssh_options_from_ansible_args(host.vars.get("ansible_ssh_common_args", "")),
        *ssh_options_from_ansible_args(host.vars.get("ansible_ssh_extra_args", "")),
    ]

    if not has_ssh_option(options, "StrictHostKeyChecking"):
        options.insert(0, "StrictHostKeyChecking=accept-new")

    for option in options:
        command.extend(["-o", option])

    port = host.vars.get("ansible_port")
    if port:
        command.extend(["-p", port])

    command.append(target)
    return command


def matches_limit(host: Host, patterns: list[str]) -> bool:
    if not patterns:
        return True

    return any(fnmatch.fnmatch(host.alias, pattern) for pattern in patterns)


def main() -> int:
    default_inventory = Path(__file__).with_name("inventory.ini")
    parser = argparse.ArgumentParser(
        description="Run ssh-copy-id against hosts from an Ansible INI inventory."
    )
    parser.add_argument(
        "-i",
        "--inventory",
        type=Path,
        default=default_inventory,
        help=f"inventory file to read, default: {default_inventory}",
    )
    parser.add_argument(
        "--identity-file",
        help="public key file to install, passed to ssh-copy-id -i",
    )
    parser.add_argument(
        "-l",
        "--limit",
        action="append",
        default=[],
        help="host alias glob to include, can be repeated",
    )
    parser.add_argument(
        "-f",
        "--force",
        action="store_true",
        help="force copy even if keys already seem installed",
    )
    parser.add_argument(
        "--dry-run",
        action="store_true",
        help="print commands without running ssh-copy-id",
    )
    args = parser.parse_args()

    hosts = [host for host in parse_inventory(args.inventory) if matches_limit(host, args.limit)]
    if not hosts:
        print("No hosts matched.", file=sys.stderr)
        return 1

    failures = 0
    for number, host in enumerate(hosts, start=1):
        command = build_command(host, args.identity_file, args.force)
        print(f"[{number}/{len(hosts)}] {host.alias}: {shlex.join(command)}")

        if args.dry_run:
            continue

        result = subprocess.run(command, check=False)
        if result.returncode != 0:
            failures += 1
            print(
                f"error: ssh-copy-id failed for {host.alias} with exit code {result.returncode}",
                file=sys.stderr,
            )

    return 1 if failures else 0


if __name__ == "__main__":
    raise SystemExit(main())
