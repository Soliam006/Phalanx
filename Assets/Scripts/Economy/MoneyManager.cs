using System;
using UnityEngine;

namespace SpartaDefense.Economy
{
    public sealed class MoneyManager : MonoBehaviour
    {
        [SerializeField, Min(0)] private int startingMoney = 150;

        public event Action<int> OnMoneyChanged;

        public int CurrentMoney { get; private set; }

        private void Awake()
        {
            CurrentMoney = startingMoney;
        }

        private void Start()
        {
            OnMoneyChanged?.Invoke(CurrentMoney);
        }

        public void AddMoney(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            CurrentMoney += amount;
            OnMoneyChanged?.Invoke(CurrentMoney);
        }

        public bool SpendMoney(int amount)
        {
            if (!CanAfford(amount))
            {
                return false;
            }

            CurrentMoney -= amount;
            OnMoneyChanged?.Invoke(CurrentMoney);
            return true;
        }

        public bool CanAfford(int amount)
        {
            return amount >= 0 && CurrentMoney >= amount;
        }
    }
}
