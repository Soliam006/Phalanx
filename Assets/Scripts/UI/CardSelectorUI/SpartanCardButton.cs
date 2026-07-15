using System.Collections;
using SpartaDefense.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class SpartanCardButton : MonoBehaviour
{
    [SerializeField] private SpartanData slotPrefab;
    [SerializeField] private MoneyManager moneyManager;
    [SerializeField] private Image icon;
    [SerializeField] private Image cooldownFill;
    [SerializeField] private TMP_Text costText;

    private Button _button;
    private bool _isCoolingDown;
    private Coroutine _cooldownCoroutine;

    private void Awake()
    {
        _button = GetComponent<Button>();
        icon.sprite = slotPrefab.Icono;
        costText.text = slotPrefab.Cost.ToString();
    }

    private void OnEnable()
    {
        _button.onClick.AddListener(HandleClick);
        moneyManager.OnMoneyChanged += HandleMoneyChanged;
        HandleMoneyChanged(moneyManager.CurrentMoney);
    }

    private void OnDisable()
    {
        _button.onClick.RemoveListener(HandleClick);
        moneyManager.OnMoneyChanged -= HandleMoneyChanged;
        
        if (_cooldownCoroutine != null)
        {
            StopCoroutine(_cooldownCoroutine);
            _cooldownCoroutine = null;
        }
    }

    private void HandleClick()
    {
        if (_isCoolingDown || !moneyManager.CanAfford(slotPrefab.Cost))
        {
            return;
        }

        //placementController.SelectUnit(slotPrefab);
    }

    private void HandleUnitPlaced(SpartanData placedslotPrefab)
    {
        if (placedslotPrefab == slotPrefab)
        {
            if (_cooldownCoroutine != null)
            {
                StopCoroutine(_cooldownCoroutine);
            }
            _cooldownCoroutine = StartCoroutine(RunCooldown());
        }
    }

    private IEnumerator RunCooldown()
    {
        _isCoolingDown = true;
        float elapsed = 0f;

        while (elapsed < slotPrefab.RechargeTime)
        {
            elapsed += Time.deltaTime;
            cooldownFill.fillAmount = 1f - Mathf.Clamp01(elapsed / slotPrefab.RechargeTime);
            yield return null;
        }

        cooldownFill.fillAmount = 0f;
        _isCoolingDown = false;
        HandleMoneyChanged(moneyManager.CurrentMoney);
    }

    private void HandleMoneyChanged(int currentMoney)
    {
        _button.interactable = !_isCoolingDown && moneyManager.CanAfford(slotPrefab.Cost);
    }
}
