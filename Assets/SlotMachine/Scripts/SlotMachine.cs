using System.Collections;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame
{
    /// <summary>Runs the game loop: take the bet, pick the result, animate, pay.</summary>
    public class SlotMachine : MonoBehaviour
    {
        [Header("Rules")]
        [SerializeField] private int startingBalance = 500;
        [SerializeField] private int[] bets = { 10, 50, 100 };
        [Tooltip("Order: Seven, Cherry, Bell, BAR")]
        [SerializeField] private int[] multipliers = { 150, 5, 10, 25 };

        [Header("Art (same order as the multipliers)")]
        [SerializeField] private Sprite[] symbolSprites;
        [SerializeField] private Sprite leverUp;
        [SerializeField] private Sprite leverDown;

        [Header("Scene references")]
        [SerializeField] private Reel[] reels;
        [SerializeField] private Image lever;
        [SerializeField] private Button leverButton, lowerBetButton, raiseBetButton;
        [SerializeField] private Button paytableButton, closePaytableButton, yesButton, noButton;
        [SerializeField] private GameObject paytablePopup, refillPopup;
        [SerializeField] private Text balanceText, betText, winText, messageText, paytableText;

        private readonly RandomNumberGenerator rng = RandomNumberGenerator.Create();
        private int balance, betIndex;
        private bool spinning;

        private void Start()
        {
            balance = startingBalance;

            foreach (Reel reel in reels)
                reel.Initialise(symbolSprites, SlotMath.RandomIndex(rng, SlotMath.Strip.Length));

            leverButton.onClick.AddListener(TrySpin);
            lowerBetButton.onClick.AddListener(() => ChangeBet(-1));
            raiseBetButton.onClick.AddListener(() => ChangeBet(1));
            paytableButton.onClick.AddListener(() => paytablePopup.SetActive(true));
            closePaytableButton.onClick.AddListener(() => paytablePopup.SetActive(false));
            yesButton.onClick.AddListener(Refill);
            noButton.onClick.AddListener(() => refillPopup.SetActive(false));

            // Built from the live values, so the screen always matches the rules.
            paytableText.text =
                "Three of a kind on the middle row\n\n" +
                $"Seven  x{multipliers[SlotMath.Seven]}\nBAR  x{multipliers[SlotMath.Bar]}\n" +
                $"Bell  x{multipliers[SlotMath.Bell]}\nCherry  x{multipliers[SlotMath.Cherry]}";

            winText.text = "WIN\n0G";
            messageText.text = "Pull the lever to spin";
            Refresh();
        }

        private void OnDestroy() => rng.Dispose();

        private void TrySpin()
        {
            if (spinning) return;

            if (balance < bets[betIndex])
            {
                if (balance < bets[0]) refillPopup.SetActive(true);
                else messageText.text = "Lower your bet to continue";
                return;
            }

            StartCoroutine(Spin());
        }

        private IEnumerator Spin()
        {
            spinning = true;
            int bet = bets[betIndex];
            balance -= bet;
            winText.text = "WIN\n0G";
            messageText.text = "Spinning...";
            Refresh();

            // Decide the whole result first; the animation cannot change it.
            var stops = new int[reels.Length];
            var symbols = new int[reels.Length];
            for (int i = 0; i < reels.Length; i++)
            {
                stops[i] = SlotMath.RandomIndex(rng, SlotMath.Strip.Length);
                symbols[i] = SlotMath.Strip[stops[i]];
            }

            lever.sprite = leverDown;

            // Start all reels together and stop them from left to right.
            var running = new Coroutine[reels.Length];
            for (int i = 0; i < reels.Length; i++)
                running[i] = StartCoroutine(reels[i].SpinTo(stops[i], 3 + i, 1.4f + 0.45f * i));

            yield return new WaitForSeconds(0.3f);
            lever.sprite = leverUp;

            foreach (Coroutine reelRoutine in running)
                yield return reelRoutine;

            int win = SlotMath.Payout(symbols, multipliers, bet);
            balance += win;
            winText.text = $"WIN\n{win}G";
            messageText.text = win > 0 ? "You win!" : "No match. Try again.";

            spinning = false;
            Refresh();

            if (win > 0) StartCoroutine(Flash(winText));
            if (balance < bets[0]) refillPopup.SetActive(true);
        }

        private IEnumerator Flash(Text target)
        {
            for (int i = 0; i < 8 && !spinning; i++)
            {
                target.color = i % 2 == 0 ? Color.yellow : Color.white;
                yield return new WaitForSeconds(0.15f);
            }
            target.color = Color.white;
        }

        private void ChangeBet(int direction)
        {
            betIndex = Mathf.Clamp(betIndex + direction, 0, bets.Length - 1);
            Refresh();
        }

        private void Refill()
        {
            balance = startingBalance;
            refillPopup.SetActive(false);
            messageText.text = "Balance refilled";
            Refresh();
        }

        private void Refresh()
        {
            balanceText.text = $"BALANCE\n{balance}G";
            betText.text = $"BET\n{bets[betIndex]}G";
            leverButton.interactable = !spinning;
            lowerBetButton.interactable = !spinning && betIndex > 0;
            raiseBetButton.interactable = !spinning && betIndex < bets.Length - 1;
        }
    }
}
