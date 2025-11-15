using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Photon.Pun;
using System.Reflection;
using UnityEngine;

namespace ReviveTeammates
{
    public static class PluginInfo
    {
        public const string Id = "PEAK.ReviveTeammates.Kiyotaka";
        public const string Name = "ReviveTeammates";
        public const string Version = "0.2.0";
    }

    [BepInPlugin(PluginInfo.Id, PluginInfo.Name, PluginInfo.Version)]
    public class Plugin: BaseUnityPlugin
    {
        private readonly Harmony _harmony = new Harmony(PluginInfo.Id);
        private readonly ReviveTeammates reviveTeammates = new ReviveTeammates();
        private readonly KeyboardShortcut key = new KeyboardShortcut(KeyCode.H);
        internal static ManualLogSource Log {  get; private set; }
        private void Awake()
        {
            Plugin.Log = base.Logger;
            _harmony.PatchAll();
            Plugin.Log.LogInfo($"{PluginInfo.Name} is loaded!");
        }

        private void Update()
        {
            
            if (key.IsPressed())
            {
                if (
                    Character.localCharacter == null ||
                    Character.localCharacter.data.dead ||
                    Character.localCharacter.data.fullyPassedOut
                ) return;
                this.reviveTeammates.Revive();
                this.reviveTeammates.LoseHealth(0.2f);
            }
        }
    }

    public class ReviveTeammates
    {
        private bool isRevive = false;
        private readonly MethodInfo M = null;
        public ReviveTeammates()
        {
            M = AccessTools.Method(typeof(CharacterAnimations), "PlayEmote");
            if (M == null)
            {
                Plugin.Log.LogError("Failed to get CharacterAnimations.PlayEmote");
            }
        }

        private void PlayDead()
        {
            try
            {
                M.Invoke(Character.localCharacter.refs.animations, new object[] { "A_Scout_Emote_PlayDead" });
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogError($"PlayDead failed: {e}");
            }
        }

        public void LoseHealth(float amount)
        {
            if (Character.localCharacter == null || M == null) return;
            if (isRevive)
            {
                isRevive = false;
                PlayDead();
                Character.localCharacter.refs.afflictions.AddStatus(CharacterAfflictions.STATUSTYPE.Injury, amount, false, true);
                Plugin.Log.LogInfo($"{Character.localCharacter.name} lost 20% health");
                return;
            }
            Plugin.Log.LogInfo("No player have died");
        }

        public void Revive()
        {
            foreach (Character character in Character.AllCharacters)
            {
                if (character.data.dead || character.data.fullyPassedOut)
                {
                    isRevive = true;
                    character.photonView.RPC("RPCA_ReviveAtPosition", RpcTarget.All, new object[]
                    {
                        character.Head + new Vector3(0f, 4f, 0f),
                        false
                    });
                    Plugin.Log.LogInfo($"Revived {character.name}");
                }
            }
        }
    }
}
