using FS.Falcon.Core.Web;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Text;

namespace FS.Falcon.Runtime
{
    public class FalconRuntimeHostedService : IHostedService
    {
       
            private readonly IFSWebServer _webServer;

            public FalconRuntimeHostedService(IFSWebServer webServer)
            {
                _webServer = webServer;

            }

            public async Task StartAsync(CancellationToken cancellationToken)
            {
                await _webServer.StartAsync(cancellationToken);

                Console.WriteLine($"\nWeb 服务器已启动: {_webServer.Url}");
                Console.WriteLine($"WebSocket: {_webServer.Url}/ws");
                Console.WriteLine("\n按 Ctrl+C 退出...");
            }

            public async Task StopAsync(CancellationToken cancellationToken)
            {
                await _webServer.StopAsync(cancellationToken);
            }
        }
    }

