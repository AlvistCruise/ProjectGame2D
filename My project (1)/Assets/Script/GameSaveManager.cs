using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSaveManager : MonoBehaviour
{
    [Header("Shortcut Keys")]
    [SerializeField] private KeyCode saveKey = KeyCode.F5;
    [SerializeField] private KeyCode altSaveKey = KeyCode.K;
    [SerializeField] private KeyCode loadKey = KeyCode.F9;
    [SerializeField] private KeyCode altLoadKey = KeyCode.L;
    [SerializeField] private KeyCode resetKey = KeyCode.R;
    [SerializeField] private KeyCode altResetKey = KeyCode.F12;

    [Header("UI Feedback")]
    [SerializeField] private Font uiFont;
    [SerializeField] private bool showShortcutHint = true;
    [SerializeField] private float toastDuration = 2f;

    private PlayerControllerMain player;
    private readonly Dictionary<string, GameObject> collectablesById = new Dictionary<string, GameObject>();
    private readonly Dictionary<string, Enemy> enemiesById = new Dictionary<string, Enemy>();
    private readonly Dictionary<string, Sprite> itemIcons = new Dictionary<string, Sprite>();

    private string toastMessage = string.Empty;
    private float toastTimer = 0f;

    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "savegame.json");

    [Serializable]
    private struct CollectableSaveData
    {
        public string id;
        public bool isActive;
    }

    [Serializable]
    private struct EnemySaveData
    {
        public string id;
        public bool isAlive;
        public int health;
        public float posX;
        public float posY;
        public float posZ;
    }

    [Serializable]
    private class GameSaveData
    {
        public string sceneName;
        public float playerPosX;
        public float playerPosY;
        public float playerPosZ;
        public float playerFacingX;
        public int playerHealth;
        public int cherries;
        public int gems;
        public float fireCooldown;
        public InventorySlotData[] inventorySlots;
        public CollectableSaveData[] collectables;
        public EnemySaveData[] enemies;
    }

    private void Start()
    {
        CacheSceneObjects();
    }

    private void Update()
    {
        if (Input.GetKeyDown(saveKey) || Input.GetKeyDown(altSaveKey))
        {
            SaveGame();
        }
        else if (Input.GetKeyDown(loadKey) || Input.GetKeyDown(altLoadKey))
        {
            LoadGame();
        }
        else if (Input.GetKeyDown(resetKey) || Input.GetKeyDown(altResetKey))
        {
            ResetSaveAndGame();
        }

        if (toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            if (toastTimer <= 0f)
            {
                toastMessage = string.Empty;
            }
        }
    }

    private void CacheSceneObjects()
    {
        player = FindFirstObjectByType<PlayerControllerMain>();

        collectablesById.Clear();
        GameObject[] collectables = GameObject.FindGameObjectsWithTag("Collectable");
        foreach (GameObject obj in collectables)
        {
            string id = GetHierarchyPath(obj.transform);
            collectablesById[id] = obj;

            SpriteRenderer sr = obj.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null && sr.sprite != null)
            {
                if (obj.name.Contains("Cherry") && !itemIcons.ContainsKey("Cherry"))
                {
                    itemIcons["Cherry"] = sr.sprite;
                }
                else if (obj.name.Contains("Gem") && !itemIcons.ContainsKey("Gem"))
                {
                    itemIcons["Gem"] = sr.sprite;
                }
            }
        }

        enemiesById.Clear();
        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Enemy enemy in enemies)
        {
            string id = GetHierarchyPath(enemy.transform);
            enemiesById[id] = enemy;
        }
    }

    public void SaveGame()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerControllerMain>();
            if (player == null)
            {
                ShowToast("Save Failed: Player not found!");
                return;
            }
        }

        List<CollectableSaveData> collectableList = new List<CollectableSaveData>();
        foreach (KeyValuePair<string, GameObject> pair in collectablesById)
        {
            if (pair.Value == null) continue;
            collectableList.Add(new CollectableSaveData
            {
                id = pair.Key,
                isActive = pair.Value.activeSelf
            });
        }

        List<EnemySaveData> enemyList = new List<EnemySaveData>();
        foreach (KeyValuePair<string, Enemy> pair in enemiesById)
        {
            if (pair.Value == null) continue;
            Vector3 pos = pair.Value.transform.position;
            enemyList.Add(new EnemySaveData
            {
                id = pair.Key,
                isAlive = pair.Value.gameObject.activeSelf && !pair.Value.IsDead,
                health = pair.Value.Health,
                posX = pos.x,
                posY = pos.y,
                posZ = pos.z
            });
        }

        Vector3 playerPos = player.transform.position;
        GameSaveData data = new GameSaveData
        {
            sceneName = SceneManager.GetActiveScene().name,
            playerPosX = playerPos.x,
            playerPosY = playerPos.y,
            playerPosZ = playerPos.z,
            playerFacingX = player.transform.localScale.x,
            playerHealth = player.Health,
            cherries = player.Cherries,
            gems = player.Gems,
            fireCooldown = player.FireCooldown,
            inventorySlots = player.CurrentInventory != null ? player.CurrentInventory.ExportSlots() : Array.Empty<InventorySlotData>(),
            collectables = collectableList.ToArray(),
            enemies = enemyList.ToArray()
        };

        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SaveFilePath, json);
            ShowToast("Game Saved!");
            Debug.Log("[GameSaveManager] Saved to: " + SaveFilePath);
        }
        catch (Exception ex)
        {
            ShowToast("Save Failed!");
            Debug.LogError("[GameSaveManager] Failed to save game: " + ex.Message);
        }
    }

    public void LoadGame()
    {
        if (!File.Exists(SaveFilePath))
        {
            ShowToast("No Save File Found!");
            return;
        }

        if (player == null)
        {
            player = FindFirstObjectByType<PlayerControllerMain>();
            if (player == null)
            {
                ShowToast("Load Failed: Player not found!");
                return;
            }
        }

        try
        {
            string json = File.ReadAllText(SaveFilePath);
            GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
            if (data == null)
            {
                ShowToast("Save File Corrupted!");
                return;
            }

            Vector3 loadedPos = new Vector3(data.playerPosX, data.playerPosY, data.playerPosZ);
            player.ApplyLoadedState(
                loadedPos,
                data.playerFacingX,
                data.playerHealth,
                data.cherries,
                data.gems,
                data.fireCooldown
            );
            player.ResetControlState();

            if (player.CurrentInventory != null)
            {
                player.CurrentInventory.ImportSlots(data.inventorySlots, ResolveItemIcon);
            }

            if (data.collectables != null)
            {
                foreach (CollectableSaveData c in data.collectables)
                {
                    if (collectablesById.TryGetValue(c.id, out GameObject obj) && obj != null)
                    {
                        obj.SetActive(c.isActive);
                    }
                }
            }

            if (data.enemies != null)
            {
                foreach (EnemySaveData e in data.enemies)
                {
                    if (enemiesById.TryGetValue(e.id, out Enemy enemy) && enemy != null)
                    {
                        enemy.ApplySaveState(e.isAlive, e.health, new Vector3(e.posX, e.posY, e.posZ));
                    }
                }
            }

            ShowToast("Game Loaded!");
            Debug.Log("[GameSaveManager] Loaded from: " + SaveFilePath);
        }
        catch (Exception ex)
        {
            ShowToast("Load Failed!");
            Debug.LogError("[GameSaveManager] Failed to load game: " + ex.Message);
        }
    }

    public void ResetSaveAndGame()
    {
        try
        {
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("[GameSaveManager] Failed to delete save file: " + ex.Message);
        }

        Time.timeScale = 1f;
        if (MusicManager.Instance != null)
        {
            MusicManager.Instance.PlayBackgroundMusic(false);
        }

        ShowToast("Game Reset!");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private Sprite ResolveItemIcon(string itemName)
    {
        if (string.IsNullOrEmpty(itemName)) return null;
        return itemIcons.TryGetValue(itemName, out Sprite sprite) ? sprite : null;
    }

    private void ShowToast(string message)
    {
        toastMessage = message;
        toastTimer = toastDuration;
    }

    private static string GetHierarchyPath(Transform target)
    {
        string path = target.name + "#" + target.GetSiblingIndex();
        Transform current = target.parent;
        while (current != null)
        {
            path = current.name + "#" + current.GetSiblingIndex() + "/" + path;
            current = current.parent;
        }
        return path;
    }

    private void OnGUI()
    {
        float scale = Mathf.Max(0.5f, Screen.height / 1080f);
        float virtualWidth = Screen.width / scale;
        float virtualHeight = 1080f;

        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

        if (showShortcutHint)
        {
            GUIStyle hintStyle = new GUIStyle(GUI.skin.box)
            {
                font = uiFont,
                fontSize = 20,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(14, 14, 4, 4)
            };
            hintStyle.normal.textColor = Color.white;
            GUI.Box(new Rect(20, virtualHeight - 56, 860, 40), "Save: F5/K  |  Load: F9/L  |  Reset: R/F12  |  Cherry: Left Click", hintStyle);
        }

        if (!string.IsNullOrEmpty(toastMessage))
        {
            GUIStyle toastStyle = new GUIStyle(GUI.skin.box)
            {
                font = uiFont,
                fontSize = 32,
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(20, 20, 10, 10)
            };
            toastStyle.normal.textColor = Color.yellow;

            float toastWidth = 460f;
            float toastHeight = 68f;
            float toastX = (virtualWidth - toastWidth) * 0.5f;
            float toastY = (virtualHeight - toastHeight) * 0.5f;
            GUI.Box(new Rect(toastX, toastY, toastWidth, toastHeight), toastMessage, toastStyle);
        }

        GUI.matrix = previousMatrix;
    }
}
