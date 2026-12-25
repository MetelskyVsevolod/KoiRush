#!/bin/bash
set -eu
cd "$(dirname "$0")/.."
out=$(mktemp -d)
trap 'rm -f "$out/check.exe" "$out/pose.exe" && rmdir "$out"' EXIT
mcs -warnaserror+ -out:"$out/check.exe" Runtime/Core/*.cs Tests~/Checks.cs
mono "$out/check.exe"
# Unity assigns the serialized field, so the compiler never sees a write (CS0649).
mcs -warnaserror+ -nowarn:0649 -out:"$out/pose.exe" Runtime/Core/*.cs Runtime/Unity/*.cs \
    Tests~/UnityStub.cs Tests~/PoseChecks.cs
mono "$out/pose.exe"
