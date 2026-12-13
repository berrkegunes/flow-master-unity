using UnityEngine;

namespace FlowMaster.Presentation
{
    /// <summary>
    /// Procedural Cyberpunk 3D geometry builder: slim holographic chevrons, hollow neon rings,
    /// and neon-rimmed cyberdeck board chassis — zero external 3D assets required.
    /// </summary>
    public static class VisualFactory
    {
        private static Mesh _cachedChevronMesh;
        private static Mesh _cachedRingMesh;

        /// <summary>
        /// Slim extruded 3D geometric chevron pointing along +Z (Direction.North).
        /// </summary>
        public static Mesh GetOrCreateChevronMesh()
        {
            if (_cachedChevronMesh != null)
            {
                return _cachedChevronMesh;
            }

            Vector2[] footprint = new Vector2[]
            {
                new Vector2( 0.00f,  0.19f),
                new Vector2( 0.23f, -0.05f),
                new Vector2( 0.16f, -0.12f),
                new Vector2( 0.00f,  0.04f),
                new Vector2(-0.16f, -0.12f),
                new Vector2(-0.23f, -0.05f)
            };

            int[] topTris = new int[]
            {
                0, 1, 2,
                0, 2, 3,
                0, 3, 4,
                0, 4, 5
            };

            const float height = 0.032f;
            int n = footprint.Length;
            Vector3[] vertices = new Vector3[n * 2 + n * 4];
            int[] triangles = new int[topTris.Length * 2 + n * 6];

            for (int i = 0; i < n; i++)
            {
                vertices[i] = new Vector3(footprint[i].x, height, footprint[i].y);
                vertices[n + i] = new Vector3(footprint[i].x, 0f, footprint[i].y);
            }

            int t = 0;
            for (int i = 0; i < topTris.Length; i++) triangles[t++] = topTris[i];
            for (int i = 0; i < topTris.Length; i += 3)
            {
                triangles[t++] = n + topTris[i];
                triangles[t++] = n + topTris[i + 2];
                triangles[t++] = n + topTris[i + 1];
            }

            int vBase = n * 2;
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                int idx = vBase + i * 4;
                vertices[idx + 0] = new Vector3(footprint[i].x, height, footprint[i].y);
                vertices[idx + 1] = new Vector3(footprint[next].x, height, footprint[next].y);
                vertices[idx + 2] = new Vector3(footprint[next].x, 0f, footprint[next].y);
                vertices[idx + 3] = new Vector3(footprint[i].x, 0f, footprint[i].y);

                triangles[t++] = idx + 0;
                triangles[t++] = idx + 2;
                triangles[t++] = idx + 1;
                triangles[t++] = idx + 0;
                triangles[t++] = idx + 3;
                triangles[t++] = idx + 2;
            }

            Mesh mesh = new Mesh { name = "FlowMaster_CyberChevron" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            _cachedChevronMesh = mesh;
            return _cachedChevronMesh;
        }

        /// <summary>
        /// Clean extruded hollow 3D ring mesh (radius 0.5 outer, 0.40 inner, centered at Y=0).
        /// Used for holographic sphere gyro-rings, source emitters, and floating target portals.
        /// </summary>
        public static Mesh GetOrCreateRingMesh()
        {
            if (_cachedRingMesh != null)
            {
                return _cachedRingMesh;
            }

            const int segments = 32;
            const float outerR = 0.50f;
            const float innerR = 0.41f;
            const float halfH = 0.025f;

            // 4 rings of vertices: topOuter, topInner, botOuter, botInner
            Vector3[] verts = new Vector3[segments * 4];
            int[] tris = new int[segments * 24];

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                int b = i * 4;
                verts[b + 0] = new Vector3(cos * outerR, halfH, sin * outerR);  // topOuter
                verts[b + 1] = new Vector3(cos * innerR, halfH, sin * innerR);  // topInner
                verts[b + 2] = new Vector3(cos * outerR, -halfH, sin * outerR); // botOuter
                verts[b + 3] = new Vector3(cos * innerR, -halfH, sin * innerR); // botInner
            }

            int t = 0;
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                int a = i * 4;
                int b = next * 4;

                // Top face
                tris[t++] = a + 0; tris[t++] = a + 1; tris[t++] = b + 0;
                tris[t++] = a + 1; tris[t++] = b + 1; tris[t++] = b + 0;

                // Bottom face
                tris[t++] = a + 2; tris[t++] = b + 2; tris[t++] = a + 3;
                tris[t++] = a + 3; tris[t++] = b + 2; tris[t++] = b + 3;

                // Outer rim
                tris[t++] = a + 0; tris[t++] = b + 0; tris[t++] = a + 2;
                tris[t++] = a + 2; tris[t++] = b + 0; tris[t++] = b + 2;

                // Inner rim
                tris[t++] = a + 1; tris[t++] = a + 3; tris[t++] = b + 1;
                tris[t++] = a + 3; tris[t++] = b + 3; tris[t++] = b + 1;
            }

            Mesh mesh = new Mesh { name = "FlowMaster_CyberRing" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            _cachedRingMesh = mesh;
            return _cachedRingMesh;
        }

        public static GameObject CreateRingVisual(Transform parent, string name, Material material, Vector3 localPos, Vector3 localScale)
        {
            GameObject ring = new GameObject(name);
            ring.transform.SetParent(parent, false);
            ring.transform.localPosition = localPos;
            ring.transform.localScale = localScale;

            MeshFilter mf = ring.AddComponent<MeshFilter>();
            mf.sharedMesh = GetOrCreateRingMesh();

            MeshRenderer mr = ring.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            return ring;
        }

        public static GameObject CreateBoardPedestal(Transform parent, int width, int height, float tileSpacing, MaterialLibrary materials)
        {
            GameObject pedestal = new GameObject("CyberDeckChassis");
            pedestal.transform.SetParent(parent, false);

            float totalW = width * tileSpacing + 0.62f;
            float totalH = height * tileSpacing + 0.62f;

            // Main obsidian chassis slab
            GameObject basePlate = CreatePrimitiveNoCollider(PrimitiveType.Cube, "ChassisSlab", pedestal.transform);
            basePlate.transform.localPosition = new Vector3(0f, -0.22f, 0f);
            basePlate.transform.localScale = new Vector3(totalW, 0.26f, totalH);
            basePlate.GetComponent<Renderer>().sharedMaterial = materials.BoardFrameMaterial;

            // Recessed lower under-chassis plate for floating cyberdeck depth
            GameObject underPlate = CreatePrimitiveNoCollider(PrimitiveType.Cube, "UnderChassis", pedestal.transform);
            underPlate.transform.localPosition = new Vector3(0f, -0.39f, 0f);
            underPlate.transform.localScale = new Vector3(totalW - 0.55f, 0.10f, totalH - 0.55f);
            underPlate.GetComponent<Renderer>().sharedMaterial = materials.BoardTrimMaterial;

            // Metallic outer rails
            float railHeight = 0.13f;
            float railThick = 0.15f;
            float yPos = -0.055f;

            CreateBar(pedestal.transform, "Rail_N", new Vector3(0f, yPos, totalH * 0.5f - railThick * 0.5f), new Vector3(totalW, railHeight, railThick), materials.BoardTrimMaterial);
            CreateBar(pedestal.transform, "Rail_S", new Vector3(0f, yPos, -totalH * 0.5f + railThick * 0.5f), new Vector3(totalW, railHeight, railThick), materials.BoardTrimMaterial);
            CreateBar(pedestal.transform, "Rail_E", new Vector3(totalW * 0.5f - railThick * 0.5f, yPos, 0f), new Vector3(railThick, railHeight, totalH - railThick * 2f), materials.BoardTrimMaterial);
            CreateBar(pedestal.transform, "Rail_W", new Vector3(-totalW * 0.5f + railThick * 0.5f, yPos, 0f), new Vector3(railThick, railHeight, totalH - railThick * 2f), materials.BoardTrimMaterial);

            // Hairline glowing neon cyan perimeter strips along the top rim of the cyberdeck
            float neonY = 0.022f;
            float neonThick = 0.032f;
            float neonInset = 0.06f;
            CreateBar(pedestal.transform, "NeonRim_N", new Vector3(0f, neonY, totalH * 0.5f - neonInset), new Vector3(totalW - 0.10f, 0.024f, neonThick), materials.DeckNeonTrimMaterial);
            CreateBar(pedestal.transform, "NeonRim_S", new Vector3(0f, neonY, -totalH * 0.5f + neonInset), new Vector3(totalW - 0.10f, 0.024f, neonThick), materials.DeckNeonTrimMaterial);
            CreateBar(pedestal.transform, "NeonRim_E", new Vector3(totalW * 0.5f - neonInset, neonY, 0f), new Vector3(neonThick, 0.024f, totalH - 0.10f), materials.DeckNeonTrimMaterial);
            CreateBar(pedestal.transform, "NeonRim_W", new Vector3(-totalW * 0.5f + neonInset, neonY, 0f), new Vector3(neonThick, 0.024f, totalH - 0.10f), materials.DeckNeonTrimMaterial);

            // Corner cyber-magenta accent tabs
            float cornerX = totalW * 0.5f + 0.01f;
            float cornerZ = totalH * 0.5f + 0.01f;
            CreateBar(pedestal.transform, "Corner_NE", new Vector3(cornerX - 0.18f, neonY + 0.01f, cornerZ - 0.18f), new Vector3(0.22f, 0.04f, 0.22f), materials.BarrierHazardMaterial);
            CreateBar(pedestal.transform, "Corner_NW", new Vector3(-cornerX + 0.18f, neonY + 0.01f, cornerZ - 0.18f), new Vector3(0.22f, 0.04f, 0.22f), materials.BarrierHazardMaterial);
            CreateBar(pedestal.transform, "Corner_SE", new Vector3(cornerX - 0.18f, neonY + 0.01f, -cornerZ + 0.18f), new Vector3(0.22f, 0.04f, 0.22f), materials.BarrierHazardMaterial);
            CreateBar(pedestal.transform, "Corner_SW", new Vector3(-cornerX + 0.18f, neonY + 0.01f, -cornerZ + 0.18f), new Vector3(0.22f, 0.04f, 0.22f), materials.BarrierHazardMaterial);

            return pedestal;
        }

        public static GameObject CreateChevronVisual(Transform parent, string name, Material material, Vector3 localPosition, float scale = 1f)
        {
            GameObject chevron = new GameObject(name);
            chevron.transform.SetParent(parent, false);
            chevron.transform.localPosition = localPosition;
            chevron.transform.localScale = Vector3.one * scale;

            MeshFilter mf = chevron.AddComponent<MeshFilter>();
            mf.sharedMesh = GetOrCreateChevronMesh();

            MeshRenderer mr = chevron.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            return chevron;
        }

        public static GameObject CreatePrimitiveNoCollider(PrimitiveType type, string name, Transform parent)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.Destroy(col);
            }

            return go;
        }

        private static void CreateBar(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject bar = CreatePrimitiveNoCollider(PrimitiveType.Cube, name, parent);
            bar.transform.localPosition = pos;
            bar.transform.localScale = scale;
            Renderer r = bar.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
