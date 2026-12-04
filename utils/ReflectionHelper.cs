using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace BetterCheatboxV2.Utils
{
    public static class ReflectionHelper
    {
        private static readonly Dictionary<string, MemberInfo> MemberCache = new Dictionary<string, MemberInfo>();
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        public static Component FindComponentByTypeName(GameObject go, string typeName)
        {
            if (go == null || string.IsNullOrEmpty(typeName)) return null;
            Component[] components = go.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                Component c = components[i];
                if (c != null && string.Equals(c.GetType().Name, typeName, StringComparison.OrdinalIgnoreCase))
                {
                    return c;
                }
            }
            return null;
        }

        private static MemberInfo GetCachedMember(Type type, string memberName)
        {
            string key = type.FullName + "::" + memberName;
            MemberInfo cached;
            if (MemberCache.TryGetValue(key, out cached))
            {
                return cached;
            }

            Type current = type;
            while (current != null)
            {
                FieldInfo field = current.GetField(memberName, Flags);
                if (field != null)
                {
                    MemberCache[key] = field;
                    return field;
                }

                PropertyInfo prop = current.GetProperty(memberName, Flags);
                if (prop != null)
                {
                    MemberCache[key] = prop;
                    return prop;
                }

                current = current.BaseType;
            }

            MemberCache[key] = null;
            return null;
        }

        public static object GetMemberValue(object target, params string[] candidateNames)
        {
            if (target == null || candidateNames == null) return null;
            Type type = target.GetType();

            for (int i = 0; i < candidateNames.Length; i++)
            {
                MemberInfo mi = GetCachedMember(type, candidateNames[i]);
                if (mi == null) continue;

                try
                {
                    FieldInfo fi = mi as FieldInfo;
                    if (fi != null) return fi.GetValue(target);

                    PropertyInfo pi = mi as PropertyInfo;
                    if (pi != null && pi.CanRead) return pi.GetValue(target, null);
                }
                catch
                {
                }
            }
            return null;
        }

        public static float GetFloat(object target, float fallback, params string[] candidateNames)
        {
            object val = GetMemberValue(target, candidateNames);
            if (val == null) return fallback;
            try
            {
                return Convert.ToSingle(val);
            }
            catch
            {
                return fallback;
            }
        }

        public static int GetInt(object target, int fallback, params string[] candidateNames)
        {
            object val = GetMemberValue(target, candidateNames);
            if (val == null) return fallback;
            try
            {
                return Convert.ToInt32(val);
            }
            catch
            {
                return fallback;
            }
        }

        public static bool SetMemberValue(object target, object value, params string[] candidateNames)
        {
            if (target == null || candidateNames == null) return false;
            Type type = target.GetType();

            for (int i = 0; i < candidateNames.Length; i++)
            {
                MemberInfo mi = GetCachedMember(type, candidateNames[i]);
                if (mi == null) continue;

                try
                {
                    FieldInfo fi = mi as FieldInfo;
                    if (fi != null)
                    {
                        fi.SetValue(target, ConvertValue(value, fi.FieldType));
                        return true;
                    }

                    PropertyInfo pi = mi as PropertyInfo;
                    if (pi != null && pi.CanWrite)
                    {
                        pi.SetValue(target, ConvertValue(value, pi.PropertyType), null);
                        return true;
                    }
                }
                catch
                {
                }
            }
            return false;
        }

        public static bool InvokeMethod(object target, string methodName, params object[] args)
        {
            if (target == null || string.IsNullOrEmpty(methodName)) return false;
            try
            {
                MethodInfo method = target.GetType().GetMethod(methodName, Flags);
                if (method == null) return false;
                method.Invoke(target, args);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static object ConvertValue(object value, Type targetType)
        {
            if (value == null) return null;
            if (targetType.IsInstanceOfType(value)) return value;
            if (targetType == typeof(float)) return Convert.ToSingle(value);
            if (targetType == typeof(int)) return Convert.ToInt32(value);
            if (targetType == typeof(double)) return Convert.ToDouble(value);
            if (targetType == typeof(bool)) return Convert.ToBoolean(value);
            return value;
        }
    }
}
