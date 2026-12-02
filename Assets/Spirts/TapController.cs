using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TapController : MonoBehaviour
{
    public Image[] tabImages;
    public GameObject[] pages;

    [Header("翻頁動畫")]
    [Tooltip("放在 Pages 外面的翻頁 UI Image。")]
    [SerializeField] private Image pageFlipImage = null;
    [Tooltip("依播放順序放入切好的圖片，例如第 0 到第 5 格。")]
    [SerializeField] private Sprite[] pageFlipFrames = new Sprite[6];
    [SerializeField, Min(0.01f)] private float secondsPerFrame = 0.07f;

    private int currentTab = -1;
    private int pendingTab = -1;
    private bool isTurning;
    private Coroutine flipRoutine;

    private void Start()
    {
        HideFlipImage();
        ApplyTab(0);
    }

    // 保留按鈕原本呼叫的名稱和頁碼。
    public void ActivateTab(int tabNo)
    {
        if (!IsValidTab(tabNo) || isTurning || currentTab == tabNo)
        {
            return;
        }

        // 尚未接動畫的場景仍可正常切頁；首次顯示也不播放。
        if (currentTab < 0 || !isActiveAndEnabled || !HasFlipAnimation())
        {
            ApplyTab(tabNo);
            return;
        }

        pendingTab = tabNo;
        isTurning = true;
        flipRoutine = StartCoroutine(FlipToTab(tabNo));
    }

    private IEnumerator FlipToTab(int tabNo)
    {
        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] != null) pages[i].SetActive(false);
        }

        pageFlipImage.sprite = pageFlipFrames[0];
        pageFlipImage.raycastTarget = false;
        pageFlipImage.enabled = true;
        pageFlipImage.gameObject.SetActive(true);

        for (int i = 0; i < pageFlipFrames.Length; i++)
        {
            pageFlipImage.sprite = pageFlipFrames[i];
            // 背包開啟時遊戲會暫停，動畫仍須繼續。
            yield return new WaitForSecondsRealtime(Mathf.Max(0.01f, secondsPerFrame));
        }

        HideFlipImage();
        ApplyTab(tabNo);
        pendingTab = -1;
        isTurning = false;
        flipRoutine = null;
    }

    private void OnDisable()
    {
        if (flipRoutine != null)
        {
            StopCoroutine(flipRoutine);
            flipRoutine = null;
        }

        HideFlipImage();

        // 翻頁途中關閉背包時完成切換，重開不會停在空白頁。
        int targetTab = pendingTab;
        pendingTab = -1;
        isTurning = false;
        if (IsValidTab(targetTab)) ApplyTab(targetTab);
    }

    private bool IsValidTab(int tabNo)
    {
        return pages != null && tabNo >= 0 && tabNo < pages.Length
            && pages[tabNo] != null;
    }

    private bool HasFlipAnimation()
    {
        if (pageFlipImage == null || pageFlipFrames == null || pageFlipFrames.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < pageFlipFrames.Length; i++)
        {
            if (pageFlipFrames[i] == null) return false;
        }

        return true;
    }

    private void HideFlipImage()
    {
        if (pageFlipImage != null) pageFlipImage.enabled = false;
    }

    private void ApplyTab(int tabNo)
    {
        if (!IsValidTab(tabNo)) return;

        for (int i = 0; i < pages.Length; i++)
        {
            if (pages[i] != null) pages[i].SetActive(i == tabNo);
        }

        if (tabImages != null)
        {
            for (int i = 0; i < tabImages.Length; i++)
            {
                if (tabImages[i] != null)
                    tabImages[i].color = i == tabNo ? Color.white : Color.grey;
            }
        }

        currentTab = tabNo;
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.ShowPageByIndex(tabNo);
    }
}
