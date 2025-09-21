using System;
using System.Linq;
using System.Reflection;

namespace LightDI
{
    /// <summary>
    /// Scans assemblies for types marked with <see cref="ServiceAttribute"/> and registers them
    /// into a <see cref="ContainerInstance"/>.
    /// </summary>
    public static class ServiceRegistrar
    {
        /// <summary>
        /// 단일 API: 전달된 타입들 중 [Service]가 붙은 것만 컨테이너에 등록합니다.
        /// 앱에선 보통 Register(Assembly.GetExecutingAssembly().GetTypes()) 형태로 사용합니다.
        /// 테스트에선 필요한 타입만 넘겨 충돌을 피할 수 있습니다.
        /// </summary>
        public static void Register(params Type[] types)
        {
            Register(ContainerInstance.Instance, types);
        }

        /// <summary>
        /// 위 Register의 컨테이너 지정 버전.
        /// </summary>
        public static void Register(ContainerInstance container, params Type[] types)
        {
            if (types == null || types.Length == 0) return;
            container ??= ContainerInstance.Instance;

            foreach (var type in types)
            {
                if (type == null || !type.IsClass) continue;
                var attr = type.GetCustomAttribute<ServiceAttribute>(inherit: false);
                if (attr == null) continue;

                object id = null;
                if (!string.IsNullOrWhiteSpace(attr.Id))
                {
                    id = attr.Id;
                }
                else if (!string.IsNullOrWhiteSpace(attr.Token))
                {
                    id = new Token(attr.Token);
                }
                else
                {
                    id = type;
                }

                Func<ContainerInstance, object, object> factory = null;
                if (attr.FactoryType != null)
                {
                    var methodName = string.IsNullOrWhiteSpace(attr.FactoryMethod) ? "Create" : attr.FactoryMethod;
                    var ft = attr.FactoryType;
                    var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
                    var mi = ft.GetMethod(methodName, flags);
                    if (mi == null)
                    {
                        throw new InvalidOperationException($"Factory method '{methodName}' not found on {ft.FullName} for service {type.FullName}.");
                    }

                    factory = (c, _) =>
                    {
                        object instance = null;
                        if (!mi.IsStatic)
                        {
                            try { instance = c.Get(ft); }
                            catch { instance = Activator.CreateInstance(ft); }
                        }
                        var args = ResolveMethodParameters(mi, c);
                        return mi.Invoke(instance, args);
                    };
                }

                var meta = new ServiceMetadata
                {
                    Id = id,
                    Type = type,
                    Factory = factory,
                    Value = EmptyValue.Value,
                    Eager = attr.Eager,
                    Scope = attr.Scope
                };

                container.Set(meta);
            }
        }

        /// <summary>
        /// AppDomain에 로드된 모든 어셈블리에서 [Service]가 붙은 클래스를 찾아 일괄 등록합니다.
        /// Eager는 특성 설정 그대로 두며, 컨테이너의 Set 로직에 따라 처리됩니다.
        /// </summary>
        public static void RegisterAllServices(ContainerInstance container = null)
        {
            container ??= ContainerInstance.Instance;
            var allTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(asm => {
                    try { return asm.GetTypes(); }
                    catch { return Array.Empty<Type>(); }
                })
                .Where(t => t != null && t.IsClass)
                .OrderBy(t => t.Assembly.GetName().Name)
                .ThenBy(t => t.FullName)
                .ToArray();

            Register(container, allTypes);
        }

        private static object[] ResolveMethodParameters(MethodInfo method, ContainerInstance container)
        {
            var paramInfos = method.GetParameters();
            var args = new object[paramInfos.Length];

            for (int i = 0; i < paramInfos.Length; i++)
            {
                var p = paramInfos[i];
                var pt = p.ParameterType;

                if (pt == typeof(ContainerInstance))
                {
                    args[i] = container;
                    continue;
                }

                if (IsPrimitiveParamType(pt))
                {
                    args[i] = p.HasDefaultValue ? p.DefaultValue : GetDefault(pt);
                    continue;
                }

                args[i] = container.Get(pt);
            }

            return args;
        }

        private static bool IsPrimitiveParamType(Type type)
        {
            return type.IsPrimitive || type == typeof(string) || type == typeof(decimal) || type == typeof(object);
        }

        private static object GetDefault(Type type)
        {
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }
    }
}
