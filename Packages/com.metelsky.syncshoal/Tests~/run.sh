#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
out=$(mktemp -d)
trap 'rm -f "$out/check.exe" && rmdir "$out"' EXIT
mcs -warnaserror+ -out:"$out/check.exe" Runtime/Core/*.cs Tests~/Checks.cs
mono "$out/check.exe"
