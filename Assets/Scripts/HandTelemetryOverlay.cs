using UnityEngine;
using UnityEngine.UI;

namespace StudioKarya.ARVR
{
    /// <summary>
    /// Renderer kerangka tangan bergaya Architectural Blueprint (Ivory + Terracotta Amber)
    /// lengkap dengan Pinch Gauge Bar antara ujung jempol (#4) dan ujung telunjuk (#8).
    /// </summary>
    public class HandTelemetryOverlay : MaskableGraphic
    {
        private static readonly int[,] BoneConnections = new int[,]
        {
            {0,1}, {1,2}, {2,3}, {3,4},
            {0,5}, {5,6}, {6,7}, {7,8},
            {5,9}, {9,10}, {10,11}, {11,12},
            {9,13}, {13,14}, {14,15}, {15,16},
            {13,17}, {17,18}, {18,19}, {19,20},
            {0,17}
        };

        private bool hasHand;
        private readonly Vector2[] pts = new Vector2[21];
        private HandPoseType pose;
        private float pinchLevel;

        private readonly Color colBone = new Color(0.96f, 0.94f, 0.89f, 0.85f);
        private readonly Color colNode = new Color(0.91f, 0.48f, 0.14f, 1f);
        private readonly Color colPinchActive = new Color(0.17f, 0.71f, 0.45f, 1f);
        private readonly Color colHalo = new Color(0.96f, 0.94f, 0.89f, 0.35f);

        public void UpdateTelemetry(bool detected, Vector2[] screenPts, HandPoseType activePose, float pinch)
        {
            hasHand = detected;
            pose = activePose;
            pinchLevel = pinch;
            if (detected && screenPts != null && screenPts.Length >= 21)
            {
                for (int i = 0; i < 21; i++) pts[i] = screenPts[i];
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!hasHand) return;

            Canvas c = canvas;
            Camera uiCam = (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay) ? c.worldCamera : null;

            Vector2[] localPts = new Vector2[21];
            for (int i = 0; i < 21; i++)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, pts[i], uiCam, out localPts[i]);
            }

            // 1. Gambar garis tulang ivory
            for (int b = 0; b < BoneConnections.GetLength(0); b++)
            {
                int a = BoneConnections[b, 0];
                int k = BoneConnections[b, 1];
                AddSegment(vh, localPts[a], localPts[k], 3.2f, colBone);
            }

            // 2. Gambar Pinch-Gauge Bridge antara ujung jempol (4) & telunjuk (8)
            Color bridgeCol = Color.Lerp(colNode, colPinchActive, pinchLevel);
            AddSegment(vh, localPts[4], localPts[8], 2.5f + pinchLevel * 4.5f, bridgeCol);

            // 3. Gambar sendi & halo ujung jari
            for (int i = 0; i < 21; i++)
            {
                bool isPinchTip = (i == 4 || i == 8);
                bool isOtherTip = (i == 12 || i == 16 || i == 20);
                float r = isPinchTip ? 9f : (isOtherTip ? 6.5f : 4.5f);
                Color jc = isPinchTip ? bridgeCol : (i == 0 ? Color.white : colNode);

                if (isPinchTip)
                {
                    AddHexNode(vh, localPts[i], 16f, colHalo);
                }
                AddHexNode(vh, localPts[i], r, jc);
            }

            // 4. Reticle di antara jari cubit atau pusat telapak
            Vector2 center = pose == HandPoseType.Pinch
                ? (localPts[4] + localPts[8]) * 0.5f
                : (localPts[0] + localPts[9]) * 0.5f;
            AddRing(vh, center, 22f, 26f, bridgeCol);
        }

        private static void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color col)
        {
            Vector2 dir = (b - a);
            if (dir.sqrMagnitude < 0.01f) return;
            Vector2 n = new Vector2(-dir.y, dir.x).normalized * (thickness * 0.5f);

            int idx = vh.currentVertCount;
            vh.AddVert(a - n, col, Vector2.zero);
            vh.AddVert(a + n, col, Vector2.zero);
            vh.AddVert(b + n, col, Vector2.zero);
            vh.AddVert(b - n, col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }

        private static void AddHexNode(VertexHelper vh, Vector2 center, float radius, Color col)
        {
            int sides = 8;
            int centerIdx = vh.currentVertCount;
            vh.AddVert(center, col, Vector2.zero);
            for (int i = 0; i < sides; i++)
            {
                float ang = (i / (float)sides) * Mathf.PI * 2f;
                vh.AddVert(center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius, col, Vector2.zero);
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                vh.AddTriangle(centerIdx, centerIdx + 1 + i, centerIdx + 1 + next);
            }
        }

        private static void AddRing(VertexHelper vh, Vector2 center, float innerR, float outerR, Color col)
        {
            int segs = 16;
            int start = vh.currentVertCount;
            for (int i = 0; i < segs; i++)
            {
                float ang = (i / (float)segs) * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                vh.AddVert(center + dir * innerR, col, Vector2.zero);
                vh.AddVert(center + dir * outerR, col, Vector2.zero);
            }
            for (int i = 0; i < segs; i++)
            {
                int i0 = start + i * 2;
                int i1 = start + i * 2 + 1;
                int n0 = start + ((i + 1) % segs) * 2;
                int n1 = start + ((i + 1) % segs) * 2 + 1;
                vh.AddTriangle(i0, i1, n1);
                vh.AddTriangle(i0, n1, n0);
            }
        }
    }
}
