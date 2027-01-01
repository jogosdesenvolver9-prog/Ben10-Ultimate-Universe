using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace OmnitrixV5.Core
{
    public enum SecretReward { MasterControl, PrimeEnergy }

    [Serializable]
    public sealed class SecretCodeEntry
    {
        [Tooltip("Client-side codes are not secure secrets. Use server-side validation for online rewards.")]
        public string code;
        public SecretReward reward;
        public string label;
    }

    [CreateAssetMenu(menuName = "Omnitrix V5/Secret Code Database")]
    public sealed class SecretCodeDatabase : ScriptableObject
    {
        public List<SecretCodeEntry> entries = new List<SecretCodeEntry>();
    }

    [DefaultExecutionOrder(-100)]
    public sealed class SecretCodeService : MonoBehaviour
    {
        [SerializeField] private SecretCodeDatabase database;
        private const string RedeemedKey = "OMNITRIX_V5_REDEEMED";
        private HashSet<string> _redeemed;

        public event Action<SecretReward, string> CodeRedeemed;
        public bool MasterControlUnlocked { get; private set; }
        public bool PrimeEnergyUnlocked { get; private set; }

        private void Awake()
        {
            if (database == null) database = Resources.Load<SecretCodeDatabase>("Security/SecretCodes");
            _redeemed = new HashSet<string>(
                PlayerPrefs.GetString(RedeemedKey, string.Empty).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));

            if (database == null) return;
            foreach (SecretCodeEntry entry in database.entries)
            {
                if (entry == null) continue;
                string normalized = OmnitrixRules.NormalizeCode(entry.code);
                if (normalized.Length == 0) continue;
                string redemptionId = entry.reward + ":" + Hash(normalized);
                if (!_redeemed.Contains(redemptionId)) continue;
                if (entry.reward == SecretReward.MasterControl) MasterControlUnlocked = true;
                if (entry.reward == SecretReward.PrimeEnergy) PrimeEnergyUnlocked = true;
            }
        }

        public bool TryRedeem(string input, out string message)
        {
            string normalized = OmnitrixRules.NormalizeCode(input);
            if (database == null || string.IsNullOrEmpty(normalized))
            {
                message = "Banco de códigos indisponível ou entrada vazia.";
                return false;
            }

            string digest = Hash(normalized);
            foreach (SecretCodeEntry entry in database.entries)
            {
                if (entry == null || !string.Equals(Hash(OmnitrixRules.NormalizeCode(entry.code)), digest, StringComparison.Ordinal))
                    continue;

                string id = entry.reward + ":" + digest;
                if (_redeemed.Contains(id))
                {
                    message = "Este código já foi utilizado neste perfil.";
                    return false;
                }

                _redeemed.Add(id);
                PlayerPrefs.SetString(RedeemedKey, string.Join(";", _redeemed));
                PlayerPrefs.Save();
                if (entry.reward == SecretReward.MasterControl) MasterControlUnlocked = true;
                if (entry.reward == SecretReward.PrimeEnergy) PrimeEnergyUnlocked = true;
                CodeRedeemed?.Invoke(entry.reward, entry.label);
                message = entry.label + " desbloqueado neste dispositivo.";
                return true;
            }

            message = "Código não reconhecido.";
            return false;
        }

        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder builder = new StringBuilder(bytes.Length * 2);
                foreach (byte item in bytes) builder.Append(item.ToString("x2"));
                return builder.ToString();
            }
        }
    }
}
