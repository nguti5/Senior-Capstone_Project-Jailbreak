using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class InventoryUIManager : MonoBehaviour
{
    [Header("Inventory UI")]
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private Transform inventoryItemContainer;
    [SerializeField] private GameObject inventorySlotPrefab;

    private LegacyCatalogManager catalogManager => LegacyCatalogManager.Instance;

    private void Awake()
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(false);
    }

    private void Start()
    {
        if (inventoryPanel == null)
        {
            Debug.LogError("Inventory Panel has not been assigned!");
            return;
        }

        inventoryPanel.SetActive(false);
        Debug.Log("Inventory UI initialized!");
    }

    private void Update()
    {
        if (inventoryPanel == null || Keyboard.current == null) return;
        if (!Keyboard.current.iKey.wasPressedThisFrame) return;

        var playerController = FindAnyObjectByType<PlayerController>();
        var playerInteractor = FindAnyObjectByType<PlayerInteractor>();
        if (playerController == null) return;   // no player in this scene (menus), so ignore I

        bool isOpen = inventoryPanel.activeSelf;
        inventoryPanel.SetActive(!isOpen);

        if (!isOpen) RefreshInventoryUI();
        if (playerController) playerController.enabled = isOpen;
        if (playerInteractor) playerInteractor.enabled = isOpen;
        Cursor.lockState = isOpen ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !isOpen;

        Debug.Log(isOpen ? "Inventory closed!" : "Inventory opened!");
    }

    private void RefreshInventoryUI()
    {
        if (catalogManager == null ||
            inventoryItemContainer == null ||
            inventorySlotPrefab == null)
        {
            Debug.LogError("Inventory UI references are missing!");
            return;
        }

        if (!catalogManager.IsInventoryLoaded)
        {
            Debug.LogWarning("PlayFab inventory is still loading.");
            return;
        }

        foreach (Transform child in inventoryItemContainer)
            Destroy(child.gameObject);

        List<string> ownedItems = catalogManager.GetOwnedItemIds();

        foreach (string itemId in ownedItems)
        {
            GameObject slotObject = Instantiate(
                inventorySlotPrefab,
                inventoryItemContainer
            );

            InventorySlotUI slotUI =
                slotObject.GetComponent<InventorySlotUI>();

            if (slotUI != null)
                slotUI.SetItem(itemId);
        }

        Debug.Log("Inventory UI refreshed: " + ownedItems.Count + " items.");
    }
}