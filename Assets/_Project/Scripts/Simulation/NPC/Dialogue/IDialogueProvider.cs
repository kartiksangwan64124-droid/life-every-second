using System.Collections.Generic;
using LifeEverySecond.Simulation.LifeCycle;

namespace LifeEverySecond.Simulation.NPC.Dialogue
{
    public sealed class DialogueRequest
    {
        public NPCProfile Npc;
        public RelationshipRecord Relationship;
        public List<NPCMemoryEntry> RecalledMemories;
        public PlayerInteractionAction Action;
        public int PlayerAgeYears;
        public LifeStage PlayerStage;
        public string PlayerName;
        public bool PlayerPoorHygiene;
        public string WeatherLabel;
        public string TimeOfDayLabel;
        public int SeedOffset;
    }

    public sealed class DialogueResponse
    {
        public string ReplyText;
        public string ToneHint;
        public string SourceProvider;
        public bool WasValidated;
    }

    /// <summary>
    /// Provider-independent dialogue interface.
    /// External LLM adapters must ONLY return validated reply text and NEVER modify simulation state.
    /// </summary>
    public interface IDialogueProvider
    {
        bool IsAvailable { get; }
        DialogueResponse GenerateReply(DialogueRequest request);
    }

    public static class DialogueResponseValidator
    {
        public const int MaxReplyCharacters = 260;

        public static bool TryValidate(string rawReply, out string sanitized)
        {
            sanitized = string.Empty;
            if (string.IsNullOrEmpty(rawReply)) return false;

            string cleaned = rawReply.Replace("\r", " ").Replace("\n", " ").Trim();
            if (cleaned.Length < 2) return false;

            // Reject accidental JSON/command payloads or state-mutation tags
            string lower = cleaned.ToLowerInvariant();
            if (lower.Contains("set_cash") || lower.Contains("set_health") || lower.Contains("<script") || (cleaned.StartsWith("{") && cleaned.EndsWith("}")))
            {
                return false;
            }

            if (cleaned.Length > MaxReplyCharacters)
            {
                cleaned = cleaned.Substring(0, MaxReplyCharacters - 3).TrimEnd() + "...";
            }
            sanitized = cleaned;
            return true;
        }
    }
}
