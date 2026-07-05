// SPDX-License-Identifier: MIT

#include "box3d_unity_bridge.h"

#include <stdio.h>

int main(void)
{
	int major = 0;
	int minor = 0;
	int revision = 0;
	b3u_get_version(&major, &minor, &revision);

	uint32_t world = b3u_create_world(0.0f, -10.0f, 0.0f, 1);

	if (b3u_world_is_valid(world) == 0)
	{
		fprintf(stderr, "Failed to create Box3D world\n");
		return 1;
	}

	uint64_t ground = b3u_create_box_body(world, 0, 0.0f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 20.0f, 1.0f, 20.0f, 1.0f, 0.6f, 0.0f);
	uint64_t box = b3u_create_box_body(world, 2, 0.0f, 5.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 0.5f, 0.5f, 0.5f, 1.0f, 0.6f, 0.0f);

	if (ground == 0u || box == 0u)
	{
		fprintf(stderr, "Failed to create smoke-test bodies\n");
		b3u_destroy_world(world);
		return 1;
	}

	for (int i = 0; i < 180; ++i)
	{
		b3u_step_world(world, 1.0f / 60.0f, 4);
	}

	float px = 0.0f;
	float py = 0.0f;
	float pz = 0.0f;
	float rx = 0.0f;
	float ry = 0.0f;
	float rz = 0.0f;
	float rw = 1.0f;

	if (b3u_get_body_transform(box, &px, &py, &pz, &rx, &ry, &rz, &rw) == 0)
	{
		fprintf(stderr, "Failed to read smoke-test transform\n");
		b3u_destroy_world(world);
		return 1;
	}

	printf("Box3D %d.%d.%d smoke test: box position=(%.3f, %.3f, %.3f), awake=%d, bodies=%d, contacts=%d, bytes=%d\n",
		major,
		minor,
		revision,
		px,
		py,
		pz,
		b3u_get_awake_body_count(world),
		b3u_get_body_count(world),
		b3u_get_contact_count(world),
		b3u_get_byte_count());

	b3u_destroy_world(world);
	return 0;
}
