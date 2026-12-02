using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopManager : MonoBehaviour
{
    [Header("Player Gold")]
    public int startingGold = 100;
    private int currentGold;

    [Header("UI Text")]
    public TMP_Text goldText;
    public TMP_Text messageText;

    [Header("Item Prices")]
    public int brassKnucklesPrice = 100;
    public int boxingHelmetPrice = 75;
    public int steroidsPrice = 60;
    public int creatinePrice = 1;

    [Header("Buy Buttons")]
    public Button brassKnucklesBuyButton;
    public Button boxingHelmetBuyButton;
    public Button steroidsBuyButton;
    public Button creatineBuyButton;

    // Keeps track of items already purchased
    private HashSet<string> purchasedItems = new HashSet<string>();

    // Controls the message disappearing
    private Coroutine messageClearRoutine;

    void Start()
    {
        currentGold = startingGold;

        UpdateGoldText();
        UpdatePurchaseButtons();

        if (messageText != null)
        {
            messageText.text = "";
        }
    }

    // Reward for winning a round
    public void AddGold(int amount)
    {
        currentGold += amount;
        UpdateGoldText();
    }

    public void BuyItem(string itemID)
    {
        // Prevent invalid item IDs
        if (string.IsNullOrWhiteSpace(itemID))
        {
            ShowMessage("OBJET INTROUVABLE !");
            return;
        }

        // Stop the player from buying the same item twice
        if (purchasedItems.Contains(itemID))
        {
            ShowMessage("DÉJÀ ACHETÉ !");
            return;
        }

        // Find the price of the requested item
        int price = GetItemPrice(itemID);

        if (price < 0)
        {
            ShowMessage("OBJET INTROUVABLE !");
            return;
        }

        if (price == 0)
        {
            ShowMessage("PRIX INVALIDE !");
            return;
        }

        // Check if the player has enough gold
        if (currentGold < price)
        {
            ShowMessage("PAS ASSEZ D'ARGENT !");
            return;
        }

        // Complete the purchase
        currentGold -= price;
        purchasedItems.Add(itemID);

        // Give the player the item's power (stronger punch, helmet, etc.)
        if (PlayerPowerups.Instance != null)
        {
            PlayerPowerups.Instance.Give(itemID);
        }

        // Update the shop
        UpdateGoldText();
        UpdatePurchaseButtons();

        ShowMessage("ACHAT RÉUSSI !");
    }

    int GetItemPrice(string itemID)
    {
        switch (itemID)
        {
            case "brass_knuckles":
                return brassKnucklesPrice;

            case "boxing_helmet":
                return boxingHelmetPrice;

            case "steroids":
                return steroidsPrice;

            case "creatine":
                return creatinePrice;

            default:
                return -1;
        }
    }

    void UpdateGoldText()
    {
        if (goldText != null)
        {
            goldText.text = currentGold + " $";
        }
    }

    void UpdatePurchaseButtons()
    {
        SetButtonState(brassKnucklesBuyButton, "brass_knuckles");
        SetButtonState(boxingHelmetBuyButton, "boxing_helmet");
        SetButtonState(steroidsBuyButton, "steroids");
        SetButtonState(creatineBuyButton, "creatine");
    }

    void SetButtonState(Button button, string itemID)
    {
        if (button == null)
        {
            return;
        }

        bool alreadyOwned = purchasedItems.Contains(itemID);

        // Owned items cannot be purchased again
        button.interactable = !alreadyOwned;

        // Label comes from the real price so it can't get out of sync
        TMP_Text buttonLabel = button.GetComponentInChildren<TMP_Text>();
        if (buttonLabel != null)
        {
            buttonLabel.text = alreadyOwned ? "ACHETÉ"
                : itemID == "steroids" ? "SEULEMENT " + GetItemPrice(itemID) + " $ !"   // too good to be true, on purpose
                : "ACHETER (" + GetItemPrice(itemID) + " $)";
        }
    }

    void ShowMessage(string message)
    {
        Debug.Log(message);

        if (messageText == null)
        {
            return;
        }

        // Cancel the previous timer if a new message appears
        if (messageClearRoutine != null)
        {
            StopCoroutine(messageClearRoutine);
        }

        messageText.text = message;

        messageClearRoutine =
            StartCoroutine(ClearMessageAfterDelay());
    }

    IEnumerator ClearMessageAfterDelay()
    {
        // Wait 2.5 seconds before removing the message
        yield return new WaitForSecondsRealtime(2.5f);

        if (messageText != null)
        {
            messageText.text = "";
        }

        messageClearRoutine = null;
    }
}
