#if UNITY_EDITOR
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Foundation.PlayMode
{
    internal static class FoundationPlayModeReset
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset()
        {
            SingletonApplicationLifetime.Reset();
            SingletonResetRegistry.ResetAll();

            foreach (var method in TypeCache.GetMethodsWithAttribute<PlayModeResetAttribute>())
            {
                if (!IsResetMethod(method))
                {
                    Debug.LogWarning($"[Foundation] {method.DeclaringType?.FullName}.{method.Name} は再生時の初期化に使えません。引数なしの static void メソッドを指定してください。");
                    continue;
                }

                try
                {
                    method.Invoke(null, null);
                }
                catch (TargetInvocationException exception)
                {
                    Debug.LogException(exception.InnerException ?? exception);
                }
            }
        }

        internal static bool IsResetMethod(MethodInfo method)
        {
            return method.IsStatic && !method.IsAbstract && !method.ContainsGenericParameters &&
                   method.ReturnType == typeof(void) && method.GetParameters().Length == 0 &&
                   !method.IsDefined(typeof(System.Runtime.CompilerServices.AsyncStateMachineAttribute), false);
        }
    }
}
#endif
