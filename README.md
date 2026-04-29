# Falcon — Ad Manager

A full-stack advertising campaign management platform with a traditional dashboard mode and an AI-powered conversational interface.

## Tech Stack

| Layer    | Technology                          |
| -------- | ----------------------------------- |
| Frontend | React 19 + Vite + Tailwind CSS v4  |
| Backend  | C# / ASP.NET Core 10 Web API       |

## Prerequisites

- **Node.js** >= 22
- **.NET SDK** >= 10.0

## Quick Start

### 安装依赖

```bash
cd ui
pnpm install
```

### 模式一：Web 服务器部署（Browser）

前后端分离的传统 Web 模式，前端通过浏览器访问。

```bash
# 方式 A：一条命令同时启动前后端
cd ui
pnpm run dev:full

# 方式 B：分别启动
cd server/Falcon.Api
dotnet run                # http://localhost:5109

cd ui
pnpm run dev              # http://localhost:3000（另一个终端）
```

生产构建：

```bash
cd ui
pnpm run build            # 产物输出到 ui/dist/
```

部署时将 `ui/dist/` 作为静态资源托管即可。Vite dev server 会自动代理 `/api/*` 到后端。

### 模式二：桌面应用（Electron）

将 Web 应用打包为桌面客户端。ASP.NET 后端作为子进程内嵌在 Electron 中，启动/退出自动管理。

```bash
# 开发模式（先编译后端，然后 Vite HMR + Electron 窗口，Electron 自动 spawn 后端）
cd ui
pnpm run electron:dev

# 生产打包（dotnet publish → Vite build → electron-builder，生成安装包）
cd ui
pnpm run electron:build   # 产物输出到 ui/release/
```

> **架构说明**：Electron 主进程通过 `child_process.spawn` 启动 ASP.NET 后端可执行文件，
> 并通过 `/api/health` 健康检查等待后端就绪后再显示窗口。前端通过 `window.electronAPI.apiBaseUrl`
> 获取后端地址（`http://localhost:5109`），无需 Vite proxy。

### 所有脚本一览

| 命令 | 说明 |
|------|------|
| `pnpm dev` | 仅启动 Vite 前端开发服务器 |
| `pnpm dev:full` | 同时启动 ASP.NET 后端 + Vite 前端 |
| `pnpm server` | 仅启动 ASP.NET 后端 |
| `pnpm build` | 构建前端生产产物 |
| `pnpm preview` | 预览生产构建 |
| `pnpm server:publish` | 发布后端为 self-contained 可执行文件 |
| `pnpm electron:dev` | 编译后端 + Vite + Electron（后端自动 spawn） |
| `pnpm electron:build` | 全量打包 Electron 桌面安装包（含后端） |
| `pnpm electron:preview` | 用已构建产物启动 Electron 窗口 |

## Project Structure

```
falcon/
├── ui/                         # React frontend
│   ├── src/
│   │   ├── components/         # Reusable UI components
│   │   ├── layouts/            # Page layouts (AppLayout)
│   │   ├── pages/              # Route pages
│   │   └── env.ts              # Runtime environment detection
│   ├── electron/               # Electron main process
│   │   ├── main.ts             # Main window & lifecycle
│   │   ├── preload.ts          # Context bridge for renderer
│   │   └── tsconfig.json       # Electron-specific TS config
│   ├── electron-builder.yml    # Desktop packaging config
│   └── vite.config.ts
├── server/
│   └── Falcon.Api/             # ASP.NET Web API
│       ├── Controllers/
│       └── Program.cs
├── DESIGN.md                   # Design system tokens
└── README.md
```
