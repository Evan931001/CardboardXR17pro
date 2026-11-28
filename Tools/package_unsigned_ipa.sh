#!/bin/bash
# Package the .app from an unsigned Xcode archive into an IPA that a sideloading tool can re-sign.
set -euo pipefail

if [[ $# -ne 2 ]]; then
  echo "Usage: $0 ARCHIVE.xcarchive OUTPUT.ipa" >&2
  exit 2
fi

archive=$1
output=$2
apps_dir="$archive/Products/Applications"

[[ -d "$apps_dir" ]] || {
  echo "Archive has no Applications directory: $apps_dir" >&2
  exit 1
}

shopt -s nullglob
apps=("$apps_dir"/*.app)
[[ ${#apps[@]} -eq 1 ]] || {
  echo "Expected exactly one .app in $apps_dir; found ${#apps[@]}" >&2
  exit 1
}

rm -rf Payload
mkdir Payload
cp -R "${apps[0]}" Payload/
/usr/bin/ditto -c -k --sequesterRsrc --keepParent Payload "$output"

[[ -s "$output" ]] || {
  echo "IPA was not created: $output" >&2
  exit 1
}

echo "Created unsigned IPA: $output"

