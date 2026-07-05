#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
BOX3D_DIR="$PROJECT_ROOT/External/box3d"
BUILD_DIR="$PROJECT_ROOT/Native/Build/Box3DUnityBridge/macOS"
PLUGIN_DIR="$PROJECT_ROOT/Assets/Plugins/Box3D/macOS"
PLUGIN_NAME="libbox3d_unity_v2.dylib"
SMOKE_NAME="box3d_unity_smoke"

if [[ ! -d "$BOX3D_DIR/src" ]]; then
	echo "Box3D source not found at $BOX3D_DIR" >&2
	exit 1
fi

mkdir -p "$BUILD_DIR" "$PLUGIN_DIR"

BOX3D_SOURCES=()
while IFS= read -r source_file; do
	BOX3D_SOURCES+=( "$source_file" )
done < <(find "$BOX3D_DIR/src" -maxdepth 1 -name '*.c' | sort)

COMMON_FLAGS=(
	-std=gnu17
	-O2
	-DNDEBUG
	-ffp-contract=off
	-fvisibility=hidden
	-Wall
	-Wextra
	-Wpedantic
	-Wno-missing-field-initializers
	-I"$BOX3D_DIR/include"
	-I"$BOX3D_DIR/src"
	-I"$SCRIPT_DIR"
)

ARCH_FLAGS=()
IFS=' ' read -r -a REQUESTED_ARCHS <<< "${ARCHS:-$(uname -m)}"
for arch in "${REQUESTED_ARCHS[@]}"; do
	ARCH_FLAGS+=( -arch "$arch" )
done

PLUGIN_PATH="$PLUGIN_DIR/$PLUGIN_NAME"
SMOKE_PATH="$BUILD_DIR/$SMOKE_NAME"

cc "${ARCH_FLAGS[@]}" "${COMMON_FLAGS[@]}" \
	-dynamiclib \
	-install_name "@rpath/$PLUGIN_NAME" \
	-o "$PLUGIN_PATH" \
	"$SCRIPT_DIR/box3d_unity_bridge.c" \
	"${BOX3D_SOURCES[@]}"

cc "${ARCH_FLAGS[@]}" "${COMMON_FLAGS[@]}" \
	-o "$SMOKE_PATH" \
	-Wl,-rpath,"$PLUGIN_DIR" \
	"$SCRIPT_DIR/smoke_test.c" \
	"$PLUGIN_PATH"

"$SMOKE_PATH"

echo "Built Unity native plugin: $PLUGIN_PATH"
