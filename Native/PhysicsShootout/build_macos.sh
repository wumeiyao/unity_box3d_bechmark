#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
BUILD_DIR="$PROJECT_ROOT/Native/Build/PhysicsShootout/macOS"
BOX3D_DIR="$PROJECT_ROOT/External/box3d"
PHYSX4_ROOT="$PROJECT_ROOT/External/PhysX4"
PHYSX4_SDK="$PHYSX4_ROOT/physx"
PHYSX4_LIB_DIR="$PHYSX4_SDK/bin/mac.x86_64/release"
OUTPUT="$BUILD_DIR/physics_shootout"
BOX3D_OBJ_DIR="$BUILD_DIR/box3d_obj"

mkdir -p "$BUILD_DIR" "$BOX3D_OBJ_DIR"

BOX3D_SOURCES=()
while IFS= read -r source_file; do
	BOX3D_SOURCES+=( "$source_file" )
done < <(find "$BOX3D_DIR/src" -maxdepth 1 -name '*.c' | sort)

PHYSX_LIBS=(
	"$PHYSX4_LIB_DIR/libPhysXExtensions_static_64.a"
	"$PHYSX4_LIB_DIR/libPhysX_static_64.a"
	"$PHYSX4_LIB_DIR/libPhysXCooking_static_64.a"
	"$PHYSX4_LIB_DIR/libPhysXCommon_static_64.a"
	"$PHYSX4_LIB_DIR/libPhysXPvdSDK_static_64.a"
	"$PHYSX4_LIB_DIR/libPhysXFoundation_static_64.a"
)

for library in "${PHYSX_LIBS[@]}"; do
	if [[ ! -f "$library" ]]; then
		echo "Missing PhysX library: $library" >&2
		echo "Build PhysX first with the project setup notes in Native/PhysicsShootout/README.md" >&2
		exit 1
	fi
done

BOX3D_OBJECTS=()
for source_file in "${BOX3D_SOURCES[@]}"; do
	object_file="$BOX3D_OBJ_DIR/$(basename "${source_file%.c}").o"
	clang \
		-arch x86_64 \
		-std=gnu17 \
		-O3 \
		-DNDEBUG \
		-ffp-contract=off \
		-I"$BOX3D_DIR/include" \
		-I"$BOX3D_DIR/src" \
		-c "$source_file" \
		-o "$object_file"
	BOX3D_OBJECTS+=( "$object_file" )
done

clang++ \
	-arch x86_64 \
	-std=c++17 \
	-O3 \
	-DNDEBUG \
	-DPX_PHYSX_STATIC_LIB \
	-DPX_SUPPORT_PVD=0 \
	-I"$BOX3D_DIR/include" \
	-I"$BOX3D_DIR/src" \
	-I"$PHYSX4_SDK/include" \
	-I"$PHYSX4_ROOT/pxshared/include" \
	-I"$PHYSX4_SDK/include/extensions" \
	"$SCRIPT_DIR/physics_shootout.cpp" \
	"${BOX3D_OBJECTS[@]}" \
	"${PHYSX_LIBS[@]}" \
	-framework Foundation \
	-o "$OUTPUT"

echo "Built $OUTPUT"
