using System;

namespace LifeEverySecond.Simulation.NPC.Dialogue
{
    /// <summary>
    /// Optional provider-independent generative AI dialogue adapter.
    /// Base gameplay runs 100% on RuleBasedDialogueProvider with zero API keys or cost.
    /// If an external transport delegate is supplied at runtime, responses are strictly
    /// validated and can never mutate game state.
    /// </summary>
    public sealed class OptionalExternalAIDialogueProvider : IDialogueProvider
    {
        private readonly RuleBasedDialogueProvider _fallback = new RuleBasedDialogueProvider();
        private readonly Func<DialogueRequest, string> _externalTransport;

        public bool Enabled { get; set; }

        public bool IsAvailable
        {
            get { return Enabled && _externalTransport != null; }
        }

        public OptionalExternalAIDialogueProvider(Func<DialogueRequest, string> externalTransport = null)
        {
            _externalTransport = externalTransport;
            Enabled = false;
        }

        public DialogueResponse GenerateReply(DialogueRequest request)
        {
            if (IsAvailable && request != null && request.Action == PlayerInteractionAction.FriendlyChat)
            {
                try
                {
                    string raw = _externalTransport(request);
                    string sanitized;
                    if (DialogueResponseValidator.TryValidate(raw, out sanitized))
                    {
                        return new DialogueResponse
                        {
                            ReplyText = sanitized,
                            ToneHint = request.Npc != null ? request.Npc.Emotion.ToString() : "Neutral",
                            SourceProvider = "ExternalAI",
                            WasValidated = true
                        };
                    }
                }
                catch
                {
                    // Silent fallback to deterministic rule-based dialogue
                }
            }

            return _fallback.GenerateReply(request);
        }
    }
}
