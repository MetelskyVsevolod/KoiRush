#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
mcs -warnaserror+ -out:Checks.exe Assets/Core/*.cs Packages/com.metelsky.syncshoal/Runtime/Core/*.cs Tests/Checks.cs
mono Checks.exe
