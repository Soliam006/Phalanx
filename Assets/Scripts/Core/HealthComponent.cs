using System;
using UnityEngine;

namespace SpartaDefense.Core
{
    /// <summary>
    /// Independent health component to manage entity health, damage, and healing.
    /// Implements IDamageable for decoupled damage application.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HealthComponent : MonoBehaviour, IDamageable
    {
        private float _maxHealth = 100f;
        private float _currentHealth;

        public event Action<float, float> OnHealthChanged; // (current, max)
        public event Action OnDeath;

        public float MaxHealth => _maxHealth;
        public float CurrentHealth => _currentHealth;
        public bool IsAlive => _currentHealth > 0f;

        /// <summary>
        /// Initializer for dynamic setup, particularly useful when spawning pooled objects
        /// or configuring properties from ScriptableObject data.
        /// </summary>
        public void Initialize(float maxHealth)
        {
            _maxHealth = maxHealth;
            _currentHealth = maxHealth;
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
        }

        public void TakeDamage(float amount)
        {
            if (amount <= 0f || !IsAlive)
            {
                return;
            }

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);

            if (_currentHealth <= 0f)
            {
                Die();
            }
        }

        public void Heal(float amount)
        {
            if (amount <= 0f || !IsAlive)
            {
                return;
            }

            _currentHealth = Mathf.Min(_maxHealth, _currentHealth + amount);
            OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
        }

        private void Die()
        {
            OnDeath?.Invoke();
        }
    }
}
