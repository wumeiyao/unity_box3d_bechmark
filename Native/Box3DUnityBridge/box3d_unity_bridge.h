// SPDX-License-Identifier: MIT

#pragma once

#include <stdint.h>

#if defined(_WIN32)
#define B3U_API __declspec(dllexport)
#else
#define B3U_API __attribute__((visibility("default")))
#endif

#ifdef __cplusplus
extern "C" {
#endif

B3U_API void b3u_get_version(int* major, int* minor, int* revision);
B3U_API int b3u_is_double_precision(void);
B3U_API int b3u_get_byte_count(void);

B3U_API uint32_t b3u_create_world(float gravityX, float gravityY, float gravityZ, int workerCount);
B3U_API void b3u_destroy_world(uint32_t worldHandle);
B3U_API int b3u_world_is_valid(uint32_t worldHandle);
B3U_API void b3u_step_world(uint32_t worldHandle, float timeStep, int subStepCount);
B3U_API int b3u_get_awake_body_count(uint32_t worldHandle);
B3U_API int b3u_get_body_count(uint32_t worldHandle);
B3U_API int b3u_get_contact_count(uint32_t worldHandle);

B3U_API uint64_t b3u_create_box_body(
	uint32_t worldHandle,
	int bodyType,
	float positionX,
	float positionY,
	float positionZ,
	float rotationX,
	float rotationY,
	float rotationZ,
	float rotationW,
	float halfExtentX,
	float halfExtentY,
	float halfExtentZ,
	float density,
	float friction,
	float restitution);

B3U_API void b3u_destroy_body(uint64_t bodyHandle);
B3U_API int b3u_body_is_valid(uint64_t bodyHandle);
B3U_API int b3u_get_body_transform(
	uint64_t bodyHandle,
	float* positionX,
	float* positionY,
	float* positionZ,
	float* rotationX,
	float* rotationY,
	float* rotationZ,
	float* rotationW);

/// Writes 7 floats per body: px, py, pz, rx, ry, rz, rw.
/// Returns the number of valid transforms written.
B3U_API int b3u_get_body_transforms(uint64_t* bodyHandles, int bodyCount, float* transforms, int floatStride);

#ifdef __cplusplus
}
#endif
