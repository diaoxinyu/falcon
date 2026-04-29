using Volo.Abp.DependencyInjection;

namespace FS.Falcon.Core.Web
{
    /// <summary>
    /// Web 服务器接口
    /// </summary>
    public interface IFSWebServer: ISingletonDependency
    {
        /// <summary>
        /// 启动 Web 服务器
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        Task StartAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 停止 Web 服务器
        /// </summary>
        /// <param name="cancellationToken">取消令牌</param>
        Task StopAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// 服务器是否正在运行
        /// </summary>
        bool IsRunning { get; }

        /// <summary>
        /// 服务器监听的 URL
        /// </summary>
        string Url { get; }
    }

}
