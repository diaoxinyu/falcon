using System.Reflection;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Modularity;

namespace FS.Falcon.Core.Reflection
{
    public class ClassFinder : ISingletonDependency
    {
        private readonly IModuleContainer _moduleContainer;
        public ClassFinder(IModuleContainer moduleContainer)
        {
            _moduleContainer = moduleContainer;
        }

        public Type[] FindAllType(Type assignableFrom, Func<Type, bool>? predicate = null)
        {
            var modulesType = _moduleContainer.Modules.Select(t => t.Type).ToArray();
            var typeList = new List<Type>();
            foreach (var m in modulesType)
            {
                var types = m.Assembly.GetTypes().Where(t => assignableFrom.IsAssignableFrom(t) && !t.IsAbstract);
                if (predicate != null)
                {
                    types = types.Where(predicate);

                }
                foreach (var type in types)
                {

                    //var attr = apiType.GetCustomAttribute<ApiDescAttribute>();
                    if (type != null)
                    {
                        typeList.Add(type);
                    }
                }

            }
            return typeList.ToArray();
        }

        public Type[] FindAllType(Func<Type, bool>? predicate = null)
        {
            var modulesType = _moduleContainer.Modules.Select(t => t.Type).ToArray();
            var typeList = new List<Type>();
            foreach (var m in modulesType)
            {
                var types = m.Assembly.GetTypes();
                if (predicate != null && types!=null)
                {
                    types = types.Where(predicate)?.ToArray();

                }
                if(types!=null && types.Length>0)
                {
                    foreach (var type in types)
                    {

                        //var attr = apiType.GetCustomAttribute<ApiDescAttribute>();
                        if (type != null)
                        {
                            typeList.Add(type);
                        }
                    }
                }
               

            }
            return typeList.ToArray();

        }

        public  Type[] FindAllType<TAssignableFrom>(Func<Type, bool>? predicate=null)
        {

            return (FindAllType(typeof(TAssignableFrom), predicate));

        }

        public  Type[] FindAllTypeWithAttribute<TAssignableFrom, TAttribute>(Func<Type, bool>? predicate = null) where TAttribute : Attribute
        {
            return (FindAllTypeWithAttribute(typeof(TAssignableFrom), typeof(TAttribute), predicate));


        }

        public Type[] FindAllTypeWithAttribute(Type assignableFrom, Type attirType, Func<Type, bool>? predicate = null) 
        {
            if (!typeof(Attribute).IsAssignableFrom(attirType))
            {
                return (new List<Type>()).ToArray();
            }


            var modulesType = _moduleContainer.Modules.Select(t => t.Type).ToArray();
            var typeList = new List<Type>();
            foreach (var m in modulesType)
            {
                var types = m.Assembly.GetTypes().Where(t => assignableFrom.IsAssignableFrom(t) && !t.IsAbstract);
                if (predicate != null)
                {
                    types = types.Where(predicate);

                }
                foreach (var type in types)
                {

                    var attrs = type.GetCustomAttributes(attirType, false);
                    if (type != null && attrs != null && attrs.Length > 0)
                    {
                        typeList.Add(type);
                    }
                }

            }
            return typeList.ToArray();

        }
    }
}
