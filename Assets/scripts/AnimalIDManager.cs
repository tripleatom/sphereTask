using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Manages animal ID database with save/load functionality
/// Keeps the GUI code clean by separating data management
/// </summary>
[System.Serializable]
public class AnimalIDDatabase
{
    public List<string> animalIDs = new List<string>();
    public string lastUsedID = "";
    public DateTime lastModified;
}

public class AnimalIDManager : MonoBehaviour
{
    [Header("File Settings")]
    public string databaseFileName = "AnimalIDs.json";
    public string databaseFolderPath = "BehaviorData";

    [Header("Current State")]
    public string currentAnimalID = "";

    // Database
    private AnimalIDDatabase database;
    private string databaseFilePath;

    // Events
    public event Action<List<string>> OnDatabaseLoaded;
    public event Action<string> OnAnimalIDAdded;

    void Awake()
    {
        InitializeDatabase();
    }

    void InitializeDatabase()
    {
        // Ensure folder exists
        if (!Directory.Exists(databaseFolderPath))
        {
            Directory.CreateDirectory(databaseFolderPath);
            Debug.Log($"[AnimalIDManager] Created folder: {databaseFolderPath}");
        }

        databaseFilePath = Path.Combine(databaseFolderPath, databaseFileName);

        // Load or create database
        LoadDatabase();
    }

    // ----------------------------- LOAD/SAVE DATABASE -----------------------------

    public void LoadDatabase()
    {
        if (File.Exists(databaseFilePath))
        {
            try
            {
                string json = File.ReadAllText(databaseFilePath);
                database = JsonUtility.FromJson<AnimalIDDatabase>(json);

                if (database.animalIDs == null)
                {
                    database.animalIDs = new List<string>();
                }

                // Set current ID to last used
                if (!string.IsNullOrEmpty(database.lastUsedID))
                {
                    currentAnimalID = database.lastUsedID;
                }

                Debug.Log($"[AnimalIDManager] Loaded {database.animalIDs.Count} animal IDs from database");
                OnDatabaseLoaded?.Invoke(database.animalIDs);
            }
            catch (Exception e)
            {
                Debug.LogError($"[AnimalIDManager] Failed to load database: {e.Message}");
                CreateNewDatabase();
            }
        }
        else
        {
            CreateNewDatabase();
        }
    }

    void CreateNewDatabase()
    {
        database = new AnimalIDDatabase
        {
            animalIDs = new List<string>(),
            lastUsedID = "",
            lastModified = DateTime.Now
        };

        SaveDatabase();
        Debug.Log("[AnimalIDManager] Created new animal ID database");
    }

    public void SaveDatabase()
    {
        try
        {
            database.lastModified = DateTime.Now;
            string json = JsonUtility.ToJson(database, true); // true = pretty print
            File.WriteAllText(databaseFilePath, json);
            Debug.Log($"[AnimalIDManager] Database saved: {database.animalIDs.Count} IDs");
        }
        catch (Exception e)
        {
            Debug.LogError($"[AnimalIDManager] Failed to save database: {e.Message}");
        }
    }

    // ----------------------------- ADD/REMOVE IDs -----------------------------

    public bool AddAnimalID(string animalID)
    {
        // Validate input
        if (string.IsNullOrWhiteSpace(animalID))
        {
            Debug.LogWarning("[AnimalIDManager] Cannot add empty animal ID");
            return false;
        }

        // Trim whitespace
        animalID = animalID.Trim();

        // Check if already exists
        if (database.animalIDs.Contains(animalID))
        {
            Debug.LogWarning($"[AnimalIDManager] Animal ID '{animalID}' already exists");
            return false;
        }

        // Add to database
        database.animalIDs.Add(animalID);
        database.animalIDs.Sort(); // Keep alphabetically sorted
        database.lastUsedID = animalID;
        currentAnimalID = animalID;

        SaveDatabase();

        Debug.Log($"[AnimalIDManager] Added animal ID: {animalID}");
        OnAnimalIDAdded?.Invoke(animalID);

        return true;
    }

    public bool RemoveAnimalID(string animalID)
    {
        if (database.animalIDs.Contains(animalID))
        {
            database.animalIDs.Remove(animalID);
            SaveDatabase();
            Debug.Log($"[AnimalIDManager] Removed animal ID: {animalID}");
            return true;
        }

        Debug.LogWarning($"[AnimalIDManager] Animal ID '{animalID}' not found");
        return false;
    }

    public void SetCurrentAnimalID(string animalID)
    {
        currentAnimalID = animalID;
        database.lastUsedID = animalID;
        SaveDatabase();
        Debug.Log($"[AnimalIDManager] Current animal ID set to: {animalID}");
    }

    // ----------------------------- QUERY METHODS -----------------------------

    public List<string> GetAllAnimalIDs()
    {
        if (database == null || database.animalIDs == null)
        {
            Debug.LogWarning("[AnimalIDManager] Database not initialized, returning empty list");
            return new List<string>();
        }
        return new List<string>(database.animalIDs); // Return copy
    }

    public int GetAnimalIDCount()
    {
        if (database == null || database.animalIDs == null)
            return 0;
        return database.animalIDs.Count;
    }

    public bool HasAnimalID(string animalID)
    {
        if (database == null || database.animalIDs == null)
            return false;
        return database.animalIDs.Contains(animalID);
    }

    public string GetLastUsedID()
    {
        if (database == null)
            return "";
        return database.lastUsedID;
    }

    public List<string> SearchAnimalIDs(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
        {
            return GetAllAnimalIDs();
        }

        searchTerm = searchTerm.ToLower();
        return database.animalIDs
            .Where(id => id.ToLower().Contains(searchTerm))
            .ToList();
    }

    // ----------------------------- UTILITY -----------------------------

    public string GetDatabasePath()
    {
        return databaseFilePath;
    }

    public string GetDatabaseInfo()
    {
        return $"Database: {database.animalIDs.Count} IDs, Last modified: {database.lastModified:yyyy-MM-dd HH:mm:ss}";
    }

    public void ExportToCSV(string filePath)
    {
        try
        {
            using (StreamWriter writer = new StreamWriter(filePath))
            {
                writer.WriteLine("AnimalID,FirstUsed");
                foreach (string id in database.animalIDs)
                {
                    writer.WriteLine($"{id},{database.lastModified:yyyy-MM-dd}");
                }
            }
            Debug.Log($"[AnimalIDManager] Exported to CSV: {filePath}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[AnimalIDManager] Export failed: {e.Message}");
        }
    }
}