using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MossyCavern
{
    public class CavernMapSystem : MonoBehaviour
    {
        [Serializable]
        public class ZoneMapData
        {
            public string zoneName;
            public Rect worldBounds;
            public int cols;
            public int rows;
            public bool[] discovered;
            public bool[] pending;
            public Color biomeColor = new Color(0.24f, 0.56f, 0.52f, 0.92f);
        }

        [Serializable]
        private class SavePayload
        {
            public int lastZoneIndex;
            public List<ZoneSaveEntry> zones = new List<ZoneSaveEntry>();
        }

        [Serializable]
        private class ZoneSaveEntry
        {
            public string name;
            public List<int> discoveredIndices = new List<int>();
        }

        [Header("Exploration Settings")]
        public float cellSize = 1.6f;
        public float revealRadius = 3.2f;
        [Tooltip("If true, new cells are committed to the map when resting at a Bench (Hollow Knight Quill style).")]
        public bool requireBenchToCommit = false;

        public IReadOnlyList<ZoneMapData> Zones => zoneMaps;
        public bool IsDirty { get; private set; }
        public int CurrentZoneIndex => world != null ? world.CurrentZoneIndex : 0;
        public Vector2 PlayerPosition => player != null ? (Vector2)player.transform.position : Vector2.zero;

        private readonly List<ZoneMapData> zoneMaps = new List<ZoneMapData>();
        private CavernWorldManager world;
        private CavernPlayerController player;
        private string SavePath => Path.Combine(Application.persistentDataPath, "mossy_cavern_map.json");

        public event Action MapUpdated;

        private void Awake()
        {
            world = FindAnyObjectByType<CavernWorldManager>();
            var session = FindAnyObjectByType<CavernGameSession>();
            if (session != null) player = session.player;
            BuildZoneGrids();
        }

        private void BuildZoneGrids()
        {
            zoneMaps.Clear();
            if (world != null && world.useAdditiveScenes && world.zoneCatalog != null && world.zoneCatalog.Length > 0)
            {
                foreach (var def in world.zoneCatalog)
                    if (def != null) AddZone(def.displayName, def.mapBounds, def.biomeColor);
            }
            else if (world != null && world.zones != null && world.zones.Length > 0)
            {
                foreach (var z in world.zones)
                {
                    if (z == null) continue;
                    // Expand camera bounds slightly to cover the full playable room
                    float minX = z.cameraX.x - 6f;
                    float maxX = z.cameraX.y + 6f;
                    float minY = z.cameraY.x - 4f;
                    float maxY = z.cameraY.y + 4f;
                    AddZone(z.displayName, new Rect(minX, minY, maxX - minX, maxY - minY));
                }
            }
            else
            {
                AddZone("Cueva Entrada", new Rect(0f, -2f, 32f, 12f));
            }
        }

        private void AddZone(string zoneName, Rect bounds, Color? biomeColor = null)
        {
            int cols = Mathf.Max(4, Mathf.CeilToInt(bounds.width / cellSize));
            int rows = Mathf.Max(3, Mathf.CeilToInt(bounds.height / cellSize));
            zoneMaps.Add(new ZoneMapData
            {
                zoneName = string.IsNullOrEmpty(zoneName) ? "Caverna" : zoneName,
                worldBounds = bounds,
                cols = cols,
                rows = rows,
                discovered = new bool[cols * rows],
                pending = new bool[cols * rows],
                biomeColor = biomeColor ?? new Color(0.24f, 0.56f, 0.52f, 0.92f)
            });
        }

        private void Update()
        {
            if (player == null || zoneMaps.Count == 0 || (world != null && world.IsTransitioning)) return;
            int idx = Mathf.Clamp(CurrentZoneIndex, 0, zoneMaps.Count - 1);
            RevealAround(zoneMaps[idx], player.transform.position);
        }

        private void RevealAround(ZoneMapData zone, Vector2 pos)
        {
            bool changed = false;
            float r2 = revealRadius * revealRadius;
            for (int r = 0; r < zone.rows; r++)
            {
                float cy = zone.worldBounds.yMin + (r + 0.5f) * cellSize;
                for (int c = 0; c < zone.cols; c++)
                {
                    int i = r * zone.cols + c;
                    if (zone.discovered[i]) continue;
                    float cx = zone.worldBounds.xMin + (c + 0.5f) * cellSize;
                    float dx = cx - pos.x;
                    float dy = cy - pos.y;
                    if (dx * dx + dy * dy <= r2)
                    {
                        if (requireBenchToCommit)
                        {
                            if (!zone.pending[i]) { zone.pending[i] = true; }
                        }
                        else
                        {
                            zone.discovered[i] = true;
                            changed = true;
                        }
                    }
                }
            }
            if (changed)
            {
                IsDirty = true;
                MapUpdated?.Invoke();
            }
        }

        public void CommitPendingAndSave()
        {
            bool changed = false;
            foreach (var z in zoneMaps)
            {
                for (int i = 0; i < z.discovered.Length; i++)
                {
                    if (z.pending[i] && !z.discovered[i])
                    {
                        z.discovered[i] = true;
                        z.pending[i] = false;
                        changed = true;
                    }
                }
            }
            if (changed)
            {
                IsDirty = true;
                MapUpdated?.Invoke();
            }
            SaveProgress();
        }

        public void ResetMap()
        {
            foreach (var z in zoneMaps)
            {
                Array.Clear(z.discovered, 0, z.discovered.Length);
                Array.Clear(z.pending, 0, z.pending.Length);
            }
            IsDirty = true;
            MapUpdated?.Invoke();
        }

        public void SaveProgress()
        {
            try
            {
                var payload = new SavePayload { lastZoneIndex = CurrentZoneIndex };
                foreach (var z in zoneMaps)
                {
                    var entry = new ZoneSaveEntry { name = z.zoneName };
                    for (int i = 0; i < z.discovered.Length; i++)
                        if (z.discovered[i]) entry.discoveredIndices.Add(i);
                    payload.zones.Add(entry);
                }
                File.WriteAllText(SavePath, JsonUtility.ToJson(payload));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("CavernMapSystem save failed: " + ex.Message);
            }
        }
    }
}
