using FS.Falcon.Core;
using System;
using System.Collections.Generic;
using System.Text;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace FS.Falcon.Runtime
{
    [DependsOn(typeof(AbpAutofacModule),typeof(FalconCoreModule))]
    public class FalconRuntimeModule:AbpModule
    {
    }
}
