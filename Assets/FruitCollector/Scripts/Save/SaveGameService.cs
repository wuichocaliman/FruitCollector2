using System;
using System.IO;
using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;

public enum SaveFormat 
{
   JSON, XML 
}

[System.Serializable]
public class FruitSaveData
{
    public string fruitId;
    public Vector3 position;
}

[System.Serializable]
public class ChestSaveData
{
    public string chestId;

    [XmlArray("Slots")]
    [XmlArrayItem("InventorySlot")]
    [SerializeField]
    public List<InventorySlot> slots = new List<InventorySlot>();
}

[System.Serializable]
public class GameData
{
    public Vector3 playerPosition;
    public float totalPlayTime;
    public string lastSaveDate;

    public List<InventorySlot> playerInventory = new List<InventorySlot>();
    public List<ChestSaveData> chestInventories = new List<ChestSaveData>();
    public List<FruitSaveData> fruitsInScene = new List<FruitSaveData>();
}

public sealed class SaveGameService : MonoBehaviour
{
    [Header("Ajustes de Guardado")]
    public SaveFormat currentFormat = SaveFormat.JSON;

    [Header("Referencias")]
    [SerializeField] private FruitData[] availableFruits;

    private string saveFilePath;
    private string backupFilePath;

    private float sessionStartTime;
    private float previouslySavedPlayTime = 0f;

    private void Awake()
    {
        UpdateFilePaths();
        sessionStartTime = Time.time;
    }

    private void Start()
    {
        LoadGame();
    }

    private void UpdateFilePaths()
    {
        string extension = currentFormat == SaveFormat.JSON ? ".json" : ".xml";
        saveFilePath = Path.Combine(Application.persistentDataPath, "savegame" + extension);
        backupFilePath = Path.Combine(Application.persistentDataPath, "savegame_backup" + extension);
    }

    public void SaveGame()
    {
        UpdateFilePaths();
        Debug.Log($"Guardando partida en formato {currentFormat}...");
        GameData data = new GameData();

        PlayerInventory player = FindObjectOfType<PlayerInventory>(true);
        if (player != null)
        {
            data.playerPosition = player.transform.position;
            foreach (var slot in player.Slots)
            {
                data.playerInventory.Add(new InventorySlot(slot.fruitId, slot.amount));
            }
        }

        Chest[] chests = FindObjectsOfType<Chest>(true);
        foreach (Chest chest in chests)
        {
            List<InventorySlot> clonedSlots = new List<InventorySlot>();
            foreach (var slot in chest.Slots)
            {
                clonedSlots.Add(new InventorySlot(slot.fruitId, slot.amount));
            }

            data.chestInventories.Add(new ChestSaveData { chestId = chest.ChestId, slots = clonedSlots });
        }

        MonoBehaviour[] allObjects = FindObjectsOfType<MonoBehaviour>(true);
        foreach (MonoBehaviour obj in allObjects)
        {
            if (obj is IPickable pickable)
            {
                data.fruitsInScene.Add(new FruitSaveData { fruitId = pickable.Id, position = obj.transform.position });
            }
        }

        data.totalPlayTime = previouslySavedPlayTime + (Time.time - sessionStartTime);
        data.lastSaveDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        try
        {
            if (File.Exists(saveFilePath)) File.Copy(saveFilePath, backupFilePath, true);

            if (currentFormat == SaveFormat.JSON)
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(saveFilePath, json);
            }
            else if (currentFormat == SaveFormat.XML)
            {
                XmlSerializer serializer = new XmlSerializer(typeof(GameData));
                using (StreamWriter writer = new StreamWriter(saveFilePath))
                {
                    serializer.Serialize(writer, data);
                }
            }
            Debug.Log($"C guardada correctamente en {currentFormat}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error al guardar la partida: {e.Message}");
        }
    }

    public void LoadGame()
    {
        UpdateFilePaths();
        PlayerInventory player = FindObjectOfType<PlayerInventory>(true);

        if (!File.Exists(saveFilePath))
        {
            Debug.Log($"No hay partida guardada en {currentFormat}. Iniciando juego nuevo");
            if (player != null) player.transform.position = new Vector3(0, -2, 0);
            return;
        }

        try
        {
            Debug.Log($"Cargando partida desde {currentFormat}");
            GameData data = null;

            if (currentFormat == SaveFormat.JSON)
            {
                string json = File.ReadAllText(saveFilePath);
                data = JsonUtility.FromJson<GameData>(json);
            }
            else if (currentFormat == SaveFormat.XML)
            {
                XmlSerializer serializer = new XmlSerializer(typeof(GameData));
                using (StreamReader reader = new StreamReader(saveFilePath))
                {
                    data = (GameData)serializer.Deserialize(reader);
                }
            }

            if (data == null)
            {
                return;
            }
            if (player != null)
            {
                player.transform.position = data.playerPosition;
                player.Slots.Clear();
                player.Slots.AddRange(data.playerInventory);
            }

            Chest[] chests = FindObjectsOfType<Chest>(true);
            foreach (Chest chest in chests)
            {
                foreach (ChestSaveData chestData in data.chestInventories)
                {
                    if (chest.ChestId == chestData.chestId)
                    {
                        chest.Slots.Clear();
                        if (chestData.slots != null)
                        {
                            chest.Slots.AddRange(chestData.slots);
                        }
                        break;
                    }
                }
            }

            previouslySavedPlayTime = data.totalPlayTime;
            int totalHours = Mathf.FloorToInt(data.totalPlayTime / 3600);
            int totalMinutes = Mathf.FloorToInt((data.totalPlayTime % 3600) / 60);
            Debug.Log($"Tiempo total de juego: {totalHours} horas y {totalMinutes} minutos");

            if (DateTime.TryParse(data.lastSaveDate, out DateTime lastDate))
            {
                TimeSpan timeSinceLast = DateTime.Now - lastDate;
                Debug.Log($"Hace {timeSinceLast.Days} días, {timeSinceLast.Hours} horas y {timeSinceLast.Minutes} minutos desde tu última sesión de juego");
            }

            FruitFactory factory = FindObjectOfType<FruitFactory>();
            MonoBehaviour[] allObjects = FindObjectsOfType<MonoBehaviour>();
            foreach (MonoBehaviour obj in allObjects)
            {
                if (obj is IPickable) Destroy(obj.gameObject);
            }

            if (factory != null && availableFruits != null)
            {
                foreach (FruitSaveData savedFruit in data.fruitsInScene)
                {
                    FruitData fruitDataToSpawn = null;
                    foreach (FruitData fData in availableFruits)
                    {
                        if (fData.Id == savedFruit.fruitId)
                        {
                            fruitDataToSpawn = fData;
                            break;
                        }
                    }

                    if (fruitDataToSpawn != null)
                    {
                        factory.Create(fruitDataToSpawn, savedFruit.position, Quaternion.identity);
                    }
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error al cargar la partida: {e.Message}");
        }
    }
}