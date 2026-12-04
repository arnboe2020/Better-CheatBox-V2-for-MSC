using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BetterCheatboxV2.Utils
{
    public static class FsmHelper
    {
        public static PlayMakerFSM FindFsm(GameObject go, string fsmName)
        {
            if (go == null) return null;
            PlayMakerFSM[] fsms = go.GetComponents<PlayMakerFSM>();
            if (fsms == null) return null;

            for (int i = 0; i < fsms.Length; i++)
            {
                if (fsms[i] != null && string.Equals(fsms[i].FsmName, fsmName, StringComparison.OrdinalIgnoreCase))
                {
                    return fsms[i];
                }
            }
            return null;
        }

        public static FsmFloat FindGlobalFloat(params string[] candidateNames)
        {
            if (FsmVariables.GlobalVariables == null || candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmFloat v = FsmVariables.GlobalVariables.FindFsmFloat(candidateNames[i]);
                if (v != null && !string.IsNullOrEmpty(v.Name)) return v;
            }
            return null;
        }

        public static FsmInt FindGlobalInt(params string[] candidateNames)
        {
            if (FsmVariables.GlobalVariables == null || candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmInt v = FsmVariables.GlobalVariables.FindFsmInt(candidateNames[i]);
                if (v != null && !string.IsNullOrEmpty(v.Name)) return v;
            }
            return null;
        }

        public static FsmBool FindGlobalBool(params string[] candidateNames)
        {
            if (FsmVariables.GlobalVariables == null || candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmBool v = FsmVariables.GlobalVariables.FindFsmBool(candidateNames[i]);
                if (v != null && !string.IsNullOrEmpty(v.Name)) return v;
            }
            return null;
        }

        public static FsmFloat FindFsmFloat(PlayMakerFSM fsm, params string[] candidateNames)
        {
            if (fsm == null || fsm.FsmVariables == null || candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmFloat v = fsm.FsmVariables.FindFsmFloat(candidateNames[i]);
                if (v != null && !string.IsNullOrEmpty(v.Name)) return v;
            }
            return null;
        }

        public static FsmInt FindFsmInt(PlayMakerFSM fsm, params string[] candidateNames)
        {
            if (fsm == null || fsm.FsmVariables == null || candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmInt v = fsm.FsmVariables.FindFsmInt(candidateNames[i]);
                if (v != null && !string.IsNullOrEmpty(v.Name)) return v;
            }
            return null;
        }

        public static FsmBool FindFsmBool(PlayMakerFSM fsm, params string[] candidateNames)
        {
            if (fsm == null || fsm.FsmVariables == null || candidateNames == null) return null;
            for (int i = 0; i < candidateNames.Length; i++)
            {
                FsmBool v = fsm.FsmVariables.FindFsmBool(candidateNames[i]);
                if (v != null && !string.IsNullOrEmpty(v.Name)) return v;
            }
            return null;
        }

        public static bool SetFloat(PlayMakerFSM fsm, float value, params string[] candidateNames)
        {
            FsmFloat f = FindFsmFloat(fsm, candidateNames);
            if (f == null) return false;
            f.Value = value;
            return true;
        }

        public static bool SetGlobalFloat(float value, params string[] candidateNames)
        {
            FsmFloat f = FindGlobalFloat(candidateNames);
            if (f == null) return false;
            f.Value = value;
            return true;
        }

        public static bool SetGlobalInt(int value, params string[] candidateNames)
        {
            FsmInt iv = FindGlobalInt(candidateNames);
            if (iv == null) return false;
            iv.Value = value;
            return true;
        }

        public static bool SetGlobalBool(bool value, params string[] candidateNames)
        {
            FsmBool bv = FindGlobalBool(candidateNames);
            if (bv == null) return false;
            bv.Value = value;
            return true;
        }
    }
}
