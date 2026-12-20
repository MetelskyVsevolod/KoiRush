#!/bin/sh
set -eu
cd "$(dirname "$0")/.."
mcs -warnaserror+ -out:Checks.exe Assets/Core/*.cs Tests/Checks.cs
mono Checks.exe
