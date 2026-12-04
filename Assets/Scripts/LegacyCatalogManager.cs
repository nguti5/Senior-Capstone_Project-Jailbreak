
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using System.Collections.Generic;
using Unity.Collections.Tests.CoreCLR.TestJobs;
using System.Runtime.CompilerServices;

public class LegacyCatalogManager : MonoBehaviour
{
    public static LegacyCatalogManager Instance { get; private set; }

    private const string TitleId = "1A3333";
    private const string CustomPlayerId = "UnityPlayerId_Test9";
    private const string CatalogVersion = "TutorialCatalog";
    private string sessionTicket;

    private List<InventoryItem> ownedItems = new List<InventoryItem>();

    public bool HasItem(string itemId)
    {
        string slot = SaveManager.CurrentSlot.ToString();
        foreach (InventoryItem item in ownedItems)
        {
            if (item.ItemId == itemId && item.CustomData != null && item.CustomData.slot == slot)
                return true;
        }
        return false;
    }

    public List<string> GetOwnedItemIds()
    {
        var ids = new List<string>();
        string slot = SaveManager.CurrentSlot.ToString();
        foreach (InventoryItem item in ownedItems)
        {
            if (item.CustomData != null && item.CustomData.slot == slot)
                ids.Add(item.ItemId);
        }
        return ids;
    }

    public bool IsInventoryLoaded { get; private set; } = false;
    [Serializable]
    private class LoginRequest
    {
        public string TitleId;
        public string CustomId;
        public bool CreateAccount;
    }

    [Serializable]
    private class LoginResponse
    {
        public LoginResult data;
    }

    [Serializable]
    private class LoginResult
    {
        public string SessionTicket;
    }

    [Serializable]
    private class CatalogRequest
    {
        public string CatalogVersion;
    }

    [Serializable]
    private class CatalogResponse
    {
        public CatalogResult data;
    }

    [Serializable]
    private class CatalogResult
    {
        public CatalogItem[] Catalog;
    }

    [Serializable]
    private class CatalogItem
    {
        public string ItemId;
        public string DisplayName;
    }
    [Serializable]
    private class InventoryResponse
    {
        public InventoryResult data;
    }

    [Serializable]
    private class InventoryResult
    {
        public InventoryItem[] Inventory;
    }

    [Serializable]
    private class InventoryItem
    {
        public string ItemId;
        public string ItemInstanceId;
        public int RemainingUses;
        public ItemCustomData CustomData;
    }

    [Serializable] private class ItemCustomData { public string slot; }
    [Serializable] private class SlotArgs { public int slot; public string itemId; public string[] itemIds; } 
    [Serializable]
    private class CloudScriptRequest
    {
        public string FunctionName;
        public bool GeneratePlayStreamEvent;
        public SlotArgs FunctionParameter;
    }

    [Serializable]
    private class CloudScriptResponse
    {
        public CloudScriptResult data;
    }

    [Serializable]
    private class CloudScriptResult
    {
        public bool FunctionResultTooLarge;
        public string Error;
        public TutorialKeyClaimResult FunctionResult;
    }

    [Serializable]
    private class TutorialKeyClaimResult
    {
        public bool success;
        public bool alreadyClaimed;
        public string message;
    }

    public void ClaimItem(string itemId, Action<bool> onComplete)
    {
        if (string.IsNullOrEmpty(sessionTicket))
        {
            Debug.LogWarning("PlayFab login is not ready yet.");
            onComplete?.Invoke(false);
            return;
        }

        StartCoroutine(ClaimItemRequest(itemId, onComplete));
    }

    private IEnumerator ClaimItemRequest(string itemId, Action<bool> onComplete)
    {
        string url = $"https://{TitleId}.playfabapi.com/Client/ExecuteCloudScript";

        var body = new CloudScriptRequest
        {
            FunctionName = "claimItem",
            GeneratePlayStreamEvent = false,
            FunctionParameter = new SlotArgs { slot = SaveManager.CurrentSlot, itemId = itemId }
        };

        using (UnityWebRequest request = CreatePostRequest(url, JsonUtility.ToJson(body)))
        {
            request.SetRequestHeader("X-Authorization", sessionTicket);
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Claim request failed: " + request.downloadHandler.text);
                onComplete?.Invoke(false);
                yield break;
            }

            Debug.Log("Claim response: " + request.downloadHandler.text);

            CloudScriptResponse response =
                JsonUtility.FromJson<CloudScriptResponse>(request.downloadHandler.text);

            if (response?.data?.FunctionResult != null && response.data.FunctionResult.success)
            {
                yield return StartCoroutine(LoadInventory(sessionTicket));

                if (HasItem(itemId))
                {
                    onComplete?.Invoke(true);
                }
                else
                {
                    Debug.LogError("Claim reported success, but " + itemId + " isn't in this slot's inventory.");
                    onComplete?.Invoke(false);
                }
            }
            else
            {
                Debug.LogError("PlayFab did not confirm the claim of " + itemId);
                onComplete?.Invoke(false);
            }
        }
    }

    public void RevokeItems(string[] itemIds, Action<bool> onComplete)
    {
        if (string.IsNullOrEmpty(sessionTicket)) { onComplete?.Invoke(false); return; }
        StartCoroutine(RevokeItemsRequest(itemIds, onComplete));
    }

    private IEnumerator RevokeItemsRequest(string[] itemIds, Action<bool> onComplete)
    {
        string url = $"https://{TitleId}.playfabapi.com/Client/ExecuteCloudScript";

        var body = new CloudScriptRequest
        {
            FunctionName = "revokeItems",
            GeneratePlayStreamEvent = false,
            FunctionParameter = new SlotArgs { slot = SaveManager.CurrentSlot, itemIds = itemIds }
        };

        using (UnityWebRequest request = CreatePostRequest(url, JsonUtility.ToJson(body)))
        {
            request.SetRequestHeader("X-Authorization", sessionTicket);
            yield return request.SendWebRequest();

            bool ok = request.result == UnityWebRequest.Result.Success;
            if (!ok) Debug.LogError("Revoke items failed: " + request.downloadHandler.text);
            else yield return StartCoroutine(LoadInventory(sessionTicket));   // refresh the local copy

            onComplete?.Invoke(ok);
        }
    }

    private void Awake()                                                // NEW
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private IEnumerator Start()
    {
        if (Instance != this) yield break;
        
        var login = new LoginRequest
        {
            TitleId = TitleId,
            CustomId = CustomPlayerId,
            CreateAccount = true
        };

        string loginUrl =
            $"https://{TitleId}.playfabapi.com/Client/LoginWithCustomID";

        using (UnityWebRequest request =
            CreatePostRequest(loginUrl, JsonUtility.ToJson(login)))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                SignalLostPopup.Show();
                Debug.LogError(
                    "Legacy login failed: " +
                    request.downloadHandler.text
                );
                yield break;
            }

            LoginResponse response =
                JsonUtility.FromJson<LoginResponse>(
                    request.downloadHandler.text
                );

            sessionTicket = response?.data?.SessionTicket;

            if (string.IsNullOrEmpty(sessionTicket))
            {
                SignalLostPopup.Show();
                Debug.LogError("Legacy login returned no session ticket.");
                yield break;
            }

            Debug.Log("Legacy PlayFab login successful!");

            yield return StartCoroutine(LoadSlots(sessionTicket));
            yield return StartCoroutine(LoadCatalog(sessionTicket));
            yield return StartCoroutine(LoadInventory(sessionTicket));
            yield return StartCoroutine(TestCloudScript(sessionTicket));
        }
    }

    private IEnumerator LoadCatalog(string sessionTicket)
    {
        string url =
            $"https://{TitleId}.playfabapi.com/Client/GetCatalogItems";

        var body = new CatalogRequest
        {
            CatalogVersion = CatalogVersion
        };

        using (UnityWebRequest request =
            CreatePostRequest(url, JsonUtility.ToJson(body)))
        {
            request.SetRequestHeader("X-Authorization", sessionTicket);

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                SignalLostPopup.Show();
                Debug.LogError(
                    "Catalog request failed: " +
                    request.downloadHandler.text
                );
                yield break;
            }

            CatalogResponse response =
                JsonUtility.FromJson<CatalogResponse>(
                    request.downloadHandler.text
                );

            CatalogItem[] items = response?.data?.Catalog;

            if (items == null)
            {
                Debug.LogError("Catalog response contained no item list.");
                yield break;
            }

            Debug.Log($"TutorialCatalog loaded: {items.Length} items.");

            foreach (CatalogItem item in items)
            {
                Debug.Log($"{item.ItemId} - {item.DisplayName}");
            }
        }
    }

    private IEnumerator LoadInventory(string sessionTicket)
    {
        IsInventoryLoaded = false;
        string url =
            $"https://{TitleId}.playfabapi.com/Client/GetUserInventory";

        using (UnityWebRequest request =
            CreatePostRequest(url, "{}"))
        {
            request.SetRequestHeader("X-Authorization", sessionTicket);

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                SignalLostPopup.Show();
                Debug.LogError(
                    "Inventory request failed: " +
                    request.downloadHandler.text
                );
                yield break;
            }

            InventoryResponse response =
                JsonUtility.FromJson<InventoryResponse>(
                    request.downloadHandler.text
                );
            ownedItems.Clear();

            InventoryItem[] items = response?.data?.Inventory;

            if (items == null)
            {
                Debug.LogError("Inventory response contained no item list.");
                yield break;
            }

            Debug.Log($"Player inventory loaded: {items.Length} items.");

            foreach (InventoryItem item in items)
            {
                ownedItems.Add(item);

                string slotTag = (item.CustomData != null && !string.IsNullOrEmpty(item.CustomData.slot))
                    ? item.CustomData.slot : "none";

                Debug.Log(
                    $"Owned item: {item.ItemId} | " +
                    $"Instance: {item.ItemInstanceId} | " +
                    $"Slot: {slotTag} | " +
                    $"Remaining uses: {item.RemainingUses}"
                );
            }
            IsInventoryLoaded = true;
            Debug.Log("PlayFab inventory is ready!");
        }
    }

    private IEnumerator TestCloudScript(string sessionTicket)
    {
        string url =
            $"https://{TitleId}.playfabapi.com/Client/ExecuteCloudScript";

        var body = new CloudScriptRequest
        {
            FunctionName = "testTutorialInventory",
            GeneratePlayStreamEvent = false
        };

        using (UnityWebRequest request =
            CreatePostRequest(url, JsonUtility.ToJson(body)))
        {
            request.SetRequestHeader("X-Authorization", sessionTicket);

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "CloudScript request failed: " +
                    request.downloadHandler.text
                );
                yield break;
            }

            Debug.Log(
                "CloudScript response: " +
                request.downloadHandler.text
            );
        }
    }

    private UnityWebRequest CreatePostRequest(string url, string json)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(json);

        var request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(bytes);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        return request;
    }

    // ------------- save slot code -------------
    [Serializable] private class UserDataRequest { public string[] Keys; }
    [Serializable] private class RemoveKeysRequest { public string[] KeysToRemove; }
    [Serializable] private class UserDataRecord { public string Value; }
    [Serializable] private class UserDataMap
    {
        public UserDataRecord Slot0;
        public UserDataRecord Slot1;
        public UserDataRecord Slot2;
    }
    [Serializable] private class UserDataResult { public UserDataMap Data; }
    [Serializable] private class UserDataResponse { public UserDataResult data; }

    private IEnumerator LoadSlots(string sessionTicket)
    {
        string url = $"https://{TitleId}.playfabapi.com/Client/GetUserData";
        var body = new UserDataRequest { Keys = new[] { "Slot0", "Slot1", "Slot2" } };

        using (UnityWebRequest request = CreatePostRequest(url, JsonUtility.ToJson(body)))
        {
            request.SetRequestHeader("X-Authorization", sessionTicket);
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Load slots failed: " + request.downloadHandler.text);
                yield break;
            }

            UserDataResponse response =
                JsonUtility.FromJson<UserDataResponse>(request.downloadHandler.text);
            UserDataMap map = response?.data?.Data;

            SaveManager.Slots[0] = ParseSlot(map?.Slot0);
            SaveManager.Slots[1] = ParseSlot(map?.Slot1);
            SaveManager.Slots[2] = ParseSlot(map?.Slot2);
            SaveManager.Loaded = true;
            Debug.Log("Save slots loaded.");
        }
    }

    private static SlotData ParseSlot(UserDataRecord record)
    {
        if (record == null || string.IsNullOrEmpty(record.Value)) return null;
        return JsonUtility.FromJson<SlotData>(record.Value);
    }

    public void SaveSlot(int slot, Action<bool> onComplete)
    {
        if (string.IsNullOrEmpty(sessionTicket)) { onComplete?.Invoke(false); return; }
        StartCoroutine(SaveSlotRequest(slot, onComplete));
    }

    private IEnumerator SaveSlotRequest(int slot, Action<bool> onComplete)
    {
        string url = $"https://{TitleId}.playfabapi.com/Client/UpdateUserData";

        // PlayFab stores each value as a string, so the slot's JSON is escaped and embedded as one
        string inner = JsonUtility.ToJson(SaveManager.Slots[slot]);
        string escaped = inner.Replace("\\", "\\\\").Replace("\"", "\\\"");
        string json = "{\"Data\":{\"Slot" + slot + "\":\"" + escaped + "\"}}";

        using (UnityWebRequest request = CreatePostRequest(url, json))
        {
            request.SetRequestHeader("X-Authorization", sessionTicket);
            yield return request.SendWebRequest();

            bool ok = request.result == UnityWebRequest.Result.Success;
            if (!ok) Debug.LogError("Save slot failed: " + request.downloadHandler.text);
            onComplete?.Invoke(ok);
        }
    }

    public void DeleteSlot(int slot, Action<bool> onComplete)
    {
        if (string.IsNullOrEmpty(sessionTicket)) { onComplete?.Invoke(false); return; }
        StartCoroutine(DeleteSlotRequest(slot, onComplete));
    }

    private IEnumerator DeleteSlotRequest(int slot, Action<bool> onComplete)
    {
        string csUrl = $"https://{TitleId}.playfabapi.com/Client/ExecuteCloudScript";
        var csBody = new CloudScriptRequest
        {
            FunctionName = "clearSlotInventory",
            GeneratePlayStreamEvent = false,
            FunctionParameter = new SlotArgs { slot = slot }
        };

        using (UnityWebRequest clear = CreatePostRequest(csUrl, JsonUtility.ToJson(csBody)))
        {
            clear.SetRequestHeader("X-Authorization", sessionTicket);
            yield return clear.SendWebRequest();

            if (clear.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Clear slot inventory failed: " + clear.downloadHandler.text);
                onComplete?.Invoke(false);
                yield break;   // stop, so we don't delete the slot but leave its items behind
            }
        }

        string url = $"https://{TitleId}.playfabapi.com/Client/UpdateUserData";
        var body = new RemoveKeysRequest { KeysToRemove = new[] { "Slot" + slot } };

        using (UnityWebRequest request = CreatePostRequest(url, JsonUtility.ToJson(body)))
        {
            request.SetRequestHeader("X-Authorization", sessionTicket);
            yield return request.SendWebRequest();

            bool ok = request.result == UnityWebRequest.Result.Success;
            if (ok) SaveManager.Slots[slot] = null;
            else Debug.LogError("Delete slot failed: " + request.downloadHandler.text);

            if (ok) yield return StartCoroutine(LoadInventory(sessionTicket));   // refresh the local copy
            onComplete?.Invoke(ok);
        }
    }
    // ------------- end of save slot code -------------

    public void ClaimTutorialKey(Action<bool> onComplete)
    {
        if (string.IsNullOrEmpty(sessionTicket))
        {
            Debug.LogWarning("PlayFab login is not ready yet.");
            onComplete?.Invoke(false);
            return;
        }

        StartCoroutine(ClaimTutorialKeyRequest(onComplete));
    }


    private IEnumerator ClaimTutorialKeyRequest(Action<bool> onComplete)
    {
        string url =
            $"https://{TitleId}.playfabapi.com/Client/ExecuteCloudScript";

        var body = new CloudScriptRequest
        {
            FunctionName = "claimTutorialKey",
            GeneratePlayStreamEvent = false,
            FunctionParameter = new SlotArgs { slot = SaveManager.CurrentSlot }
        };

        using (UnityWebRequest request =
            CreatePostRequest(url, JsonUtility.ToJson(body)))
        {
            request.SetRequestHeader("X-Authorization", sessionTicket);

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "Tutorial key claim request failed: " +
                    request.downloadHandler.text
                );

                onComplete?.Invoke(false);
                yield break;
            }


            Debug.Log(
                "Tutorial key claim response: " +
                request.downloadHandler.text
            );

            CloudScriptResponse response =
                JsonUtility.FromJson<CloudScriptResponse>(
                    request.downloadHandler.text
                );

            if (response?.data?.FunctionResult != null &&
                response.data.FunctionResult.success)
            {
                yield return StartCoroutine(LoadInventory(sessionTicket));

                if (HasItem("tutorial_key"))
                {
                    Debug.Log("PlayFab confirmed the player owns the tutorial key!");
                    onComplete?.Invoke(true);
                }
                else
                {
                    Debug.LogError("Claim reported success, but the key isn't in this slot's inventory.");
                    onComplete?.Invoke(false);
                }
            }
            else
            {
                Debug.LogError(
                    "PlayFab did not confirm the tutorial key claim."
                );

                onComplete?.Invoke(false);
            }

        }
    }


//Connor Additions========================================================================================================
    [Serializable] private class ConsumeRequest { public string ItemInstanceId; public int ConsumeCount; }

    public int GetItemCount(string itemId)
    {
        //how many of the item the save slot currently has. 
        int count = 0;
        string slot = SaveManager.CurrentSlot.ToString();
        foreach(InventoryItem item in ownedItems)
        {
            if(item.ItemId == itemId && item.CustomData != null && item.CustomData.slot == slot)
            {
                count += item.RemainingUses > 0 ? item.RemainingUses : 1;
            }
        }
        return count;
    }

    public void ConsumeItem(string itemId, Action<bool> onComplete)
    {
        //Find this slot's copy of the item.
        InventoryItem instance = null;
        string slot = SaveManager.CurrentSlot.ToString();
        foreach (InventoryItem item in ownedItems)
        {
            if(item.ItemId == itemId && item.CustomData != null && item.CustomData.slot == slot)
            {
                instance = item;
                break;
            }
        }

        if (instance == null)
        {
            Debug.LogWarning("ConsumeItem: no" + itemId + "in this slot's Inventory");
            onComplete?.Invoke(false);
            return;
        }

        StartCoroutine(ConsumeItemRequest(instance.ItemInstanceId, onComplete));
    }

    private IEnumerator ConsumeItemRequest(string instanceId, Action<bool> onComplete)
    {
        string url = $"https://{TitleId}.playfabapi.com/Client/ConsumeItem";
        var body = new ConsumeRequest {ItemInstanceId = instanceId, ConsumeCount = 1};

        using(UnityWebRequest request = CreatePostRequest(url, JsonUtility.ToJson(body)))
        {
            request.SetRequestHeader("X-Authorization", sessionTicket);
            yield return request.SendWebRequest();

            bool ok = request.result == UnityWebRequest.Result.Success;
            if (!ok) Debug.LogError("Consume item failed: " + request.downloadHandler.text);
            else yield return StartCoroutine(LoadInventory(sessionTicket));

            onComplete?.Invoke(ok);
        }
    }
}


