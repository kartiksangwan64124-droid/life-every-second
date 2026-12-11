using System.Collections.Generic;
using UnityEngine;
using LifeEverySecond.Simulation.NPC;
using LifeEverySecond.Unity.Core;

namespace LifeEverySecond.Unity.NPC
{
    public class NPCSimulationDirector : MonoBehaviour
    {
        private readonly List<NPCAgentController> _spawnedAgents = new List<NPCAgentController>();

        public void RebuildAgentsFromSimulation(GameManager gm)
        {
            ClearAgents();
            if (gm == null || gm.Simulation == null) return;

            var holder = new GameObject("NavjeevanNPCs");
            holder.transform.SetParent(transform, false);

            var npcs = gm.Simulation.NPCs.AllNPCs;
            for (int i = 0; i < npcs.Count; i++)
            {
                NPCProfile p = npcs[i];
                var go = new GameObject("NPC_" + p.Id);
                go.transform.SetParent(holder.transform, false);
                var agentCtrl = go.AddComponent<NPCAgentController>();
                agentCtrl.Initialize(p);
                _spawnedAgents.Add(agentCtrl);
            }
        }

        private void ClearAgents()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
            _spawnedAgents.Clear();
        }
    }
}
