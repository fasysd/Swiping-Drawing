using System.Collections.Generic;
using SwipeBound.Tiles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SwipeBound.EditorTools
{
    /// <summary>
    /// Custom Inspector cho Tilemap3DColliderBaker.
    /// Hỗ trợ quét các ô có Tile trên Tilemap (kể cả Grid Cell Swizzle = XZY),
    /// gộp các ô liền kề thành hình chữ nhật lớn (Greedy Meshing) và sinh ra BoxCollider 3D.
    /// </summary>
    [CustomEditor(typeof(Tilemap3DColliderBaker))]
    public class Tilemap3DColliderBakerEditor : UnityEditor.Editor
    {
        private SerializedProperty _sourceTilemapProp;
        private SerializedProperty _colliderContainerProp;
        private SerializedProperty _colliderHeightProp;
        private SerializedProperty _colliderCenterYProp;
        private SerializedProperty _isTriggerProp;
        private SerializedProperty _colliderLayerProp;

        private void OnEnable()
        {
            // Bước 1: Liên kết các SerializedProperty từ component đích
            _sourceTilemapProp = serializedObject.FindProperty("_sourceTilemap");
            _colliderContainerProp = serializedObject.FindProperty("_colliderContainer");
            _colliderHeightProp = serializedObject.FindProperty("_colliderHeight");
            _colliderCenterYProp = serializedObject.FindProperty("_colliderCenterY");
            _isTriggerProp = serializedObject.FindProperty("_isTrigger");
            _colliderLayerProp = serializedObject.FindProperty("_colliderLayer");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            // Bước 2: Vẽ các trường cấu hình trong Inspector
            EditorGUILayout.PropertyField(_sourceTilemapProp);
            EditorGUILayout.PropertyField(_colliderContainerProp);
            EditorGUILayout.PropertyField(_colliderHeightProp);
            EditorGUILayout.PropertyField(_colliderCenterYProp);
            EditorGUILayout.PropertyField(_isTriggerProp);

            // Bước 3: Hiển thị dropdown chọn Layer trực quan thay vì nhập số
            _colliderLayerProp.intValue = EditorGUILayout.LayerField(
                new GUIContent("Collider Layer"),
                _colliderLayerProp.intValue
            );

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space(10f);

            Tilemap3DColliderBaker baker = (Tilemap3DColliderBaker)target;

            // Bước 4: Nút thao tác Bake và Clear
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Bake 3D Colliders", GUILayout.Height(30f)))
            {
                BakeColliders(baker);
            }

            if (GUILayout.Button("Clear Baked Colliders", GUILayout.Height(30f)))
            {
                ClearBakedColliders(baker);
            }

            EditorGUILayout.EndHorizontal();

            if (baker.SourceTilemap == null || baker.ColliderContainer == null)
            {
                EditorGUILayout.HelpBox(
                    "Vui lòng gán đầy đủ Source Tilemap và Collider Container trước khi Bake.",
                    MessageType.Warning
                );
            }
        }

        private static void BakeColliders(Tilemap3DColliderBaker baker)
        {
            // Bước 1: Kiểm tra tham chiếu hợp lệ trước khi xử lý
            if (baker.SourceTilemap == null || baker.ColliderContainer == null)
            {
                Debug.LogError("[Tilemap3DColliderBaker] Thiếu Source Tilemap hoặc Collider Container.", baker);
                return;
            }

            if (baker.ColliderHeight <= 0f)
            {
                Debug.LogError("[Tilemap3DColliderBaker] Collider Height phải lớn hơn 0.", baker);
                return;
            }

            Tilemap tilemap = baker.SourceTilemap;
            Transform container = baker.ColliderContainer;

            // Bước 2: Gom toàn bộ thao tác vào một nhóm Undo để có thể Ctrl+Z dễ dàng
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Bake Tilemap 3D Colliders");

            ClearChildrenImmediate(container);

            // Bước 3: Thu hẹp bounds về đúng vùng chứa tile và đọc lưới ô
            tilemap.CompressBounds();
            BoundsInt bounds = tilemap.cellBounds;

            int width = bounds.size.x;
            int height = bounds.size.y;

            if (width <= 0 || height <= 0)
            {
                Debug.LogWarning("[Tilemap3DColliderBaker] Tilemap không có ô Tile nào để bake.", baker);
                return;
            }

            bool[,] visited = new bool[width, height];
            bool[,] occupied = new bool[width, height];
            int totalTiles = 0;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Vector3Int cellPos = new Vector3Int(bounds.xMin + x, bounds.yMin + y, 0);
                    if (tilemap.HasTile(cellPos))
                    {
                        occupied[x, y] = true;
                        totalTiles++;
                    }
                }
            }

            // Bước 4: Gộp các ô liền kề thành các hình chữ nhật lớn (Greedy Meshing)
            List<RectInt> mergedRects = new List<RectInt>();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (!occupied[x, y] || visited[x, y])
                    {
                        continue;
                    }

                    // Mở rộng tối đa theo chiều ngang (trục X của Tilemap)
                    int rectWidth = 1;
                    while (x + rectWidth < width && occupied[x + rectWidth, y] && !visited[x + rectWidth, y])
                    {
                        rectWidth++;
                    }

                    // Mở rộng tối đa theo chiều dọc (trục Y của Tilemap) với cùng độ rộng rectWidth
                    int rectHeight = 1;
                    bool canExpandRow = true;
                    while (y + rectHeight < height && canExpandRow)
                    {
                        for (int checkX = x; checkX < x + rectWidth; checkX++)
                        {
                            if (!occupied[checkX, y + rectHeight] || visited[checkX, y + rectHeight])
                            {
                                canExpandRow = false;
                                break;
                            }
                        }

                        if (canExpandRow)
                        {
                            rectHeight++;
                        }
                    }

                    // Đánh dấu các ô đã được gộp
                    for (int markY = y; markY < y + rectHeight; markY++)
                    {
                        for (int markX = x; markX < x + rectWidth; markX++)
                        {
                            visited[markX, markY] = true;
                        }
                    }

                    mergedRects.Add(new RectInt(bounds.xMin + x, bounds.yMin + y, rectWidth, rectHeight));
                }
            }

            // Bước 5: Sinh BoxCollider 3D tương ứng cho từng hình chữ nhật đã gộp
            Transform tilemapTransform = tilemap.transform;
            int createdCount = 0;

            for (int i = 0; i < mergedRects.Count; i++)
            {
                RectInt rect = mergedRects[i];

                // Dùng CellToLocal để tự động khớp với Grid CellSize và CellSwizzle (XZY)
                Vector3 minLocal = tilemap.CellToLocal(new Vector3Int(rect.xMin, rect.yMin, 0));
                Vector3 maxLocal = tilemap.CellToLocal(new Vector3Int(rect.xMax, rect.yMax, 0));

                Vector3 localCenter = (minLocal + maxLocal) * 0.5f;
                localCenter.y = baker.ColliderCenterY;

                Vector3 colliderSize = new Vector3(
                    Mathf.Abs(maxLocal.x - minLocal.x),
                    baker.ColliderHeight,
                    Mathf.Abs(maxLocal.z - minLocal.z)
                );

                // Fallback nếu Grid đang để XYZ thay vì XZY (khi đó độ rộng thứ 2 nằm ở trục Y của CellToLocal)
                if (colliderSize.z <= Mathf.Epsilon && Mathf.Abs(maxLocal.y - minLocal.y) > Mathf.Epsilon)
                {
                    colliderSize.z = Mathf.Abs(maxLocal.y - minLocal.y);
                }

                GameObject colliderObj = new GameObject($"TileCollider_{i:D3}");
                Undo.RegisterCreatedObjectUndo(colliderObj, "Create Baked BoxCollider");

                colliderObj.layer = baker.ColliderLayer;
                colliderObj.transform.SetParent(container, false);
                colliderObj.transform.position = tilemapTransform.TransformPoint(localCenter);
                colliderObj.transform.rotation = tilemapTransform.rotation;

                BoxCollider box = colliderObj.AddComponent<BoxCollider>();
                box.center = Vector3.zero;
                box.size = colliderSize;
                box.isTrigger = baker.IsTrigger;

                createdCount++;
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(baker.gameObject.scene);

            Debug.Log(
                $"[Tilemap3DColliderBaker] Đã bake {totalTiles} ô Tile thành {createdCount} BoxCollider 3D trong '{container.name}'.",
                baker
            );
        }

        private static void ClearBakedColliders(Tilemap3DColliderBaker baker)
        {
            if (baker.ColliderContainer == null)
            {
                Debug.LogError("[Tilemap3DColliderBaker] Thiếu Collider Container.", baker);
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Clear Baked Tilemap 3D Colliders");

            int removedCount = ClearChildrenImmediate(baker.ColliderContainer);

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(baker.gameObject.scene);

            Debug.Log($"[Tilemap3DColliderBaker] Đã xóa {removedCount} BoxCollider con trong '{baker.ColliderContainer.name}'.", baker);
        }

        private static int ClearChildrenImmediate(Transform container)
        {
            int count = container.childCount;
            for (int i = count - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(container.GetChild(i).gameObject);
            }
            return count;
        }
    }
}
