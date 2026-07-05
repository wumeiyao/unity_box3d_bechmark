// SPDX-License-Identifier: MIT

#include "box3d_unity_bridge.h"

#include <box3d/box3d.h>

static b3Vec3 b3u_make_vec3(float x, float y, float z)
{
	b3Vec3 value = { x, y, z };
	return value;
}

static b3Quat b3u_make_quat(float x, float y, float z, float w)
{
	b3Quat value = { { x, y, z }, w };
	return value;
}

static b3BodyType b3u_to_body_type(int bodyType)
{
	if (bodyType <= (int)b3_staticBody)
	{
		return b3_staticBody;
	}

	if (bodyType >= (int)b3_dynamicBody)
	{
		return b3_dynamicBody;
	}

	return (b3BodyType)bodyType;
}

void b3u_get_version(int* major, int* minor, int* revision)
{
	b3Version version = b3GetVersion();

	if (major != 0)
	{
		*major = version.major;
	}

	if (minor != 0)
	{
		*minor = version.minor;
	}

	if (revision != 0)
	{
		*revision = version.revision;
	}
}

int b3u_is_double_precision(void)
{
	return b3IsDoublePrecision() ? 1 : 0;
}

int b3u_get_byte_count(void)
{
	return b3GetByteCount();
}

uint32_t b3u_create_world(float gravityX, float gravityY, float gravityZ, int workerCount)
{
	b3WorldDef worldDef = b3DefaultWorldDef();
	worldDef.gravity = b3u_make_vec3(gravityX, gravityY, gravityZ);
	worldDef.workerCount = workerCount > 0 ? (uint32_t)workerCount : 1u;

	b3WorldId worldId = b3CreateWorld(&worldDef);
	return b3StoreWorldId(worldId);
}

void b3u_destroy_world(uint32_t worldHandle)
{
	b3WorldId worldId = b3LoadWorldId(worldHandle);

	if (b3World_IsValid(worldId))
	{
		b3DestroyWorld(worldId);
	}
}

int b3u_world_is_valid(uint32_t worldHandle)
{
	return b3World_IsValid(b3LoadWorldId(worldHandle)) ? 1 : 0;
}

void b3u_step_world(uint32_t worldHandle, float timeStep, int subStepCount)
{
	b3WorldId worldId = b3LoadWorldId(worldHandle);

	if (b3World_IsValid(worldId))
	{
		b3World_Step(worldId, timeStep, subStepCount > 0 ? subStepCount : 1);
	}
}

int b3u_get_awake_body_count(uint32_t worldHandle)
{
	b3WorldId worldId = b3LoadWorldId(worldHandle);
	return b3World_IsValid(worldId) ? b3World_GetAwakeBodyCount(worldId) : 0;
}

int b3u_get_body_count(uint32_t worldHandle)
{
	b3WorldId worldId = b3LoadWorldId(worldHandle);

	if (b3World_IsValid(worldId) == false)
	{
		return 0;
	}

	b3Counters counters = b3World_GetCounters(worldId);
	return counters.bodyCount;
}

int b3u_get_contact_count(uint32_t worldHandle)
{
	b3WorldId worldId = b3LoadWorldId(worldHandle);

	if (b3World_IsValid(worldId) == false)
	{
		return 0;
	}

	b3Counters counters = b3World_GetCounters(worldId);
	return counters.contactCount;
}

uint64_t b3u_create_box_body(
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
	float restitution)
{
	b3WorldId worldId = b3LoadWorldId(worldHandle);

	if (b3World_IsValid(worldId) == false)
	{
		return 0u;
	}

	b3BodyDef bodyDef = b3DefaultBodyDef();
	bodyDef.type = b3u_to_body_type(bodyType);
	bodyDef.position = b3u_make_vec3(positionX, positionY, positionZ);
	bodyDef.rotation = b3u_make_quat(rotationX, rotationY, rotationZ, rotationW);

	b3BodyId bodyId = b3CreateBody(worldId, &bodyDef);

	if (b3Body_IsValid(bodyId) == false)
	{
		return 0u;
	}

	b3ShapeDef shapeDef = b3DefaultShapeDef();
	shapeDef.density = density > 0.0f ? density : 1.0f;
	shapeDef.baseMaterial.friction = friction >= 0.0f ? friction : 0.6f;
	shapeDef.baseMaterial.restitution = restitution >= 0.0f ? restitution : 0.0f;

	b3BoxHull hull = b3MakeBoxHull(halfExtentX, halfExtentY, halfExtentZ);
	b3ShapeId shapeId = b3CreateHullShape(bodyId, &shapeDef, &hull.base);

	if (b3Shape_IsValid(shapeId) == false)
	{
		b3DestroyBody(bodyId);
		return 0u;
	}

	return b3StoreBodyId(bodyId);
}

void b3u_destroy_body(uint64_t bodyHandle)
{
	b3BodyId bodyId = b3LoadBodyId(bodyHandle);

	if (b3Body_IsValid(bodyId))
	{
		b3DestroyBody(bodyId);
	}
}

int b3u_body_is_valid(uint64_t bodyHandle)
{
	return b3Body_IsValid(b3LoadBodyId(bodyHandle)) ? 1 : 0;
}

int b3u_get_body_transform(
	uint64_t bodyHandle,
	float* positionX,
	float* positionY,
	float* positionZ,
	float* rotationX,
	float* rotationY,
	float* rotationZ,
	float* rotationW)
{
	b3BodyId bodyId = b3LoadBodyId(bodyHandle);

	if (b3Body_IsValid(bodyId) == false)
	{
		return 0;
	}

	b3WorldTransform transform = b3Body_GetTransform(bodyId);

	if (positionX != 0)
	{
		*positionX = (float)transform.p.x;
	}

	if (positionY != 0)
	{
		*positionY = (float)transform.p.y;
	}

	if (positionZ != 0)
	{
		*positionZ = (float)transform.p.z;
	}

	if (rotationX != 0)
	{
		*rotationX = transform.q.v.x;
	}

	if (rotationY != 0)
	{
		*rotationY = transform.q.v.y;
	}

	if (rotationZ != 0)
	{
		*rotationZ = transform.q.v.z;
	}

	if (rotationW != 0)
	{
		*rotationW = transform.q.s;
	}

	return 1;
}

int b3u_get_body_transforms(uint64_t* bodyHandles, int bodyCount, float* transforms, int floatStride)
{
	if (bodyHandles == 0 || transforms == 0 || bodyCount <= 0 || floatStride < 7)
	{
		return 0;
	}

	int validCount = 0;

	for (int i = 0; i < bodyCount; ++i)
	{
		b3BodyId bodyId = b3LoadBodyId(bodyHandles[i]);
		float* output = transforms + (i * floatStride);

		if (b3Body_IsValid(bodyId) == false)
		{
			output[0] = 0.0f;
			output[1] = 0.0f;
			output[2] = 0.0f;
			output[3] = 0.0f;
			output[4] = 0.0f;
			output[5] = 0.0f;
			output[6] = 1.0f;
			continue;
		}

		b3WorldTransform transform = b3Body_GetTransform(bodyId);
		output[0] = (float)transform.p.x;
		output[1] = (float)transform.p.y;
		output[2] = (float)transform.p.z;
		output[3] = transform.q.v.x;
		output[4] = transform.q.v.y;
		output[5] = transform.q.v.z;
		output[6] = transform.q.s;
		validCount += 1;
	}

	return validCount;
}
