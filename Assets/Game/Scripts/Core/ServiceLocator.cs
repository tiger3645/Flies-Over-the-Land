using System;
using System.Collections.Generic;

namespace Game.Core
{
    public static class ServiceLocator
    {
        static readonly Dictionary<Type, object> services = new();

        public static void Register<T>(T instance) where T : class
        {
            services[typeof(T)] = instance;
        }

        public static void Unregister<T>() where T : class
        {
            services.Remove(typeof(T));
        }

        public static T Get<T>() where T : class
        {
            return services.TryGetValue(typeof(T), out var instance) ? (T)instance : null;
        }

        public static bool TryGet<T>(out T instance) where T : class
        {
            if (services.TryGetValue(typeof(T), out var raw))
            {
                instance = (T)raw;
                return true;
            }
            instance = null;
            return false;
        }

        public static void Clear() => services.Clear();
    }
}
