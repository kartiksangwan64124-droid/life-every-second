using System.Collections.Generic;
using LifeEverySecond.Simulation.LifeCycle;

namespace LifeEverySecond.Simulation.NPC.Dialogue
{
    /// <summary>
    /// Deterministic, offline rule-based dialogue generator factoring in personality,
    /// relationship history, contextual memory, player age stage, and environment.
    /// </summary>
    public sealed class RuleBasedDialogueProvider : IDialogueProvider
    {
        public bool IsAvailable { get { return true; } }

        public DialogueResponse GenerateReply(DialogueRequest req)
        {
            if (req == null || req.Npc == null)
            {
                return new DialogueResponse
                {
                    ReplyText = "No one is nearby.",
                    ToneHint = "Neutral",
                    SourceProvider = "RuleBased",
                    WasValidated = true
                };
            }

            NPCProfile npc = req.Npc;
            PersonalityProfile p = npc.Personality;
            RelationshipRecord rel = req.Relationship;
            List<NPCMemoryEntry> mems = req.RecalledMemories;

            string reply;
            string tone = npc.Emotion.ToString();

            switch (req.Action)
            {
                case PlayerInteractionAction.HelpTask:
                    reply = p != null && p.Extraversion >= 0.65f
                        ? "Thank you so much for jumping in to help me! I'll remember how reliable you are."
                        : "I truly appreciate your quiet help today. Thank you.";
                    tone = "Grateful";
                    break;

                case PlayerInteractionAction.ShareJoke:
                    if (req.PlayerAgeYears <= 5)
                    {
                        reply = "Aww, look at you giggling! That is the sweetest laugh in Navjeevan.";
                    }
                    else if (p != null && p.Humor >= 0.65f)
                    {
                        reply = PickVariant(req.SeedOffset,
                            "Haha! That actually made my day. Always fun talking to you!",
                            "Okay, that was genuinely clever! Tell me another one later.",
                            "Needed that laugh today—thank you!");
                    }
                    else
                    {
                        reply = p != null && p.Aggression > 0.5f && (rel == null || rel.Trust < 40f)
                            ? "Not really in the mood for jokes right now."
                            : "Heh, not bad. Good to see you smiling.";
                    }
                    tone = "Amused";
                    break;

                case PlayerInteractionAction.GiveGift:
                    reply = "Oh! You really brought this for me? That is very kind of you!";
                    tone = "Warm";
                    break;

                case PlayerInteractionAction.SupportInCrisis:
                    reply = "Having you stand by me right now means everything. I truly trust you.";
                    tone = "DeeplyGrateful";
                    break;

                case PlayerInteractionAction.Insult:
                    reply = p != null && p.Aggression >= 0.5f
                        ? "Watch your tone! Keep speaking like that and we have a real problem."
                        : "Why would you say something like that? Stay away from me for a while.";
                    tone = "Hurt";
                    break;

                case PlayerInteractionAction.BreakPromise:
                    reply = "You gave your word and didn't show up. It's hard to trust you now.";
                    tone = "Disappointed";
                    break;

                case PlayerInteractionAction.AskAboutMemories:
                    if (mems != null && mems.Count > 0)
                    {
                        reply = string.Format("I still remember ({0}): \"{1}\"", mems[0].FormattedDate, mems[0].Summary);
                    }
                    else
                    {
                        reply = "We haven't made any major shared memories yet—let's spend more time together.";
                    }
                    tone = "Reflective";
                    break;

                default: // FriendlyChat
                    reply = BuildFriendlyChatReply(req, npc, p, rel, mems);
                    break;
            }

            string validated;
            if (!DialogueResponseValidator.TryValidate(reply, out validated))
            {
                validated = "Good to see you around Navjeevan City.";
            }

            return new DialogueResponse
            {
                ReplyText = validated,
                ToneHint = tone,
                SourceProvider = "RuleBased",
                WasValidated = true
            };
        }

        private static string BuildFriendlyChatReply(
            DialogueRequest req,
            NPCProfile npc,
            PersonalityProfile p,
            RelationshipRecord rel,
            List<NPCMemoryEntry> mems)
        {
            if (req.PlayerPoorHygiene)
            {
                return "Hey... nice seeing you, though maybe freshen up when you get home!";
            }

            if (rel != null && rel.Jealousy > 45f)
            {
                return "I noticed you've been spending a lot of time elsewhere lately. Let's talk honestly.";
            }

            if (rel != null && (rel.ConflictLevel > 45f || rel.Trust < 25f))
            {
                return "Keep it brief. I still haven't forgotten how things went earlier.";
            }

            if (req.PlayerStage == LifeStage.Infancy)
            {
                return string.Format("Look at little {0}! *smiles warmly* You're growing stronger every single day.", req.PlayerName);
            }

            if (req.PlayerStage == LifeStage.EarlyChildhood)
            {
                return PickVariant(req.SeedOffset,
                    string.Format("Hey little {0}! Ready to learn something fun today?", req.PlayerName),
                    "Careful while running around! Did you finish your milk today?");
            }

            if (mems != null && mems.Count > 0 && mems[0].EmotionalSignificance > 0.5f && (req.SeedOffset % 2 == 0))
            {
                return string.Format("Always good to see you! I still appreciate when: {0}", mems[0].Summary);
            }

            string weatherRemark = string.IsNullOrEmpty(req.WeatherLabel)
                ? ""
                : (req.WeatherLabel.Contains("Rain") || req.WeatherLabel.Contains("Storm")
                    ? " This monsoon rain is intense!"
                    : (req.WeatherLabel.Contains("Heat") ? " Quite hot out today—stay hydrated." : ""));

            if (p != null && p.Extraversion < 0.45f)
            {
                return string.Format("Oh, hello {0}. I'm quietly {1}.{2}",
                    req.PlayerName, npc.CurrentActivity.ToLowerInvariant(), weatherRemark);
            }

            string goalHint = p != null ? p.PersonalGoal : "staying busy";
            return PickVariant(req.SeedOffset,
                string.Format("Good to see you, {0}! I'm currently {1}. Goal lately: {2}.{3}",
                    req.PlayerName, npc.CurrentActivity.ToLowerInvariant(), goalHint, weatherRemark),
                string.Format("Hey {0}! {1} keeps me busy around Navjeevan.{2}",
                    req.PlayerName, npc.CurrentActivity, weatherRemark));
        }

        private static string PickVariant(int seedOffset, params string[] options)
        {
            if (options == null || options.Length == 0) return string.Empty;
            int idx = seedOffset < 0 ? -seedOffset : seedOffset;
            return options[idx % options.Length];
        }
    }
}
