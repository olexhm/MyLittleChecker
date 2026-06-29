#!/usr/bin/env python3
"""
Manage a Proxmox lab cluster from YAML configuration.

Devices are loaded from devices.yml by default. Use -d/--devices to select a
different YAML file.

Expected config.yml format:

    pve: olex@srv208
    devices: devices.yml
    inventory: inventory.ini
    known_hosts: ~/.ssh/known_hosts
    disk_storage: local-lvm

    nodes:
      srv208: olex@srv208
      srv209: olex@srv209

    default_builder_node: srv208
    default_host_node: srv208
    default_migration_storage: local-lvm

    templates:
      qemu-debian13: 9101
      lxc-debian13: 9201

Expected devices.yml format:

    devices:
      - type: qemu
        id: 110
        name: a4web1
        pool: lab-a4
        template: qemu-ubuntu24
        builder_node: srv208
        host_node: srv209
        migration_storage: local-lvm
        cores: 2
        memory_mb: 2048
        bridge: vmbr1
        bridge2: vmbr2
        additional_proxy_jump: ansible@10.2.51.121
        additional_disk:
          size: 20G
          storage: local-lvm
        ansible_user: tux
        ssh_port: 22
"""

import argparse
import datetime
import ipaddress
import json
import os
import re
import shlex
import subprocess
import sys
import time
from dataclasses import dataclass
from pathlib import Path
from typing import Any, Optional, Sequence

try:
    import yaml
except ImportError:
    yaml = None


DEFAULT_PVE = "olex@pve208"
DEFAULT_DEVICES_FILE = "devices.yml"
DEFAULT_INVENTORY = "inventory.ini"
DEFAULT_CONFIG = "config.yml"
SSH_ACCEPT_NEW_HOST_KEYS_ARGS = ("-o", "StrictHostKeyChecking=accept-new")
VALID_REQUESTS = (
    "clone",
    "start",
    "shutdown",
    "destroy",
    "restart",
    "inventory",
    "status",
)

DEFAULT_BASE_DEVICES = {
    "qemu-debian13": 9101,
    "qemu-ubuntu24": 9102,
    "qemu-rocky10": 9103,
    "qemu-opensuse16": 9104,
    "qemu-alpine32": 9105,
    "lxc-debian13": 9201,
    "lxc-ubuntu24": 9202,
    "lxc-rocky10": 9203,
    "lxc-opensuse16": 9204,
    "lxc-alpine32": 9205,
}


@dataclass(frozen=True)
class Config:
    project_dir: Path
    default_disk_storage: Optional[str]
    devices_file: Path
    inventory_file: Path
    known_hosts_file: Path
    pve: str
    nodes: dict[str, str]
    default_builder_node: str
    default_host_node: str
    default_migration_storage: Optional[str]
    base_devices: dict[str, int]


@dataclass(frozen=True)
class AdditionalDisk:
    storage: str
    size: str
    slot: str = "scsi1"


@dataclass(frozen=True)
class Device:
    devtype: str
    devid: int
    name: str
    pool_name: str
    base_name: str
    baseid: int
    cores: int
    mem: int
    bridges: tuple[str, ...]
    user: str
    port: int
    builder_node: str
    host_node: str
    migration_storage: Optional[str] = None
    additional_disk: Optional[AdditionalDisk] = None
    additional_proxy_jumps: tuple[str, ...] = ()

    @property
    def bridge(self) -> str:
        return self.bridges[0]


@dataclass(frozen=True)
class InventoryHost:
    device: Device
    node: str
    ipaddr: str


class SchemaValidationError(ValueError):
    def __init__(self, errors: Sequence[str]) -> None:
        super().__init__("Validation failed:\n" + "\n".join(f"- {error}" for error in errors))
        self.errors = list(errors)


def parse_args(argv: Optional[Sequence[str]] = None) -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Manage a small Proxmox lab from config.yml and devices.yml.",
    )
    parser.add_argument(
        "request",
        choices=VALID_REQUESTS,
        help="Action to run for the selected devices.",
    )
    parser.add_argument(
        "-i",
        "--inventory",
        dest="inventory_file",
        help="Inventory file to generate. Overrides config.yml inventory.",
    )
    parser.add_argument(
        "-d",
        "--devices",
        dest="devices_file",
        help="Devices YAML file to use. Overrides config.yml devices.",
    )
    parser.add_argument(
        "-a",
        "--append",
        dest="append_inventory",
        action="store_true",
        help="Append or refresh generated hosts in inventory mode instead of replacing existing generated hosts.",
    )
    parser.add_argument(
        "--dry-run",
        action="store_true",
        help="Print commands without executing them.",
    )
    args = parser.parse_args(argv)

    if args.append_inventory and args.request != "inventory":
        parser.error("-a/--append can only be used with the inventory request")

    return args


def read_yaml_file(config_file: Path) -> dict[str, Any]:
    if yaml is None:
        raise RuntimeError("Reading YAML config requires PyYAML. Install it with: python3 -m pip install PyYAML")

    with config_file.open("r", encoding="utf-8") as config:
        data = yaml.safe_load(config)

    if data is None:
        return {}

    if not isinstance(data, dict):
        raise ValueError(f"Invalid config file: {config_file}")

    return data


def resolve_path(project_dir: Path, value: object, default: str) -> Path:
    raw_path = Path(str(value or default)).expanduser()

    if raw_path.is_absolute():
        return raw_path

    return project_dir / raw_path


def ensure_yaml_path(path: Path, description: str) -> None:
    if path.suffix.lower() not in {".yml", ".yaml"}:
        raise ValueError(f"Unsupported {description} file type: {path}. Use .yml or .yaml.")


def add_non_empty_string_error(errors: list[str], data: dict[str, Any], key: str, source: str) -> None:
    if key in data and str(data[key]).strip() == "":
        errors.append(f"{source}.{key}: expected non-empty value")


def collect_positive_int(errors: list[str], value: object, field_name: str) -> Optional[int]:
    try:
        return positive_int(value, field_name)
    except ValueError as exc:
        errors.append(str(exc))
        return None



def parse_node_ssh_map(data: dict[str, Any], default_ssh_target: str, errors: list[str]) -> dict[str, str]:
    raw_nodes = data.get("nodes")

    if raw_nodes is None:
        return {"default": default_ssh_target}

    if not isinstance(raw_nodes, dict):
        errors.append("config.nodes: expected table/object mapping node_name -> ssh target")
        return {"default": default_ssh_target}

    nodes: dict[str, str] = {}

    for raw_name, raw_value in raw_nodes.items():
        node_name = str(raw_name).strip()
        if not node_name:
            errors.append("config.nodes: node name cannot be empty")
            continue

        ssh_target: Optional[str] = None
        if isinstance(raw_value, dict):
            raw_ssh = raw_value.get("ssh")
            if raw_ssh is not None:
                ssh_target = str(raw_ssh).strip()
        else:
            ssh_target = str(raw_value).strip()

        if not ssh_target:
            errors.append(f"config.nodes.{node_name}: expected non-empty SSH target")
            continue

        nodes[node_name] = ssh_target

    if not nodes:
        nodes["default"] = default_ssh_target

    return nodes


def validate_config_node(
        errors: list[str],
        nodes: dict[str, str],
        node_name: str,
        field_name: str,
) -> None:
    if node_name not in nodes:
        known = ", ".join(sorted(nodes))
        errors.append(f"config.{field_name}: unknown node '{node_name}'. Known nodes: {known}")


def load_config(
        project_dir: Path,
        inventory_file: Optional[str] = None,
        devices_file: Optional[str] = None,
) -> Config:
    selected_config = resolve_path(project_dir, None, DEFAULT_CONFIG)
    data: dict[str, Any] = {}

    if selected_config.exists():
        ensure_yaml_path(selected_config, "config")
        data = read_yaml_file(selected_config)

    errors: list[str] = []
    add_non_empty_string_error(errors, data, "pve", "config")
    add_non_empty_string_error(errors, data, "disk_storage", "config")
    add_non_empty_string_error(errors, data, "devices", "config")

    template_data = data.get("templates", {})
    if template_data and not isinstance(template_data, dict):
        errors.append("config.templates: expected table/object")
        template_data = {}

    base_devices = dict(DEFAULT_BASE_DEVICES)
    for name, raw_id in template_data.items():
        parsed_id = collect_positive_int(errors, raw_id, f"config.templates.{name}")
        if parsed_id is not None:
            base_devices[str(name)] = parsed_id

    if errors:
        raise SchemaValidationError(errors)

    pve = os.environ.get("PVE_MANAGER_PVE", str(data.get("pve", DEFAULT_PVE))).strip()
    default_disk_storage = data.get("disk_storage")
    default_migration_storage = data.get("default_migration_storage", default_disk_storage)
    selected_devices_file = devices_file or data.get("devices")

    nodes = parse_node_ssh_map(data, pve, errors)
    default_node = str(data.get("default_node", next(iter(nodes)))).strip()
    default_builder_node = str(data.get("default_builder_node", data.get("builder_node", default_node))).strip()
    default_host_node = str(data.get("default_host_node", data.get("host_node", default_node))).strip()

    validate_config_node(errors, nodes, default_builder_node, "default_builder_node")
    validate_config_node(errors, nodes, default_host_node, "default_host_node")

    if errors:
        raise SchemaValidationError(errors)

    return Config(
        project_dir=project_dir,
        default_disk_storage=str(default_disk_storage).strip() if default_disk_storage is not None else None,
        devices_file=resolve_path(project_dir, selected_devices_file, DEFAULT_DEVICES_FILE),
        inventory_file=resolve_path(project_dir, inventory_file or data.get("inventory"), DEFAULT_INVENTORY),
        known_hosts_file=resolve_path(
            project_dir,
            data.get("known_hosts"),
            str(Path.home() / ".ssh" / "known_hosts"),
        ),
        pve=pve,
        nodes=nodes,
        default_builder_node=default_builder_node,
        default_host_node=default_host_node,
        default_migration_storage=(
            str(default_migration_storage).strip()
            if default_migration_storage is not None and str(default_migration_storage).strip()
            else None
        ),
        base_devices=base_devices,
    )


def print_cmd(cmd: Sequence[object]) -> None:
    printable = " ".join(shlex.quote(str(part)) for part in cmd)
    print(f"+ {printable}")


def format_cmd(cmd: Sequence[object]) -> str:
    return " ".join(shlex.quote(str(part)) for part in cmd)


class CommandExecutionError(RuntimeError):
    def __init__(self, cmd: Sequence[str], result: subprocess.CompletedProcess[str]) -> None:
        details = [
            f"Command failed with exit code {result.returncode}: {format_cmd(cmd)}",
        ]

        if result.stdout:
            details.append(f"stdout:\n{result.stdout.rstrip()}")

        if result.stderr:
            details.append(f"stderr:\n{result.stderr.rstrip()}")

        super().__init__("\n".join(details))
        self.cmd = list(cmd)
        self.result = result


class CommandRunner:
    def __init__(self, config: Config, *, dry_run: bool = False) -> None:
        self.config = config
        self.dry_run = dry_run

    def run_cmd(
            self,
            cmd: Sequence[object],
            *,
            capture: bool = False,
            check: bool = True,
            quiet: bool = False,
    ) -> subprocess.CompletedProcess[str]:
        command = [str(part) for part in cmd]

        if not quiet or self.dry_run:
            print_cmd(command)

        if self.dry_run:
            return subprocess.CompletedProcess(command, 0, "", "")

        result = subprocess.run(
            command,
            text=True,
            encoding="utf-8",
            capture_output=capture,
            check=False,
        )

        if check and result.returncode != 0:
            raise CommandExecutionError(command, result)

        return result

    def run_pve(
            self,
            args: Sequence[object],
            *,
            capture: bool = False,
            check: bool = True,
            quiet: bool = False,
    ) -> subprocess.CompletedProcess[str]:
        return self.run_cmd(
            build_pve_command(self.config, args),
            capture=capture,
            check=check,
            quiet=quiet,
        )

    def run_pve_sudo(
            self,
            args: Sequence[object],
            *,
            capture: bool = False,
            check: bool = True,
            quiet: bool = False,
    ) -> subprocess.CompletedProcess[str]:
        return self.run_pve(
            ["sudo", *args],
            capture=capture,
            check=check,
            quiet=quiet,
        )


def print_run_time(start_time: int) -> None:
    stop_time = int(time.time())
    run_time = str(datetime.timedelta(seconds=(stop_time - start_time)))
    print(f"#### Run Time {run_time} ####")


def positive_int(value: object, field_name: str) -> int:
    try:
        parsed = int(str(value))
    except ValueError as exc:
        raise ValueError(f"Invalid {field_name}: expected integer, got '{value}'") from exc

    if parsed <= 0:
        raise ValueError(f"Invalid {field_name}: expected positive integer, got {parsed}")

    return parsed


def parse_port(value: object) -> int:
    port = positive_int(value, "ssh_port")

    if port > 65535:
        raise ValueError(f"Invalid ssh_port: expected 1-65535, got {port}")

    return port


def normalize_disk_size(value: object, field_name: str) -> str:
    raw_value = str(value).strip().upper()
    match = re.fullmatch(r"([1-9]\d*)([GT]?)(?:I?B)?", raw_value)

    if not match:
        raise ValueError(f"Invalid {field_name}: expected whole GiB size such as 20G, got '{value}'")

    amount, unit = match.groups()
    return f"{amount}{unit or 'G'}"


def qemu_disk_allocation_size(size: str) -> str:
    amount = int(size[:-1])
    unit = size[-1]

    if unit == "T":
        return str(amount * 1024)

    return str(amount)


def validate_qemu_disk_slot(value: object, field_name: str) -> str:
    slot = str(value).strip().lower()

    if not re.fullmatch(r"(?:ide[1-3]|sata[1-5]|scsi(?:[1-9]|[12]\d|30)|virtio(?:[1-9]|1[0-5]))", slot):
        raise ValueError(
            f"Invalid {field_name}: expected an additional QEMU disk slot "
            "such as scsi1, sata1, ide1, or virtio1"
        )

    return slot


def get_baseid_from_name(config: Config, base_name: str) -> int:
    try:
        return config.base_devices[base_name]
    except KeyError as exc:
        known = ", ".join(sorted(config.base_devices))
        raise ValueError(f"Unknown base template '{base_name}'. Known templates: {known}") from exc


def optional_device_value(data: dict[str, Any], keys: Sequence[str]) -> Optional[object]:
    for key in keys:
        if key in data:
            return data[key]

    return None


def collect_device_value(
        errors: list[str],
        data: dict[str, Any],
        keys: Sequence[str],
        device_number: int,
) -> Optional[object]:
    value = optional_device_value(data, keys)
    field_name = keys[0]

    if value is None:
        errors.append(f"devices[{device_number}].{field_name}: missing required field")
        return None

    if str(value).strip() == "":
        errors.append(f"devices[{device_number}].{field_name}: expected non-empty value")
        return None

    return value


def collect_device_positive_int(
        errors: list[str],
        data: dict[str, Any],
        keys: Sequence[str],
        device_number: int,
) -> Optional[int]:
    value = collect_device_value(errors, data, keys, device_number)
    if value is None:
        return None

    return collect_positive_int(errors, value, f"devices[{device_number}].{keys[0]}")


def collect_device_port(
        errors: list[str],
        data: dict[str, Any],
        keys: Sequence[str],
        device_number: int,
) -> Optional[int]:
    value = collect_device_value(errors, data, keys, device_number)
    if value is None:
        return None

    try:
        return parse_port(value)
    except ValueError as exc:
        errors.append(f"devices[{device_number}].{keys[0]}: {exc}")
        return None


def parse_bridge_value(errors: list[str], value: object, field_name: str) -> Optional[str]:
    bridge = str(value).strip()

    if not bridge:
        errors.append(f"{field_name}: expected non-empty value")
        return None

    return bridge


def bridge_from_interface_entry(errors: list[str], value: object, field_name: str) -> Optional[str]:
    if isinstance(value, dict):
        raw_bridge = optional_device_value(value, ("bridge",))
        if raw_bridge is None:
            errors.append(f"{field_name}.bridge: missing required field")
            return None
        return parse_bridge_value(errors, raw_bridge, f"{field_name}.bridge")

    return parse_bridge_value(errors, value, field_name)


def parse_device_bridges(
        errors: list[str],
        raw_device: dict[str, Any],
        device_number: int,
) -> tuple[str, ...]:
    raw_interfaces = optional_device_value(raw_device, ("bridges", "networks", "interfaces"))
    raw_bridge = optional_device_value(raw_device, ("bridge",))
    raw_bridge2 = optional_device_value(raw_device, ("bridge2", "second_bridge", "secondary_bridge"))
    bridges: list[str] = []

    if raw_interfaces is not None:
        if raw_bridge is not None or raw_bridge2 is not None:
            errors.append(
                f"devices[{device_number}].bridges: use either bridges/networks/interfaces or bridge/bridge2, not both"
            )

        if not isinstance(raw_interfaces, list):
            errors.append(f"devices[{device_number}].bridges: expected a list with one or two bridges")
        else:
            for index, raw_interface in enumerate(raw_interfaces):
                bridge = bridge_from_interface_entry(
                    errors,
                    raw_interface,
                    f"devices[{device_number}].bridges[{index}]",
                )
                if bridge is not None:
                    bridges.append(bridge)
    else:
        if raw_bridge is None:
            errors.append(f"devices[{device_number}].bridge: missing required field")
        else:
            bridge = parse_bridge_value(errors, raw_bridge, f"devices[{device_number}].bridge")
            if bridge is not None:
                bridges.append(bridge)

        if raw_bridge2 is not None:
            bridge2 = parse_bridge_value(errors, raw_bridge2, f"devices[{device_number}].bridge2")
            if bridge2 is not None:
                bridges.append(bridge2)

    if len(bridges) > 2:
        errors.append(f"devices[{device_number}].bridges: expected at most 2 bridges, got {len(bridges)}")

    if len(set(bridges)) != len(bridges):
        errors.append(f"devices[{device_number}].bridges: duplicate bridges are not supported")

    return tuple(bridges[:2])


def disk_value(raw_disk: object, key: str) -> Optional[object]:
    if isinstance(raw_disk, dict):
        return raw_disk.get(key)

    return None


def parse_additional_disk(
        config: Config,
        errors: list[str],
        raw_device: dict[str, Any],
        device_number: int,
        devtype: str,
) -> Optional[AdditionalDisk]:
    raw_disk = optional_device_value(raw_device, ("additional_disk", "extra_disk"))
    raw_flat_size = optional_device_value(raw_device, ("additional_disk_size", "extra_disk_size", "disk_size"))
    raw_flat_storage = optional_device_value(
        raw_device,
        ("additional_disk_storage", "extra_disk_storage", "disk_storage"),
    )
    raw_flat_slot = optional_device_value(raw_device, ("additional_disk_slot", "extra_disk_slot", "disk_slot"))

    if raw_disk is None and raw_flat_size is None and raw_flat_storage is None and raw_flat_slot is None:
        return None

    source = f"devices[{device_number}].additional_disk"

    if devtype != "qemu":
        errors.append(f"{source}: additional disks are only supported for qemu devices")
        return None

    if raw_disk is not None and not isinstance(raw_disk, dict):
        raw_size = raw_disk
        raw_storage = raw_flat_storage or config.default_disk_storage
        raw_slot = raw_flat_slot or "scsi1"
    else:
        raw_size = disk_value(raw_disk, "size") or disk_value(raw_disk, "size_gb") or raw_flat_size
        raw_storage = disk_value(raw_disk, "storage") or raw_flat_storage or config.default_disk_storage
        raw_slot = disk_value(raw_disk, "slot") or raw_flat_slot or "scsi1"

    if raw_size is None or str(raw_size).strip() == "":
        errors.append(f"{source}.size: missing required field")
        return None

    if raw_storage is None or str(raw_storage).strip() == "":
        errors.append(f"{source}.storage: missing required field or config.disk_storage")
        return None

    try:
        size = normalize_disk_size(raw_size, f"{source}.size")
    except ValueError as exc:
        errors.append(str(exc))
        return None

    try:
        slot = validate_qemu_disk_slot(raw_slot, f"{source}.slot")
    except ValueError as exc:
        errors.append(str(exc))
        return None

    return AdditionalDisk(storage=str(raw_storage).strip(), size=size, slot=slot)


def parse_proxy_jump_targets(
        errors: list[str],
        value: object,
        field_name: str,
) -> list[str]:
    raw_values = value if isinstance(value, list) else [value]
    proxy_jumps: list[str] = []

    for index, raw_value in enumerate(raw_values):
        if isinstance(raw_value, dict):
            errors.append(f"{field_name}[{index}]: expected string, got object")
            continue

        for raw_target in str(raw_value).split(","):
            target = raw_target.strip()
            if not target:
                errors.append(f"{field_name}[{index}]: expected non-empty ProxyJump target")
                continue

            if any(char.isspace() for char in target):
                errors.append(f"{field_name}[{index}]: ProxyJump target cannot contain whitespace")
                continue

            proxy_jumps.append(target)

    return proxy_jumps


def parse_additional_proxy_jumps(
        errors: list[str],
        raw_device: dict[str, Any],
        device_number: int,
) -> tuple[str, ...]:
    raw_proxy_jumps = optional_device_value(
        raw_device,
        (
            "additional_proxy_jumps",
            "additional_proxy_jump",
            "extra_proxy_jumps",
            "extra_proxy_jump",
            "proxy_jumps",
            "proxy_jump",
        ),
    )

    if raw_proxy_jumps is None:
        return ()

    field_name = f"devices[{device_number}].additional_proxy_jump"
    proxy_jumps = parse_proxy_jump_targets(errors, raw_proxy_jumps, field_name)
    return tuple(dict.fromkeys(proxy_jumps))


def parse_device_spec(config: Config, raw_device: dict[str, Any], device_number: int) -> Device:
    errors: list[str] = []
    raw_devtype = collect_device_value(errors, raw_device, ("type", "devtype"), device_number)
    raw_name = collect_device_value(errors, raw_device, ("name",), device_number)
    raw_pool_name = collect_device_value(errors, raw_device, ("pool", "pool_name"), device_number)
    raw_base_name = collect_device_value(errors, raw_device, ("template", "base_template", "base_name"), device_number)
    devid = collect_device_positive_int(errors, raw_device, ("id", "devid"), device_number)
    cores = collect_device_positive_int(errors, raw_device, ("cores",), device_number)
    mem = collect_device_positive_int(errors, raw_device, ("memory_mb", "memory", "mem"), device_number)
    bridges = parse_device_bridges(errors, raw_device, device_number)
    raw_user = collect_device_value(errors, raw_device, ("ansible_user", "user"), device_number)
    port = collect_device_port(errors, raw_device, ("ssh_port", "port"), device_number)

    devtype = str(raw_devtype).lower() if raw_devtype is not None else ""

    if devtype not in {"lxc", "qemu"}:
        errors.append(f"devices[{device_number}].type: expected 'lxc' or 'qemu', got '{devtype}'")

    raw_builder_node = optional_device_value(raw_device, ("builder_node", "build_node"))
    raw_host_node = optional_device_value(raw_device, ("host_node", "target_node", "node"))
    raw_migration_storage = optional_device_value(
        raw_device,
        ("migration_storage", "target_storage", "targetstorage"),
    )

    builder_node = str(raw_builder_node or config.default_builder_node).strip()
    host_node = str(raw_host_node or config.default_host_node).strip()
    migration_storage = (
        str(raw_migration_storage).strip()
        if raw_migration_storage is not None and str(raw_migration_storage).strip()
        else config.default_migration_storage
    )

    if builder_node not in config.nodes:
        known = ", ".join(sorted(config.nodes))
        errors.append(f"devices[{device_number}].builder_node: unknown node '{builder_node}'. Known nodes: {known}")

    if host_node not in config.nodes:
        known = ", ".join(sorted(config.nodes))
        errors.append(f"devices[{device_number}].host_node: unknown node '{host_node}'. Known nodes: {known}")

    additional_disk = parse_additional_disk(config, errors, raw_device, device_number, devtype)
    additional_proxy_jumps = parse_additional_proxy_jumps(errors, raw_device, device_number)

    base_name = str(raw_base_name) if raw_base_name is not None else ""
    baseid: Optional[int] = None
    if base_name:
        try:
            baseid = get_baseid_from_name(config, base_name)
        except ValueError as exc:
            errors.append(f"devices[{device_number}].template: {exc}")

    if errors:
        raise SchemaValidationError(errors)

    assert devid is not None
    assert cores is not None
    assert mem is not None
    assert port is not None
    assert baseid is not None

    return Device(
        devtype=devtype,
        devid=devid,
        name=str(raw_name),
        pool_name=str(raw_pool_name),
        base_name=base_name,
        baseid=baseid,
        cores=cores,
        mem=mem,
        bridges=bridges,
        user=str(raw_user),
        port=port,
        builder_node=builder_node,
        host_node=host_node,
        migration_storage=migration_storage,
        additional_disk=additional_disk,
        additional_proxy_jumps=additional_proxy_jumps,
    )


def read_device_specs(devices_file: Path) -> list[dict[str, Any]]:
    ensure_yaml_path(devices_file, "devices")
    data = read_yaml_file(devices_file)
    raw_device_specs = data.get("devices")

    if raw_device_specs is None:
        raise ValueError(f"Missing key 'devices' in {devices_file}")

    if not isinstance(raw_device_specs, list):
        raise ValueError(f"Config key 'devices' in {devices_file} must be a list.")

    device_specs: list[dict[str, Any]] = []
    for index, raw_device in enumerate(raw_device_specs, start=1):
        if not isinstance(raw_device, dict):
            raise ValueError(f"Device #{index} in {devices_file} must be a table/object.")
        device_specs.append(raw_device)

    return device_specs


def validate_unique_devices(devices: Sequence[Device]) -> None:
    seen_ids: dict[int, str] = {}
    seen_names: dict[str, int] = {}

    for device in devices:
        if device.devid in seen_ids:
            raise ValueError(f"Duplicate device ID {device.devid}: {seen_ids[device.devid]} and {device.name}")
        if device.name in seen_names:
            raise ValueError(f"Duplicate device name {device.name}: {seen_names[device.name]} and {device.devid}")

        seen_ids[device.devid] = device.name
        seen_names[device.name] = device.devid


def load_yaml_devices(config: Config, devices_file: Path) -> list[Device]:
    device_specs = read_device_specs(devices_file)
    devices: list[Device] = []
    errors: list[str] = []

    for device_number, raw_device in enumerate(device_specs, start=1):
        try:
            devices.append(parse_device_spec(config, raw_device, device_number))
        except SchemaValidationError as exc:
            errors.extend(exc.errors)
        except ValueError as exc:
            errors.append(str(exc))

    if errors:
        raise SchemaValidationError(errors)

    if not devices:
        raise RuntimeError(f"No devices found in {devices_file}")

    validate_unique_devices(devices)
    return devices


def load_devices(config: Config) -> list[Device]:
    if not config.devices_file.exists():
        raise FileNotFoundError(f"Missing devices file: {config.devices_file}")

    return load_yaml_devices(config, config.devices_file)


def build_lxc_network_config(index: int, bridge: str) -> str:
    return f"name=eth{index},bridge={bridge},ip=dhcp,firewall=0"


def build_qemu_network_config(bridge: str) -> str:
    return f"model=virtio,bridge={bridge},firewall=0"


def resolve_node_ssh(config: Config, node: Optional[str] = None) -> str:
    if node is None:
        return config.pve

    try:
        return config.nodes[node]
    except KeyError as exc:
        known = ", ".join(sorted(config.nodes))
        raise ValueError(f"Unknown Proxmox node '{node}'. Known nodes: {known}") from exc


def unique_nodes_for_device(config: Config, device: Device) -> list[str]:
    ordered = [device.host_node, device.builder_node, *sorted(config.nodes)]
    return list(dict.fromkeys(ordered))


def build_pve_command(
        config: Config,
        args: Sequence[object],
        *,
        node: Optional[str] = None,
) -> list[str]:
    return ["ssh", *SSH_ACCEPT_NEW_HOST_KEYS_ARGS, resolve_node_ssh(config, node), *map(str, args)]


def build_pve_sudo_command(
        config: Config,
        args: Sequence[object],
        *,
        node: Optional[str] = None,
) -> list[str]:
    return build_pve_command(config, ["sudo", *args], node=node)


def build_create_pool_command(config: Config, pool_name: str) -> list[str]:
    return build_pve_sudo_command(config, ["pvesh", "create", "/pools", "--poolid", pool_name])


def build_delete_pool_command(config: Config, pool_name: str) -> list[str]:
    return build_pve_sudo_command(config, ["pvesh", "delete", "/pools", "--poolid", pool_name])


def build_clone_commands(config: Config, device: Device) -> list[list[str]]:
    node = device.builder_node

    if device.devtype == "lxc":
        commands = [
            build_pve_sudo_command(
                config,
                [
                    "pct", "clone", device.baseid, device.devid,
                    "--hostname", device.name,
                    "--pool", device.pool_name,
                    "--full", "1",
                ],
                node=node,
            ),
            build_pve_sudo_command(config, ["pct", "set", device.devid, "--cores", device.cores], node=node),
            build_pve_sudo_command(config, ["pct", "set", device.devid, "--memory", device.mem], node=node),
        ]

        for index, bridge in enumerate(device.bridges):
            commands.append(build_pve_sudo_command(
                config,
                ["pct", "set", device.devid, f"--net{index}", build_lxc_network_config(index, bridge)],
                node=node,
            ))

        return commands

    if device.devtype == "qemu":
        commands = [
            build_pve_sudo_command(
                config,
                [
                    "qm", "clone", device.baseid, device.devid,
                    "--name", device.name,
                    "--pool", device.pool_name,
                    "--full", "1",
                ],
                node=node,
            ),
            build_pve_sudo_command(config, ["qm", "set", device.devid, "--agent", "enabled=1"], node=node),
            build_pve_sudo_command(config, ["qm", "set", device.devid, "--cores", device.cores], node=node),
            build_pve_sudo_command(config, ["qm", "set", device.devid, "--memory", device.mem], node=node),
        ]

        for index, bridge in enumerate(device.bridges):
            commands.append(build_pve_sudo_command(
                config,
                ["qm", "set", device.devid, f"--net{index}", build_qemu_network_config(bridge)],
                node=node,
            ))

        return commands

    raise ValueError(f"Unsupported device type: {device.devtype}")


def build_migrate_command(config: Config, device: Device, source_node: str) -> list[str]:
    if source_node == device.host_node:
        raise ValueError(f"{device.name} is already on desired host node {device.host_node}")

    if device.devtype == "lxc":
        args: list[object] = ["pct", "migrate", device.devid, device.host_node]
        if device.migration_storage:
            args.extend(["--target-storage", device.migration_storage])
        return build_pve_sudo_command(config, args, node=source_node)

    if device.devtype == "qemu":
        args = ["qm", "migrate", device.devid, device.host_node]
        if device.migration_storage:
            args.extend(["--targetstorage", device.migration_storage, "--with-local-disks", "1"])
        return build_pve_sudo_command(config, args, node=source_node)

    raise ValueError(f"Unsupported device type: {device.devtype}")


def build_manage_command(
        config: Config,
        device: Device,
        request: str,
        *,
        node: Optional[str] = None,
) -> list[str]:
    target_node = node or device.host_node

    if device.devtype == "lxc":
        return build_pve_sudo_command(config, ["pct", request, device.devid], node=target_node)

    if device.devtype == "qemu":
        return build_pve_sudo_command(config, ["qm", request, device.devid], node=target_node)

    raise ValueError(f"Unsupported device type: {device.devtype}")


def build_status_command(config: Config, device: Device, *, node: Optional[str] = None) -> list[str]:
    target_node = node or device.host_node

    if device.devtype == "lxc":
        return build_pve_sudo_command(config, ["pct", "status", device.devid], node=target_node)

    if device.devtype == "qemu":
        return build_pve_sudo_command(config, ["qm", "status", device.devid], node=target_node)

    raise ValueError(f"Unsupported device type: {device.devtype}")


def build_bridge_network_command(config: Config, bridge: str, *, node: Optional[str] = None) -> list[str]:
    return build_pve_command(config, ["ip", "-4", "-o", "addr", "show", "dev", bridge], node=node)


def build_lxc_ip_command(config: Config, device: Device, *, node: Optional[str] = None) -> list[str]:
    return build_pve_sudo_command(config, ["lxc-info", "-n", device.devid], node=node or device.host_node)


def build_qemu_ip_command(config: Config, device: Device, *, node: Optional[str] = None) -> list[str]:
    return build_pve_sudo_command(
        config,
        ["qm", "guest", "cmd", device.devid, "network-get-interfaces"],
        node=node or device.host_node,
    )


def build_device_config_command(config: Config, device: Device, *, node: Optional[str] = None) -> list[str]:
    target_node = node or device.host_node

    if device.devtype == "lxc":
        return build_pve_sudo_command(config, ["pct", "config", device.devid], node=target_node)

    if device.devtype == "qemu":
        return build_pve_sudo_command(config, ["qm", "config", device.devid], node=target_node)

    raise ValueError(f"Unsupported device type: {device.devtype}")


def build_qemu_additional_disk_command(
        config: Config,
        device: Device,
        *,
        node: Optional[str] = None,
) -> list[str]:
    if device.additional_disk is None:
        raise ValueError(f"{device.name} has no additional disk configured")

    return build_pve_sudo_command(
        config,
        [
            "qm",
            "set",
            device.devid,
            f"--{device.additional_disk.slot}",
            f"{device.additional_disk.storage}:{qemu_disk_allocation_size(device.additional_disk.size)}",
        ],
        node=node or device.host_node,
    )


def format_additional_disk(disk: Optional[AdditionalDisk]) -> str:
    if disk is None:
        return "-"

    return f"{disk.slot}={disk.storage}:{disk.size}"


def format_bridges(device: Device) -> str:
    return ",".join(device.bridges)


def unique_device_pool_names(devices: Sequence[Device]) -> list[str]:
    return sorted({device.pool_name for device in devices})


def create_device_pools(config: Config, runner: CommandRunner, devices: Sequence[Device]) -> None:
    for pool_name in unique_device_pool_names(devices):
        runner.run_cmd(build_create_pool_command(config, pool_name), check=False)


def delete_device_pools(config: Config, runner: CommandRunner, devices: Sequence[Device]) -> None:
    for pool_name in unique_device_pool_names(devices):
        runner.run_cmd(build_delete_pool_command(config, pool_name), check=False)


def parse_device_status(output: str) -> Optional[str]:
    match = re.search(r"\bstatus:\s*(\S+)", output)
    if match:
        return match.group(1).lower()

    return None


def get_device_status_on_node(
        config: Config,
        runner: CommandRunner,
        device: Device,
        node: str,
) -> Optional[str]:
    result = runner.run_cmd(
        build_status_command(config, device, node=node),
        capture=True,
        check=False,
        quiet=True,
    )

    if result.returncode != 0:
        return None

    return parse_device_status(result.stdout or "")


def get_device_current_node(config: Config, runner: CommandRunner, device: Device) -> Optional[str]:
    for node in unique_nodes_for_device(config, device):
        if get_device_status_on_node(config, runner, device, node) is not None:
            return node

    return None


def get_device_status(
        config: Config,
        runner: CommandRunner,
        device: Device,
        *,
        node: Optional[str] = None,
) -> Optional[str]:
    if node is not None:
        return get_device_status_on_node(config, runner, device, node)

    current_node = get_device_current_node(config, runner, device)
    if current_node is None:
        return None

    return get_device_status_on_node(config, runner, device, current_node)



def ensure_additional_disk(
        config: Config,
        runner: CommandRunner,
        device: Device,
        *,
        node: Optional[str] = None,
) -> None:
    if device.devtype != "qemu" or device.additional_disk is None:
        return

    target_node = node or get_device_current_node(config, runner, device) or device.host_node
    actual_config = get_device_config(config, runner, device, node=target_node)
    if actual_config is None:
        raise RuntimeError(f"Could not read current config for {device.name}; cannot attach additional disk.")

    if device.additional_disk.slot not in actual_config:
        runner.run_cmd(build_qemu_additional_disk_command(config, device, node=target_node))
        return

    differences = compare_additional_disk_config(device, actual_config)
    if differences:
        raise RuntimeError(
            f"{device.name} already has {device.additional_disk.slot}, but it does not match devices.yml: "
            + "; ".join(differences)
        )


def migrate_device_to_host(config: Config, runner: CommandRunner, device: Device) -> None:
    if runner.dry_run:
        if device.builder_node != device.host_node:
            print(f"Would migrate {device.name} from {device.builder_node} to {device.host_node}.")
            runner.run_cmd(build_migrate_command(config, device, device.builder_node))
        return

    current_node = get_device_current_node(config, runner, device)

    if current_node is None:
        raise RuntimeError(f"{device.name} does not exist; cannot migrate to {device.host_node}.")

    if current_node == device.host_node:
        return

    status = get_device_status(config, runner, device, node=current_node)
    if status == "running":
        raise RuntimeError(
            f"{device.name} is running on {current_node}; refusing to migrate automatically. "
            "Shutdown it first or run clone while it is stopped."
        )

    print(f"Migrating {device.name} from {current_node} to {device.host_node}.")
    runner.run_cmd(build_migrate_command(config, device, current_node))


def clone_device(
        config: Config,
        runner: CommandRunner,
        device: Device,
) -> None:
    current_node = get_device_current_node(config, runner, device)
    status = get_device_status(config, runner, device, node=current_node) if current_node else None

    if status is None:
        for cmd in build_clone_commands(config, device):
            runner.run_cmd(cmd)
        current_node = device.builder_node
    else:
        print(f"{device.name} already exists on {current_node} with status '{status}'; skipping clone.")

    migrate_device_to_host(config, runner, device)
    ensure_additional_disk(config, runner, device, node=device.host_node)
    start_device(config, runner, device)


def start_device(
        config: Config,
        runner: CommandRunner,
        device: Device,
) -> None:
    current_node = get_device_current_node(config, runner, device)

    if current_node is not None and current_node != device.host_node:
        migrate_device_to_host(config, runner, device)
        current_node = device.host_node

    target_node = current_node or device.host_node
    status = get_device_status(config, runner, device, node=target_node)

    if status == "running":
        print(f"{device.name} is already running on {target_node}; skipping start.")
        return

    manage_device(config, runner, device, "start", node=target_node)


def manage_device(
        config: Config,
        runner: CommandRunner,
        device: Device,
        request: str,
        *,
        check: bool = True,
        node: Optional[str] = None,
) -> None:
    target_node = node or get_device_current_node(config, runner, device) or device.host_node
    runner.run_cmd(build_manage_command(config, device, request, node=target_node), check=check)


def destroy_device(config: Config, runner: CommandRunner, device: Device) -> None:
    current_node = get_device_current_node(config, runner, device)
    status = get_device_status(config, runner, device, node=current_node) if current_node else None

    if status is None or current_node is None:
        print(f"{device.name} does not exist; skipping destroy.")
        return

    ipaddr = get_device_ip(config, runner, device, node=current_node)

    if ipaddr:
        remove_known_host(config, runner, ipaddr, device.port)
    else:
        print(f"WARNING: Could not find current IP for {device.name}; skipping known_hosts cleanup.")

    if status != "stopped":
        manage_device(config, runner, device, "stop", check=False, node=current_node)
    else:
        print(f"{device.name} is already stopped; skipping stop.")

    manage_device(config, runner, device, "destroy", node=current_node)



def ipv4_addresses_from_text(text: str) -> list[str]:
    candidates = re.findall(r"\b(?:\d{1,3}\.){3}\d{1,3}\b", text)
    valid: list[str] = []

    for candidate in candidates:
        try:
            ip = ipaddress.ip_address(candidate)
        except ValueError:
            continue

        if ip.version == 4:
            valid.append(str(ip))

    return valid


def get_bridge_network(
        config: Config,
        runner: CommandRunner,
        bridge: str,
        *,
        node: Optional[str] = None,
) -> Optional[ipaddress.IPv4Network]:
    result = runner.run_cmd(
        build_bridge_network_command(config, bridge, node=node),
        capture=True,
        check=False,
        quiet=True,
    )

    output = result.stdout or ""
    match = re.search(r"\binet\s+(\d+\.\d+\.\d+\.\d+/\d+)", output)

    if not match:
        return None

    try:
        return ipaddress.ip_interface(match.group(1)).network
    except ValueError:
        return None


def pick_best_ip(ips: Sequence[str], network: Optional[ipaddress.IPv4Network]) -> Optional[str]:
    parsed_ips: list[ipaddress.IPv4Address] = []

    for raw_ip in ips:
        try:
            ip = ipaddress.ip_address(raw_ip)
        except ValueError:
            continue

        if not isinstance(ip, ipaddress.IPv4Address):
            continue

        if ip.is_loopback or ip.is_link_local:
            continue

        parsed_ips.append(ip)

    if network is not None:
        for ip in parsed_ips:
            if ip in network:
                return str(ip)

    if parsed_ips:
        return str(parsed_ips[0])

    return None


def qemu_ips_from_guest_agent_output(output: str) -> list[str]:
    try:
        data = json.loads(output)
    except json.JSONDecodeError:
        return ipv4_addresses_from_text(output)

    if isinstance(data, dict) and "return" in data:
        data = data["return"]

    ips: list[str] = []

    if isinstance(data, list):
        for iface in data:
            if not isinstance(iface, dict):
                continue

            for ip_data in iface.get("ip-addresses", []):
                if not isinstance(ip_data, dict):
                    continue

                if ip_data.get("ip-address-type") == "ipv4" and ip_data.get("ip-address"):
                    ips.append(str(ip_data["ip-address"]))

    return ips or ipv4_addresses_from_text(output)


def get_lxc_ip(
        config: Config,
        runner: CommandRunner,
        device: Device,
        network: Optional[ipaddress.IPv4Network],
        *,
        node: Optional[str] = None,
) -> Optional[str]:
    result = runner.run_cmd(
        build_lxc_ip_command(config, device, node=node),
        capture=True,
        check=False,
        quiet=True,
    )

    output = result.stdout or ""
    ips = ipv4_addresses_from_text(output)
    return pick_best_ip(ips, network)


def get_qemu_ip(
        config: Config,
        runner: CommandRunner,
        device: Device,
        network: Optional[ipaddress.IPv4Network],
        *,
        node: Optional[str] = None,
) -> Optional[str]:
    result = runner.run_cmd(
        build_qemu_ip_command(config, device, node=node),
        capture=True,
        check=False,
        quiet=True,
    )

    output = result.stdout or ""
    ips = qemu_ips_from_guest_agent_output(output)
    return pick_best_ip(ips, network)


def get_device_ip(
        config: Config,
        runner: CommandRunner,
        device: Device,
        *,
        node: Optional[str] = None,
) -> Optional[str]:
    target_node = node or get_device_current_node(config, runner, device) or device.host_node
    network = get_bridge_network(config, runner, device.bridge, node=target_node)

    if device.devtype == "lxc":
        return get_lxc_ip(config, runner, device, network, node=target_node)

    if device.devtype == "qemu":
        return get_qemu_ip(config, runner, device, network, node=target_node)

    raise ValueError(f"Unsupported device type: {device.devtype}")



def parse_proxmox_config(output: str) -> dict[str, str]:
    values: dict[str, str] = {}

    for line in output.splitlines():
        if ":" not in line:
            continue

        key, value = line.split(":", 1)
        values[key.strip()] = value.strip()

    return values


def get_device_config(
        config: Config,
        runner: CommandRunner,
        device: Device,
        *,
        node: Optional[str] = None,
) -> Optional[dict[str, str]]:
    target_node = node or get_device_current_node(config, runner, device) or device.host_node
    result = runner.run_cmd(
        build_device_config_command(config, device, node=target_node),
        capture=True,
        check=False,
        quiet=True,
    )

    if result.returncode != 0:
        return None

    return parse_proxmox_config(result.stdout or "")


def parse_qemu_disk_config(raw_disk: str) -> tuple[Optional[str], Optional[str]]:
    volume = raw_disk.split(",", 1)[0].strip()
    storage = volume.split(":", 1)[0] if ":" in volume else None
    size = None

    for part in raw_disk.split(",")[1:]:
        key, separator, value = part.strip().partition("=")
        if separator and key == "size":
            try:
                size = normalize_disk_size(value, "disk size")
            except ValueError:
                size = value
            break

    return storage, size


def compare_additional_disk_config(device: Device, values: dict[str, str]) -> list[str]:
    if device.additional_disk is None:
        return []

    raw_disk = values.get(device.additional_disk.slot)
    if raw_disk is None:
        return [f"additional_disk {device.additional_disk.slot} missing"]

    actual_storage, actual_size = parse_qemu_disk_config(raw_disk)
    differences: list[str] = []

    if actual_storage is not None and actual_storage != device.additional_disk.storage:
        differences.append(
            f"additional_disk {device.additional_disk.slot} storage "
            f"actual={actual_storage} desired={device.additional_disk.storage}"
        )

    if actual_size is not None and actual_size != device.additional_disk.size:
        differences.append(
            f"additional_disk {device.additional_disk.slot} size "
            f"actual={actual_size} desired={device.additional_disk.size}"
        )

    if actual_size is None:
        differences.append(f"additional_disk {device.additional_disk.slot} size desired={device.additional_disk.size}")

    return differences


def format_table(headers: Sequence[str], rows: Sequence[Sequence[object]]) -> str:
    all_rows = [[str(value) for value in row] for row in rows]
    widths = [
        max(len(str(header)), *(len(row[index]) for row in all_rows)) if all_rows else len(str(header))
        for index, header in enumerate(headers)
    ]

    header_line = "  ".join(str(header).ljust(widths[index]) for index, header in enumerate(headers))
    divider = "  ".join("-" * width for width in widths)
    row_lines = [
        "  ".join(row[index].ljust(widths[index]) for index in range(len(headers)))
        for row in all_rows
    ]

    return "\n".join([header_line, divider, *row_lines])


def status_rows(config: Config, runner: CommandRunner, devices: Sequence[Device]) -> list[list[str]]:
    rows: list[list[str]] = []

    for device in devices:
        current_node = get_device_current_node(config, runner, device)
        status = get_device_status(config, runner, device, node=current_node) if current_node else None
        ipaddr = "-"

        if status is not None and current_node is not None:
            ipaddr = get_device_ip(config, runner, device, node=current_node) or "-"

        rows.append([
            device.name,
            device.devtype,
            str(device.devid),
            status or "missing",
            current_node or "-",
            ipaddr,
            device.builder_node,
            device.host_node,
            device.base_name,
            str(device.cores),
            str(device.mem),
            format_bridges(device),
            format_additional_disk(device.additional_disk),
        ])

    return rows


def print_status(config: Config, runner: CommandRunner, devices: Sequence[Device]) -> None:
    print(format_table(
        [
            "name", "type", "id", "status", "node", "ip", "builder",
            "host", "template", "cores", "mem_mb", "bridges", "disk",
        ],
        status_rows(config, runner, devices),
    ))



def wait_for_status(
        config: Config,
        runner: CommandRunner,
        device: Device,
        desired_status: str,
        *,
        timeout: float,
        interval: float,
        node: Optional[str] = None,
) -> None:
    if runner.dry_run:
        print(f"Would wait for {device.name} to reach status '{desired_status}'.")
        return

    deadline = time.monotonic() + timeout
    last_status = "missing"

    while time.monotonic() <= deadline:
        target_node = node or get_device_current_node(config, runner, device)
        last_status = (
            get_device_status(config, runner, device, node=target_node)
            if target_node is not None
            else None
        ) or "missing"

        if last_status == desired_status:
            return

        time.sleep(interval)

    raise RuntimeError(
        f"Timed out waiting for {device.name} to reach status '{desired_status}' "
        f"(last status: {last_status})"
    )


def restart_device(
        config: Config,
        runner: CommandRunner,
        device: Device,
) -> None:
    status = get_device_status(config, runner, device)

    if status is None:
        raise RuntimeError(f"{device.name} does not exist; cannot restart.")

    if status == "running":
        manage_device(config, runner, device, "shutdown")
        wait_for_status(config, runner, device, "stopped", timeout=180.0, interval=5.0)
    else:
        print(f"{device.name} is {status}; skipping shutdown before restart.")

    start_device(config, runner, device)


def is_gateway_device(device: Device) -> bool:
    return len(device.bridges) > 1


def gateway_lan_bridge(device: Device) -> Optional[str]:
    if not is_gateway_device(device):
        return None

    return device.bridges[1]


def gateway_devices_by_lan_bridge(devices: Sequence[Device]) -> dict[str, Device]:
    gateways: dict[str, Device] = {}

    for device in devices:
        bridge = gateway_lan_bridge(device)
        if bridge is None:
            continue

        if bridge in gateways:
            raise RuntimeError(
                f"Multiple gateways define LAN bridge {bridge}: "
                f"{gateways[bridge].name}, {device.name}"
            )

        gateways[bridge] = device

    return gateways


def default_static_inventory_lines(config: Config) -> list[str]:
    return [
        "# Reference line\n",
        "[all:vars]\n",
        f"ansible_ssh_common_args='-o StrictHostKeyChecking=accept-new -J {config.pve}'\n",
    ]


def split_inventory_lines(config: Config) -> tuple[list[str], list[str]]:
    if not config.inventory_file.exists():
        return [], default_static_inventory_lines(config)

    lines = config.inventory_file.read_text(encoding="utf-8").splitlines(keepends=True)

    for index, line in enumerate(lines):
        if "# Reference line" in line:
            return lines[:index], lines[index:]

    return lines, default_static_inventory_lines(config)


def inventory_host_name(line: str) -> Optional[str]:
    stripped = line.strip()

    if not stripped or stripped.startswith("#") or stripped.startswith("["):
        return None

    if " ansible_host=" not in stripped:
        return None

    return stripped.split(maxsplit=1)[0]


def proxy_jump_target(user: str, host: str, port: int) -> str:
    if port == 22:
        return f"{user}@{host}"

    return f"{user}@{host}:{port}"


def inventory_ssh_common_args(
        config: Config,
        host: InventoryHost,
        gateway_hosts_by_bridge: dict[str, InventoryHost],
) -> str:
    gateway_host = gateway_hosts_by_bridge.get(host.device.bridge)
    proxy_jumps = [resolve_node_ssh(config, host.node)]

    if host.device.additional_proxy_jumps:
        proxy_jumps.extend(host.device.additional_proxy_jumps)
    elif gateway_host is not None and gateway_host.device.devid != host.device.devid:
        proxy_jumps.append(proxy_jump_target(gateway_host.device.user, gateway_host.ipaddr, gateway_host.device.port))

    return shlex.quote(f"-o StrictHostKeyChecking=accept-new -J {','.join(proxy_jumps)}")


def discover_inventory_hosts(
        config: Config,
        runner: CommandRunner,
        devices: Sequence[Device],
) -> list[InventoryHost]:
    hosts: list[InventoryHost] = []

    for device in devices:
        target_node = get_device_current_node(config, runner, device) or device.host_node
        ipaddr = get_device_ip(config, runner, device, node=target_node)

        if runner.dry_run and not ipaddr:
            ipaddr = "<dry-run-ip>"

        if not ipaddr:
            if is_gateway_device(device):
                raise RuntimeError(
                    f"Could not find IP address for gateway {device.name} "
                    f"({device.devtype} {device.devid})"
                )

            print(f"WARNING: Skipping inventory host {device.name}; no IP address found yet.")
            continue

        hosts.append(InventoryHost(device=device, node=target_node, ipaddr=ipaddr))

    return hosts


def inventory_gateway_hosts_by_bridge(
        devices: Sequence[Device],
        hosts: Sequence[InventoryHost],
) -> dict[str, InventoryHost]:
    gateway_devices = gateway_devices_by_lan_bridge(devices)
    hosts_by_devid = {host.device.devid: host for host in hosts}
    gateway_hosts: dict[str, InventoryHost] = {}

    for bridge, gateway in gateway_devices.items():
        gateway_host = hosts_by_devid.get(gateway.devid)
        if gateway_host is not None:
            gateway_hosts[bridge] = gateway_host

    return gateway_hosts


def render_host_line(
        config: Config,
        host: InventoryHost,
        gateway_hosts_by_bridge: dict[str, InventoryHost],
) -> str:
    device = host.device
    ssh_common_args = inventory_ssh_common_args(config, host, gateway_hosts_by_bridge)

    return (
        f"{device.name} ansible_host={host.ipaddr} ansible_user={device.user} "
        f"ansible_port={device.port} ansible_ssh_common_args={ssh_common_args}\n"
    )


def build_inventory_content(
        config: Config,
        runner: CommandRunner,
        devices: Sequence[Device],
        static_lines: Sequence[str],
        existing_host_lines: Sequence[str] = (),
) -> str:
    hosts = discover_inventory_hosts(config, runner, devices)
    gateway_hosts_by_bridge = inventory_gateway_hosts_by_bridge(devices, hosts)
    new_host_lines = [render_host_line(config, host, gateway_hosts_by_bridge) for host in hosts]
    new_host_names = {
        host_name
        for host_name in (inventory_host_name(line) for line in new_host_lines)
        if host_name is not None
    }
    kept_host_lines = [
        line
        for line in existing_host_lines
        if inventory_host_name(line) not in new_host_names
    ]
    host_lines = [*kept_host_lines, *new_host_lines]

    if host_lines and static_lines and not host_lines[-1].endswith("\n"):
        host_lines[-1] = f"{host_lines[-1]}\n"

    content = "".join([*host_lines, *static_lines])
    if content and not content.endswith("\n"):
        content = f"{content}\n"

    return content


def write_inventory_atomic(config: Config, content: str) -> None:
    temp_file = config.inventory_file.with_name(f".{config.inventory_file.name}.tmp")
    temp_file.write_text(content, encoding="utf-8")
    temp_file.replace(config.inventory_file)


def generate_inventory(
        config: Config,
        runner: CommandRunner,
        devices: Sequence[Device],
        *,
        append: bool = False,
) -> None:
    existing_host_lines, static_lines = split_inventory_lines(config)
    content = build_inventory_content(
        config,
        runner,
        devices,
        static_lines,
        existing_host_lines if append else (),
    )

    if runner.dry_run:
        print(content, end="")
        return

    write_inventory_atomic(config, content)

    for line in content.splitlines():
        if " ansible_host=" in line:
            print(f"Added inventory host: {line}")


def remove_known_host(config: Config, runner: CommandRunner, ipaddr: str, port: int) -> None:
    if not config.known_hosts_file.exists():
        print(f"known_hosts file does not exist yet: {config.known_hosts_file}")
        return

    targets = [ipaddr]

    if port != 22:
        targets.append(f"[{ipaddr}]:{port}")

    unique_targets = list(dict.fromkeys(targets))

    for target in unique_targets:
        runner.run_cmd(
            ["ssh-keygen", "-f", str(config.known_hosts_file), "-R", target],
            check=False,
        )


def trigger_request(
        config: Config,
        runner: CommandRunner,
        request: str,
        device: Device,
) -> None:
    print(f"\n#### {request}: {device.name} ({device.devtype} {device.devid}) ####")

    match request:
        case "clone":
            clone_device(config, runner, device)
        case "start":
            start_device(config, runner, device)
        case "shutdown":
            manage_device(config, runner, device, request)
        case "restart":
            restart_device(config, runner, device)
        case "destroy":
            destroy_device(config, runner, device)
        case _:
            raise ValueError(f"Unsupported request: {request}")


def trigger_devices(
        config: Config,
        runner: CommandRunner,
        request: str,
        devices: Sequence[Device],
) -> None:
    for device in devices:
        trigger_request(config, runner, request, device)

def main(argv: Optional[Sequence[str]] = None) -> int:
    args = parse_args(argv)
    start_time = int(time.time())
    exit_code = 0
    config: Optional[Config] = None
    runner: Optional[CommandRunner] = None
    devices: list[Device] = []

    try:
        project_dir = Path.cwd()
        config = load_config(project_dir, args.inventory_file, args.devices_file)
        devices = load_devices(config)

        runner = CommandRunner(config, dry_run=args.dry_run)

        if args.request == "clone":
            create_device_pools(config, runner, devices)

        if args.request == "inventory":
            generate_inventory(config, runner, devices, append=args.append_inventory)
        elif args.request == "status":
            print_status(config, runner, devices)
        else:
            trigger_devices(config, runner, args.request, devices)

    except KeyboardInterrupt:
        print("\nInterrupted by user.")
        exit_code = 130

    except Exception as exc:
        print(f"ERROR: {exc}")
        exit_code = 1

    finally:
        if (
                config is not None
                and runner is not None
                and args.request == "destroy"
        ):
            delete_device_pools(config, runner, devices)

        print_run_time(start_time)

    return exit_code


if __name__ == "__main__":
    sys.exit(main())
