import { app, BrowserWindow, shell } from 'electron';
import { spawn, type ChildProcess } from 'node:child_process';
import path from 'node:path';
import http from 'node:http';

const isDev = !app.isPackaged;
const API_PORT = 5109;
const API_URL = `http://localhost:${API_PORT}`;

let mainWindow: BrowserWindow | null = null;
let backendProcess: ChildProcess | null = null;

// ---------------------------------------------------------------------------
// Backend lifecycle
// ---------------------------------------------------------------------------

function getBackendPath(): string {
  if (isDev) {
    return path.join(__dirname, '../../server/Falcon.Api/bin/Debug/net10.0/Falcon.Api');
  }
  const ext = process.platform === 'win32' ? '.exe' : '';
  return path.join(process.resourcesPath, 'server', `Falcon.Api${ext}`);
}

function startBackend(): void {
  const exe = getBackendPath();
  console.log(`[backend] starting: ${exe}`);

  backendProcess = spawn(exe, ['--urls', API_URL], {
    stdio: ['ignore', 'pipe', 'pipe'],
    env: { ...process.env, ASPNETCORE_ENVIRONMENT: isDev ? 'Development' : 'Production' },
  });

  backendProcess.stdout?.on('data', (d) => process.stdout.write(`[api] ${d}`));
  backendProcess.stderr?.on('data', (d) => process.stderr.write(`[api:err] ${d}`));

  backendProcess.on('exit', (code) => {
    console.log(`[backend] exited with code ${code}`);
    backendProcess = null;
  });
}

function stopBackend(): void {
  if (!backendProcess) return;
  console.log('[backend] stopping…');
  if (process.platform === 'win32') {
    spawn('taskkill', ['/pid', String(backendProcess.pid), '/f', '/t']);
  } else {
    backendProcess.kill('SIGTERM');
  }
  backendProcess = null;
}

function waitForBackend(timeoutMs = 30_000): Promise<void> {
  const start = Date.now();
  return new Promise((resolve, reject) => {
    const check = () => {
      if (Date.now() - start > timeoutMs) {
        return reject(new Error('Backend did not start in time'));
      }
      const req = http.get(`${API_URL}/api/health`, (res) => {
        // Any response (even 404) means the server is up
        res.resume();
        resolve();
      });
      req.on('error', () => setTimeout(check, 300));
      req.end();
    };
    check();
  });
}

// ---------------------------------------------------------------------------
// Window
// ---------------------------------------------------------------------------

function createWindow(): void {
  mainWindow = new BrowserWindow({
    width: 1280,
    height: 800,
    minWidth: 960,
    minHeight: 640,
    webPreferences: {
      preload: path.join(__dirname, 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false,
    },
    titleBarStyle: 'hiddenInset',
    show: false,
  });

  mainWindow.once('ready-to-show', () => mainWindow?.show());

  mainWindow.webContents.setWindowOpenHandler(({ url }) => {
    shell.openExternal(url);
    return { action: 'deny' };
  });

  if (isDev) {
    const devUrl = process.env.VITE_DEV_SERVER_URL ?? 'http://localhost:3000';
    mainWindow.loadURL(devUrl);
    mainWindow.webContents.openDevTools({ mode: 'detach' });
  } else {
    mainWindow.loadFile(path.join(__dirname, '../dist/index.html'));
  }

  mainWindow.on('closed', () => {
    mainWindow = null;
  });
}

// ---------------------------------------------------------------------------
// App lifecycle
// ---------------------------------------------------------------------------

app.whenReady().then(async () => {
  startBackend();

  try {
    await waitForBackend();
    console.log('[backend] ready');
  } catch (err) {
    console.error('[backend] failed to start:', err);
  }

  createWindow();
});

app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') {
    app.quit();
  }
});

app.on('activate', () => {
  if (BrowserWindow.getAllWindows().length === 0) {
    createWindow();
  }
});

app.on('before-quit', stopBackend);
