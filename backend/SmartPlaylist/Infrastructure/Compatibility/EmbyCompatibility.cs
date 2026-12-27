using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Threading;
using MediaBrowser.Controller.Library;

namespace SmartPlaylist.Infrastructure.Compatibility
{
    internal static class EmbyCompatibility
    {
        internal enum LibraryManagerMethod
        {
            GetAudioCodecs,
            GetVideoCodecs,
            GetStreamLanguages
        }

        internal enum ItemRepositoryMethod
        {
            GetChapters
        }

        private static readonly ConcurrentDictionary<string, MethodInfo> Methods =
            new ConcurrentDictionary<string, MethodInfo>(StringComparer.Ordinal);

        internal static T Invoke<T>(object libraryManager, LibraryManagerMethod method, params object[] args)
        {
            return Invoke<T>(libraryManager, typeof(ILibraryManager), "ILibraryManager", method.ToString(), args);
        }

        internal static T Invoke<T>(object itemRepository, ItemRepositoryMethod method, params object[] args)
        {
            return Invoke<T>(itemRepository, null, "IItemRepository", method.ToString(), args);
        }

        private static T Invoke<T>(object target, Type fallbackType, string ownerName, string methodName, object[] args)
        {
            if (target == null)
                throw new ArgumentNullException(nameof(target));

            args = args ?? Array.Empty<object>();
            var targetType = target.GetType();
            var argumentTypes = string.Join(",", args.Select(x => x == null ? "<null>" : x.GetType().AssemblyQualifiedName));
            var key = (targetType.AssemblyQualifiedName ?? targetType.FullName) + "|"
                      + (fallbackType?.AssemblyQualifiedName ?? string.Empty) + "|"
                      + methodName + "|" + argumentTypes;
            var method = Methods.GetOrAdd(key, _ => FindMethod(targetType, fallbackType, methodName, args));
            var parameters = method.GetParameters();
            var invokeArgs = new object[parameters.Length];
            Array.Copy(args, invokeArgs, args.Length);
            if (parameters.Length == args.Length + 1)
                invokeArgs[args.Length] = CancellationToken.None;

            object result;
            try
            {
                result = method.Invoke(target, invokeArgs);
            }
            catch (TargetInvocationException ex) when (ex.InnerException != null)
            {
                throw new InvalidOperationException($"{ownerName}.{methodName} failed.", ex.InnerException);
            }

            if (result == null)
                return default(T);
            if (result is T compatibleResult)
                return compatibleResult;

            throw new InvalidOperationException(
                $"{ownerName}.{methodName} returned an unexpected result type. Expected {typeof(T).FullName}.");
        }

        private static MethodInfo FindMethod(Type targetType, Type fallbackType, string methodName, object[] args)
        {
            var method = FindMethod(targetType, methodName, args, false)
                         ?? FindMethod(targetType, methodName, args, true);
            if (method == null && fallbackType != null && fallbackType.IsAssignableFrom(targetType))
            {
                method = FindMethod(fallbackType, methodName, args, false)
                         ?? FindMethod(fallbackType, methodName, args, true);
            }

            if (method == null)
                throw new MissingMethodException(targetType.FullName, methodName);
            return method;
        }

        private static MethodInfo FindMethod(Type targetType, string methodName, object[] args, bool withCancellationToken)
        {
            var expectedCount = args.Length + (withCancellationToken ? 1 : 0);
            foreach (var candidate in targetType.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (candidate.IsGenericMethodDefinition || !string.Equals(candidate.Name, methodName, StringComparison.Ordinal))
                    continue;

                var parameters = candidate.GetParameters();
                if (parameters.Length != expectedCount)
                    continue;

                var matches = true;
                for (var i = 0; i < args.Length; i++)
                {
                    if (args[i] != null && !parameters[i].ParameterType.IsInstanceOfType(args[i]))
                    {
                        matches = false;
                        break;
                    }
                }

                if (!matches)
                    continue;
                if (withCancellationToken && parameters[args.Length].ParameterType != typeof(CancellationToken))
                    continue;
                return candidate;
            }

            return null;
        }
    }
}
